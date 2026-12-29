using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ahoy
{
    /// <summary>Puts this run's items on the ship and keeps the list of the ones still in play.</summary>
    public sealed class ItemSpawner : MonoBehaviour
    {
        static readonly List<ItemObject> _live = new List<ItemObject>();
        /// Every item that hasn't sunk: on deck, in hand, afloat or aboard the raft.
        public static IReadOnlyList<ItemObject> Live => _live;
        /// Gone to the bottom this run.
        public static readonly List<ItemDef> Sunk = new List<ItemDef>();
        /// Something slipped under for good.
        public static event Action<ItemDef> WentUnder;

        static Transform _home;
        readonly HashSet<ItemObject> _lashed = new HashSet<ItemObject>();
        SpawnPlan _plan;
        PhysicsMaterial _wood;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _live.Clear(); Sunk.Clear(); WentUnder = null; _home = null; }

        void Awake()
        {
            _home = transform;
            _plan = new SpawnPlan(Environment.TickCount);
            // Things hold still on a gentle slope and let go on a steep one, all at much the same angle.
            _wood = new PhysicsMaterial("cargo") { staticFriction = 0.42f, dynamicFriction = 0.3f, bounciness = 0.05f, frictionCombine = PhysicsMaterialCombine.Minimum };
        }

        void OnDestroy() { if (_wood != null) Destroy(_wood); }

        public void Respawn()
        {
            foreach (var i in GetComponentsInChildren<ItemObject>(true)) Remove(i);
            foreach (var l in GetComponentsInChildren<Lashing>(true)) { l.gameObject.SetActive(false); Destroy(l.gameObject); }
            foreach (var i in _live) if (i != null) Remove(i); // those riding the raft
            _live.Clear();
            _lashed.Clear();
            Sunk.Clear();
            foreach (var place in _plan.Next(ItemCatalog.All)) { var i = Make(place); _live.Add(i); Lashing.Tie(i, transform); }
        }

        /// Keeps hands off everything but one thing, for the practice: seen, but not to be taken yet. Returns that one.
        internal ItemObject Only(string id)
        {
            ItemObject one = null;
            foreach (var i in _live) if (i.Def.Id == id) one = i; else if (SpawnPlan.Knot(i.Def.Size) <= 0f) Lash(i, true);
            return one;
        }

        internal void Unlash() { foreach (var i in _live) if (i != null && !i.Aboard && _lashed.Contains(i)) Lash(i, false); _lashed.Clear(); }

        /// Marked as held, which is what keeps every hand and the raft off it.
        void Lash(ItemObject i, bool on)
        {
            if (on) _lashed.Add(i);
            i.Held = on;
            i.Body.isKinematic = on;
        }

        /// Sets a loose thing down at rest.
        internal static void PutDown(ItemObject i, Vector3 at)
        {
            if (i.Held || i.Aboard) return;
            at.y += 0.02f;
            i.Body.linearVelocity = i.Body.angularVelocity = Vector3.zero;
            i.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 25f, 0f));
            i.Body.position = at;
            i.WetSince = -1f;
        }

        static void Remove(ItemObject i)
        {
            // Destroy waits for the end of the frame; switch off now so nothing touches it meanwhile.
            i.gameObject.SetActive(false);
            Destroy(i.gameObject);
        }

        ItemObject Make(SpawnPlan.Place place)
        {
            var d = place.Item;
            var go = new GameObject("item " + d.Id);
            var t = go.transform;
            t.SetParent(transform, false);
            var turn = Quaternion.Euler(0f, place.Yaw, 0f);
            if (d.Bounds.z < 0.2f && d.Bounds.y > 0.6f)
            {
                // Flat things lie on their backs, face up.
                t.localPosition = place.Point + turn * new Vector3(0f, d.Bounds.z * 0.5f + 0.01f, d.Bounds.y * 0.5f);
                t.localRotation = turn * Quaternion.Euler(-90f, 0f, 0f);
            }
            else
            {
                t.localPosition = place.Point + Vector3.up * 0.01f;
                t.localRotation = turn;
            }

            var middle = new Vector3(0f, d.Bounds.y * 0.5f, 0f);
            Art.Spawn("item_" + d.Id, t, d.Bounds, d.Tint, middle);
            var box = go.AddComponent<BoxCollider>();
            box.center = middle;
            box.size = d.Bounds;
            box.sharedMaterial = _wood;

            var body = go.AddComponent<Rigidbody>();
            body.mass = d.Mass;
            body.centerOfMass = new Vector3(0f, d.Bounds.y * 0.4f, 0f);
            body.linearDamping = 0.05f;
            body.angularDamping = 0.6f;
            body.maxDepenetrationVelocity = 3f; // never shot out of a tight corner
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.interpolation = RigidbodyInterpolation.Interpolate;

            var item = go.AddComponent<ItemObject>();
            item.Def = d;
            item.Body = body;
            go.AddComponent<ItemBody>().Begin(item);
            return item;
        }

        /// The sea has it.
        internal static void Sink(ItemObject i)
        {
            if (!_live.Remove(i)) return;
            Sunk.Add(i.Def);
            i.gameObject.SetActive(false);
            i.transform.SetParent(_home, true); // wherever it ended up, the next run clears it away
            WentUnder?.Invoke(i.Def);
        }
    }
}
