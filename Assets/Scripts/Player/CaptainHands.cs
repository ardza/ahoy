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
        ICaptainBody _body;
        Quaternion _restL = Quaternion.identity, _restR = Quaternion.identity, _restC = Quaternion.identity;

        public CaptainHands(CharacterController cc) { _cc = cc; _t = cc.transform; }

        public IReadOnlyList<ItemDef> Held => _held;
        public ItemObject Active => _load.Active;
        public bool TwoHanded => _load.TwoHanded != null;
        public ItemObject TwoHandedItem => _load.TwoHanded;
        public bool WouldSwap(ItemSize s) => _load.WouldSwap(s);

        /// The slowest thing carried sets the pace.
        public float Speed { get { float s = 1f; foreach (var d in _held) s = Mathf.Min(s, d.Speed); return s; } }
        public float Burden => _load.TwoHanded == null ? 0f : _load.TwoHanded.Def.Size == ItemSize.Heavy ? 1f : 0.35f;

        /// Remembers how the hands point at rest, so held things sit level whichever way the bones happen to be turned.
        /// Call while the body is still in its rest pose.
        public void Attach(ICaptainBody body)
        {
            _body = body;
            var inv = Quaternion.Inverse(_t.rotation);
            if (body.HandL != null) _restL = Quaternion.Inverse(inv * body.HandL.rotation);
            if (body.HandR != null) _restR = Quaternion.Inverse(inv * body.HandR.rotation);
            if (body.Carry != null) _restC = Quaternion.Inverse(inv * body.Carry.rotation);
        }

        // ------------------------------------------------------------------ taking

        public void Take(ItemObject item)
        {
            _evicted.Clear();
            var spot = item.transform.position;
            var slot = _load.Add(item, item.Def.Size, _evicted);
            if (slot == CarrySlot.None) return;
            // What makes way goes down where the new thing was, so a bad swap is easy to undo.
            foreach (var old in _evicted) Release(old, spot + Vector3.up * 0.25f, Vector3.up * 1.2f + _t.right * 0.6f, true);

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
                Pose(g, out var pos, out var rot);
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

        void Pose(Grip g, out Vector3 pos, out Quaternion rot)
        {
            var size = g.Item.Def.Bounds;
            var face = _t.rotation;
            switch (g.Slot)
            {
                case CarrySlot.BothHands:
                {
                    // Long things are carried slantwise so they don't spear every doorway.
                    var turn = size.z > 1.6f ? Quaternion.Euler(-14f, 24f, 0f) : Quaternion.identity;
                    Vector3 at;
                    if (_body.Carry != null) { at = _body.Carry.position; rot = _body.Carry.rotation * _restC * turn; }
                    else if (_body.HandL != null && _body.HandR != null) { at = (_body.HandL.position + _body.HandR.position) * 0.5f; rot = face * turn; }
                    else { at = _t.position + face * new Vector3(0f, 0.95f, 0.4f); rot = face * turn; }
                    float depth = size.z > 1.6f ? 0.2f : size.z;
                    pos = at + face * Vector3.forward * Mathf.Max(0f, depth * 0.5f - 0.12f) - rot * Vector3.up * (size.y * 0.5f);
                    return;
                }
                case CarrySlot.Pocket:
                    pos = _t.position + face * new Vector3(0.16f, 0.72f, 0.05f); rot = face; return;
                default:
                {
                    bool left = g.Slot == CarrySlot.LeftHand;
                    var hand = left ? _body.HandL : _body.HandR;
                    if (hand == null) { pos = _t.position + face * new Vector3(left ? -0.42f : 0.42f, 0.7f, 0.12f); rot = face; }
                    else { pos = hand.position; rot = Quaternion.Slerp(face, hand.rotation * (left ? _restL : _restR), 0.15f); }
                    // Held by the top when tall (a lantern), round the middle otherwise.
                    pos -= rot * Vector3.up * (size.y > 0.4f ? size.y * 0.92f : size.y * 0.5f);
                    return;
                }
            }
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
        }

        /// Put down gently, or handed to the raft if standing on it.
        public void Drop(ItemObject item, Vector3 carry, bool onRaft)
        {
            if (item == null) return;
            var at = InFront(item.Def, _t.forward, item.Def.Size == ItemSize.Heavy ? 0.6f : item.Def.Size == ItemSize.Big ? 0.8f : 1.15f);
            Release(item, BaseFor(item.Def, at, _t.rotation), carry + _t.forward * 0.8f, true);
            if (onRaft && Links.Raft != null) Links.Raft.Take(item);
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
