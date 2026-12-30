using System.Collections.Generic;
using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// The things the captain is holding: taking hold of them, keeping them in the hands as the body moves,
    /// and letting go again. What fits where is decided by <see cref="CarryLoad{T}"/>.
    /// </summary>
    public sealed class CaptainHands
    {
        sealed class Grip
        {
            public ItemObject Item;
            public bool Kinematic;
            public RigidbodyInterpolation Smoothing;
            public readonly List<Collider> Colliders = new List<Collider>(4);
            public Vector3 FromPos; public Quaternion FromRot; // where it was picked up
            public float Blend;                 // 0 on the ground .. 1 in the hand
            public CarrySlot Slot;
        }

        struct Parting { public Collider Collider; public float Until; }

        const float TakeSeconds = 0.17f;

        readonly CarryLoad<ItemObject> _load = new CarryLoad<ItemObject>();
        readonly List<Grip> _grips = new List<Grip>(5);
        readonly List<ItemObject> _evicted = new List<ItemObject>(5);
        readonly List<ItemDef> _held = new List<ItemDef>(5);
        readonly List<Parting> _partings = new List<Parting>(8);
        readonly CharacterController _cc;
        readonly Transform _t;
        CarryPose _pose;

        /// The hands of the captain played on this PC.
        public static CaptainHands Own { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Own = null; Help = 0f; }

        public CaptainHands(CharacterController cc) { _cc = cc; _t = cc.transform; Own = this; }

        public IReadOnlyList<ItemDef> Held => _held;
        public ItemObject Active => _load.Active;
        public bool TwoHanded => _load.TwoHanded != null;
        internal int Count => _load.Count; internal ItemObject ItemAt(int i) => _load.ItemAt(i); internal CarrySlot SlotAt(int i) => _load.SlotAt(i);
        internal bool Holds(CarrySlot slot) { for (int i = 0; i < _load.Count; i++) if (_load.SlotAt(i) == slot) return true; return false; }
        public ItemObject TwoHandedItem => _load.TwoHanded;
        public bool WouldSwap(ItemSize s) => _load.WouldSwap(s);

        /// The slowest thing carried sets the pace.
        public float Speed { get { float s = 1f; foreach (var d in _held) s = Mathf.Min(s, d.Speed); return Shared ? Mathf.Lerp(s, SharedSpeed, Help) : s; } }
        bool Shared => _load.TwoHanded != null && _load.TwoHanded.Def.Size == ItemSize.Heavy && Help > 0f;
        const float SharedSpeed = 0.75f, SharedTurn = 160f;
        /// How far somebody has the other end of something too heavy for one, 0..1. Set by whoever shows them.
        internal static float Help;
        /// Most degrees a second this captain can turn, or 0 for as many as they like: whoever has the other end has to get round too.
        public float MostTurn => Shared && Help > 0.5f ? SharedTurn : 0f;
        public float Burden => _load.TwoHanded == null ? 0f : _load.TwoHanded.Def.Size == ItemSize.Heavy ? 1f : 0.35f;

        /// Call while the body is still in its rest pose.
        public void Attach(ICaptainBody body) => _pose = new CarryPose(_t, body);

        /// Is this in the hands or the pockets?
        public bool Has(ItemObject item) { for (int i = 0; i < _load.Count; i++) if (ReferenceEquals(_load.ItemAt(i), item)) return true; return false; }

        /// What is where, for the friend's PC.
        internal void Tell(ref Net.CaptainState s)
        {
            int pocket = 0;
            for (int i = 0; i < _load.Count; i++)
            {
                var item = _load.ItemAt(i);
                byte n = item != null ? (byte)(item.Number + 1) : (byte)0;
                switch (_load.SlotAt(i))
                {
                    case CarrySlot.BothHands: s.Right = n; s.TwoHanded = true; break;
                    case CarrySlot.RightHand: s.Right = n; break;
                    case CarrySlot.LeftHand: s.Left = n; break;
                    default: if (++pocket == 1) s.Pocket1 = n; else if (pocket == 2) s.Pocket2 = n; else s.Pocket3 = n; break;
                }
            }
        }

        // ------------------------------------------------------------------ taking

        /// False if the friend has it.
        public bool Take(ItemObject item) => Take(item, false);

        /// Something made for these hands, and theirs already as far as both PCs go. With no hand free it goes down instead, or onto the raft: false.
        internal bool Receive(ItemObject item, bool onRaft)
        {
            if (!_load.WouldSwap(item.Def.Size) && Take(item, true)) return true;
            Drop(item, Vector3.zero, onRaft); return false;
        }

        bool Take(ItemObject item, bool given)
        {
            if (!given && !Net.Duo.Free(item)) return false;
            _evicted.Clear();
            var spot = item.transform.position; bool stowed = item.Aboard;
            var slot = _load.Add(item, item.Def.Size, _evicted);
            if (slot == CarrySlot.None) return false;
            // What makes way goes down where the new thing was, so a bad swap is easy to undo.
            foreach (var old in _evicted) if (stowed) { Release(old, old.transform.position, Vector3.zero, true); if (Net.Duo.Stow(old)) Links.Raft.Take(old); } else { Release(old, spot + Vector3.up * 0.25f, Vector3.up * 1.2f + _t.right * 0.6f, true); Net.Duo.PutDown(old); }
            if (!given && !Net.Duo.Claim(item)) { _load.Remove(item); Recount(); return false; }
            if (stowed) { Raft.Current.GiveUp(item); foreach (var c in item.GetComponentsInChildren<Collider>(true)) c.enabled = true; item.Body.interpolation = RigidbodyInterpolation.Interpolate; item.Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; } // off the raft

            var g = new Grip { Item = item, Slot = slot, FromPos = item.transform.position, FromRot = item.transform.rotation };
            var body = BodyOf(item);
            if (body != null)
            {
                g.Kinematic = body.isKinematic; g.Smoothing = body.interpolation;
                if (!body.isKinematic) { body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; }
                body.interpolation = RigidbodyInterpolation.None;
                body.isKinematic = true;
            }
            foreach (var c in item.GetComponentsInChildren<Collider>())
                if (c.enabled) { g.Colliders.Add(c); c.enabled = false; }
            item.Held = true;
            _grips.Add(g);
            Recount();
            return true;
        }

        static Rigidbody BodyOf(ItemObject i) => i.Body != null ? i.Body : i.GetComponent<Rigidbody>();

        // ------------------------------------------------------------------ following the hands

        /// After animation, so nothing lags behind the fingers.
        public void Follow(float dt)
        {
            Prune();
            foreach (var g in _grips)
            {
                g.Blend = Mathf.MoveTowards(g.Blend, 1f, dt / TakeSeconds);
                _pose.At(g.Slot, g.Item.Def, out var pos, out var rot);
                float k = Mathf.SmoothStep(0f, 1f, g.Blend);
                var t = g.Item.transform;
                t.SetPositionAndRotation(Vector3.Lerp(g.FromPos, pos, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.12f), Quaternion.Slerp(g.FromRot, rot, k));
                // Into the coat and out of sight. The object stays active, so whoever owns it can still find it.
                if (g.Slot == CarrySlot.Pocket) t.localScale = PocketScale(g);
            }
            for (int i = _partings.Count - 1; i >= 0; i--)
            {
                var p = _partings[i];
                if (p.Collider == null) { _partings.RemoveAt(i); continue; }
                if (Time.time < p.Until) continue;
                Meet(p.Collider, true);
                _partings.RemoveAt(i);
            }
        }

        readonly Dictionary<ItemObject, Vector3> _scales = new Dictionary<ItemObject, Vector3>();

        Vector3 PocketScale(Grip g)
        {
            if (!_scales.TryGetValue(g.Item, out var s)) _scales[g.Item] = s = g.Item.transform.localScale;
            return s * Mathf.Max(0.001f, 1f - g.Blend);
        }

        // ------------------------------------------------------------------ letting go

        /// Where a throw starts: in front of the chest, held high for a lob and at the waist for a shove.
        public Vector3 ReleasePoint(ItemDef def, Vector3 dir) => InFront(def, dir, ThrowArc.ReleaseHeight(def));

        Vector3 InFront(ItemDef def, Vector3 dir, float height)
        {
            dir.y = 0f; dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : _t.forward;
            float reach = 0.45f + (def.Bounds.z > 1.6f ? 0.2f : def.Bounds.z * 0.5f);
            var chest = _t.position + Vector3.up * height;
            var want = chest + dir * reach;
            if (ShipProbe.Ray(chest, dir, reach + 0.15f, false, out var hit)) want = chest + dir * Mathf.Max(0.05f, hit.distance - 0.2f);
            return want;
        }

        /// Item origins are at the centre of the base; throws are aimed with the middle of the item.
        public static Vector3 BaseFor(ItemDef def, Vector3 middle, Quaternion rot) => middle - rot * Vector3.up * (def.Bounds.y * 0.5f);

        public void Throw(ItemObject item, Vector3 middle, Vector3 velocity, float seconds)
        {
            // Physics moves in steps and drags a little, so it would land short of the drawn arc. Make that up here.
            var flying = BodyOf(item);
            if (flying != null) velocity *= 1f + 0.5f * flying.linearDamping * seconds;
            velocity -= ShipMotion.Gravity * (0.5f * Time.fixedDeltaTime);
            var rot = item.transform.rotation;
            Release(item, BaseFor(item.Def, middle, rot), velocity, false);
            var body = BodyOf(item);
            if (body == null || body.isKinematic) return;
            float spin = item.Def.Size == ItemSize.Heavy ? 0.6f : item.Def.Size == ItemSize.Big ? 1.6f : 5f;
            body.angularVelocity = Vector3.Cross(Vector3.up, velocity).normalized * spin;
            Net.Duo.Thrown(item);
        }

        /// Put down gently, or handed to the raft if standing on it.
        public void Drop(ItemObject item, Vector3 carry, bool onRaft)
        {
            if (item == null) return;
            var at = InFront(item.Def, _t.forward, item.Def.Size == ItemSize.Heavy ? 0.6f : item.Def.Size == ItemSize.Big ? 0.8f : 1.15f);
            Release(item, BaseFor(item.Def, at, _t.rotation), carry + _t.forward * 0.8f, true);
            if (onRaft && Links.Raft != null && Net.Duo.Stow(item)) Links.Raft.Take(item); else Net.Duo.PutDown(item);
        }

        public void DropAll(Vector3 carry, bool onRaft, float scatter)
        {
            Prune();
            while (_load.Count > 0)
            {
                var item = _load.ItemAt(_load.Count - 1);
                var a = Random.insideUnitCircle * scatter;
                Drop(item, carry + new Vector3(a.x, scatter * 0.8f, a.y), onRaft);
            }
        }

        /// Drops what is in the hands. Coat pockets are buttoned, so those things stay put.
        public void DropHands(Vector3 carry, bool onRaft, float scatter)
        {
            Prune();
            for (int i = _load.Count - 1; i >= 0; i--)
            {
                if (_load.SlotAt(i) == CarrySlot.Pocket) continue;
                var a = Random.insideUnitCircle * scatter;
                Drop(_load.ItemAt(i), carry + new Vector3(a.x, scatter * 0.8f, a.y), onRaft);
            }
        }

        /// Something in them, not counting the pockets. And whether it is the oar.
        internal bool HandsBusy => _load.TwoHanded != null || _load.Right != null || _load.Left != null;
        internal bool HoldsOar => _load.TwoHanded != null && _load.TwoHanded.Def.Id == "oar";

        /// What is in the hands goes with the raft's cargo, to be had again by TakeBack. The pockets stay as they are.
        internal void LayDown(List<ItemObject> laid)
        {
            Prune(); laid.Clear();
            for (int i = 0; i < _load.Count; i++) if (_load.SlotAt(i) == CarrySlot.RightHand) laid.Insert(0, _load.ItemAt(i)); else if (_load.SlotAt(i) != CarrySlot.Pocket) laid.Add(_load.ItemAt(i));
            foreach (var item in laid) Drop(item, Vector3.zero, true);
        }

        /// Into the hands they came from, whatever of it is still there. True once there is nothing left to wait for.
        internal bool TakeBack(List<ItemObject> laid)
        {
            foreach (var item in laid) if (item != null && !item.Aboard && !item.Held && Net.Duo.Free(item) && item.gameObject.activeInHierarchy) return false; // not down yet
            foreach (var item in laid) if (item != null && item.Aboard && !item.Held) Take(item);
            laid.Clear(); return true;
        }

        void Release(ItemObject item, Vector3 pos, Vector3 velocity, bool upright, bool asFound = false)
        {
            _load.Remove(item);
            for (int i = 0; i < _grips.Count; i++)
            {
                var g = _grips[i];
                if (!ReferenceEquals(g.Item, item)) continue;
                _grips.RemoveAt(i);
                if (item == null) break;
                var t = item.transform;
                if (_scales.TryGetValue(item, out var s)) { t.localScale = s; _scales.Remove(item); }
                t.SetPositionAndRotation(pos, upright ? Quaternion.Euler(0f, t.eulerAngles.y, 0f) : t.rotation);
                foreach (var c in g.Colliders)
                {
                    if (c == null) continue;
                    c.enabled = true;
                    Meet(c, false);
                    _partings.Add(new Parting { Collider = c, Until = Time.time + 0.4f });
                }
                item.Held = false;
                item.WetSince = -1f;
                var body = BodyOf(item);
                if (body != null)
                {
                    body.position = pos; body.rotation = t.rotation;
                    body.isKinematic = asFound && g.Kinematic;
                    body.interpolation = g.Smoothing;
                    if (!body.isKinematic) { body.linearVelocity = velocity; body.angularVelocity = Vector3.zero; body.WakeUp(); }
                }
                break;
            }
            Recount();
        }

        /// Whether the captain bumps into this. Unity forgets the setting, and complains, when either side is switched off.
        void Meet(Collider c, bool bump)
        {
            if (_cc.enabled && c.enabled && c.gameObject.activeInHierarchy) Physics.IgnoreCollision(_cc, c, !bump);
        }

        /// Let go of everything without throwing it about: the scene is about to be reset.
        public void Forget()
        {
            for (int i = _grips.Count - 1; i >= 0; i--)
            {
                var item = _grips[i].Item;
                if (item != null) Release(item, item.transform.position, Vector3.zero, true, true);
            }
            foreach (var p in _partings) if (p.Collider != null) Meet(p.Collider, true);
            _partings.Clear(); _grips.Clear(); _load.Clear(); _scales.Clear();
            Recount();
        }

        /// Taken out of the hands with nothing said or shown: the friend turned out to have been first, or the run is over.
        internal bool Slip(ItemObject item)
        {
            if (!Has(item)) return false;
            item.Held = false;
            Prune();
            return true;
        }

        /// Someone else may have destroyed or claimed an item while it was held.
        void Prune()
        {
            bool changed = false;
            for (int i = _grips.Count - 1; i >= 0; i--)
            {
                var item = _grips[i].Item;
                if (item != null && item.Held && !item.Aboard) continue;
                if (item != null && _scales.TryGetValue(item, out var s)) item.transform.localScale = s;
                if (!ReferenceEquals(item, null)) _scales.Remove(item);
                if (item != null) foreach (var c in _grips[i].Colliders) if (c != null) c.enabled = true;
                _load.Remove(item); _grips.RemoveAt(i); changed = true;
            }
            if (changed) Recount();
        }

        void Recount()
        {
            _held.Clear();
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < _load.Count; i++)
                    if (_load.SlotAt(i) == CarrySlot.Pocket == (pass == 1)) _held.Add(_load.ItemAt(i).Def);
        }
    }
}
