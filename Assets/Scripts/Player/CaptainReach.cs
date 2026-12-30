using System.Collections.Generic;
using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// Picks the one thing Grab would act on. Generous on purpose: roughly facing it and roughly near it is
    /// enough, the current choice is slightly sticky, and nothing is offered through a deck or wall.
    /// </summary>
    public sealed class CaptainReach
    {
        /// An item, dressed as something to interact with, so the prompt code needs only one kind of thing.
        public sealed class Pickup : IInteractable
        {
            readonly CaptainHands _hands;
            readonly System.Action<ItemObject> _take;
            public ItemObject Item;

            public Pickup(CaptainHands hands, System.Action<ItemObject> take) { _hands = hands; _take = take; }

            public string Prompt => Item == null ? "" : (_hands.WouldSwap(Item.Def.Size) ? "Swap for " : "") + Item.Def.Name;
            public Vector3 PromptPoint => Item == null ? Vector3.zero : Item.transform.position + Vector3.up * (Item.Def.Bounds.y + 0.18f);
            public float HoldSeconds => 0f;
            public bool CanUse(IPlayer p) => Item != null && !Item.Held && (!Item.Aboard || Using.Here);
            public void Use(IPlayer p) { if (CanUse(p)) _take(Item); }
        }

        const float Reach = 2.0f, Sticky = 0.45f;

        readonly Collider[] _near = new Collider[96];
        readonly HashSet<Component> _seen = new HashSet<Component>();
        readonly List<IInteractable> _bare = new List<IInteractable>();
        readonly Pickup _pickup;

        public IInteractable Focus { get; private set; }
        public ItemObject FocusItem => ReferenceEquals(Focus, _pickup) ? _pickup.Item : null;

        public CaptainReach(CaptainHands hands, System.Action<ItemObject> take) { _pickup = new Pickup(hands, take); }

        public void Clear() { Focus = null; _pickup.Item = null; }

        /// Finds things to use that have no collider of their own. Slow, so only when the scene has just changed.
        public void Rescan()
        {
            _bare.Clear();
            foreach (var m in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (m is IInteractable i && !(m is ItemObject) && m.GetComponentInChildren<Collider>(true) == null) _bare.Add(i);
        }

        /// facing is where the captain looks, view where the camera does.
        public void Tick(IPlayer who, Vector3 facing, Vector3 view)
        {
            var feet = who.Transform.position;
            var chest = feet + Vector3.up * 0.95f;
            view.y = 0f; view.Normalize();
            var keep = Focus; var keepItem = FocusItem;
            if (Dead(keep)) { keep = null; keepItem = null; }

            IInteractable best = null; ItemObject bestItem = null; float bestScore = 0f;
            _seen.Clear();
            int n = Physics.OverlapSphereNonAlloc(chest, Reach + 0.6f, _near, Physics.AllLayers, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                var c = _near[i];
                if (c.transform.IsChildOf(who.Transform)) continue;
                var body = c.attachedRigidbody;
                var item = body != null ? body.GetComponent<ItemObject>() : c.GetComponentInParent<ItemObject>();
                if (item != null)
                {
                    if (!_seen.Add(item) || item.Held || item.Aboard || item.Def == null || !Net.Duo.Free(item)) continue;
                    var mid = item.transform.position + Vector3.up * (item.Def.Bounds.y * 0.5f);
                    // Long things can be picked up by either end.
                    float s = Score(chest, feet, facing, view, mid, c.bounds, item.transform, 2.4f) + (item == keepItem ? Sticky : 0f);
                    if (s > bestScore) { bestScore = s; best = _pickup; bestItem = item; }
                }
                else
                {
                    var use = c.GetComponentInParent<IInteractable>();
                    if (use is Component comp && _seen.Add(comp)) Consider(use, comp.transform, c.bounds);
                }
            }
            if (Using.Here && Links.Raft != null) Cargo();
            for (int i = _bare.Count - 1; i >= 0; i--)
            {
                if (Dead(_bare[i])) { _bare.RemoveAt(i); continue; }
                var comp = (Component)_bare[i];
                if (comp.gameObject.activeInHierarchy) Consider(_bare[i], comp.transform, null);
            }

            // Among cargo the view settles which is meant, for the raft's own jobs as much as for the things.
            float Seen(Vector3 at) { var lens = Links.Camera != null ? Links.Camera.transform : null; return lens == null ? 0f : 1.2f * (1f - Mathf.Clamp01(Vector3.Angle(lens.forward, at - lens.position) / 30f)); }

            // Stowed things have no colliders, so they are gone through one by one. They stand close together: the view settles which is meant.
            void Cargo()
            {
                var live = ItemSpawner.Live;
                for (int i = 0; i < live.Count; i++)
                {
                    var item = live[i]; if (item == null || !item.Aboard || item.Held || item.Def == null || !Net.Duo.Free(item)) continue;
                    var size = item.Def.Bounds; var mid = item.transform.TransformPoint(new Vector3(0f, size.y * 0.5f, 0f)); float wide = Mathf.Max(size.x, size.z);
                    float s = Score(chest, feet, facing, view, mid, new Bounds(mid, new Vector3(wide, size.y, wide)), item.transform, 2.4f); if (s <= 0f) continue;
                    s += Seen(mid) + (item == keepItem ? 0.2f : 0f) - 0.3f; if (s > bestScore) { bestScore = s; best = _pickup; bestItem = item; }
                }
            }

            // Where it is, is asked only of what can be used at all: what is behind the rest may be gone.
            void Consider(IInteractable use, Transform t, Bounds? box)
            {
                if (!use.CanUse(who)) return; var at = use.PromptPoint; var b = box ?? new Bounds(at, Vector3.zero);
                // Jobs and people come before loose cargo lying next to them.
                float s = Score(chest, feet, facing, view, at, b, t, 5.4f, use is IReachable r ? r.Reach : Reach); // high enough for someone up the mast
                if (s <= 0f) return;
                // A friend, or one of the crew, standing among things worth having is the last of them.
                s += (use is LiftGrip || use is AtSea.LegThing { Last: true } ? -0.6f : 0.35f) + (ReferenceEquals(use, keep) ? Sticky : 0f);
                if (Using.Here) s += Seen(at);
                if (s > bestScore) { bestScore = s; best = use; bestItem = null; }
            }

            _pickup.Item = bestItem;
            Focus = best;
        }

        static bool Dead(IInteractable i) => i == null || (i is Object o && o == null);

        /// 0 = out of the question. Nearer and more in front is better.
        static float Score(Vector3 chest, Vector3 feet, Vector3 facing, Vector3 view, Vector3 point, Bounds b, Transform t, float highest, float reach = Reach)
        {
            var near = b.size.sqrMagnitude > 0f ? b.ClosestPoint(chest) : point;
            var flat = near - chest; float rise = near.y - feet.y; flat.y = 0f;
            float d = flat.magnitude;
            if (d > reach || rise < -1.1f || rise > highest) return 0f;
            // At your feet, direction hardly matters.
            var to = point - chest; to.y = 0f;
            float front = to.sqrMagnitude < 0.04f ? 1f : Mathf.Max(Vector3.Dot(to.normalized, facing), Vector3.Dot(to.normalized, view) * 0.85f);
            float loose = 1f - Mathf.InverseLerp(0.3f, 1.1f, d);
            if (front < Mathf.Lerp(0.1f, -0.8f, loose)) return 0f;
            if (ShipProbe.Blocked(chest, point, t)) return 0f;
            return 0.2f + (1f - d / reach) * 1.2f + (front + 1f) * 0.6f;
        }
    }
}
