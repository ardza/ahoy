using UnityEngine;

namespace Ahoy
{
    /// <summary>Where a carried thing sits on a captain's body, for whichever captain and whichever body.</summary>
    public sealed class CarryPose
    {
        readonly Transform _t;
        readonly ICaptainBody _body;
        readonly Quaternion _restL = Quaternion.identity, _restR = Quaternion.identity, _restC = Quaternion.identity;

        /// A big fish lies across both arms, its head to their right.
        internal static readonly Quaternion Across = Quaternion.Euler(0f, 90f, 0f);

        /// Remembers how the hands point at rest, so held things sit level whichever way the bones happen to be turned.
        /// Make this while the body is still in its rest pose. captain stands at the feet and faces the way they do.
        public CarryPose(Transform captain, ICaptainBody body)
        {
            _t = captain; _body = body;
            var inv = Quaternion.Inverse(_t.rotation);
            if (body.HandL != null) _restL = Quaternion.Inverse(inv * body.HandL.rotation);
            if (body.HandR != null) _restR = Quaternion.Inverse(inv * body.HandR.rotation);
            if (body.Carry != null) _restC = Quaternion.Inverse(inv * body.Carry.rotation);
        }

        public void At(CarrySlot slot, ItemDef def, out Vector3 pos, out Quaternion rot)
        {
            var size = def.Bounds;
            var face = _t.rotation;
            switch (slot)
            {
                case CarrySlot.BothHands:
                {
                    // Long things are carried slantwise so they don't spear every doorway.
                    var turn = size.z > 1.6f ? Quaternion.Euler(-14f, 24f, 0f) : ItemCatalog.IsFish(def.Id) ? Across : Quaternion.identity;
                    Vector3 at;
                    if (_body.Carry != null) { at = _body.Carry.position; rot = _body.Carry.rotation * _restC * turn; }
                    else if (_body.HandL != null && _body.HandR != null) { at = (_body.HandL.position + _body.HandR.position) * 0.5f; rot = face * turn; }
                    else { at = _t.position + face * new Vector3(0f, 0.95f, 0.4f); rot = face * turn; }
                    float depth = size.z > 1.6f ? 0.2f : ItemCatalog.IsFish(def.Id) ? size.x : size.z;
                    pos = at + face * Vector3.forward * Mathf.Max(0f, depth * 0.5f - 0.12f) - rot * Vector3.up * (size.y * 0.5f);
                    return;
                }
                case CarrySlot.Pocket:
                    pos = _t.position + face * new Vector3(0.16f, 0.72f, 0.05f); rot = face; return;
                default:
                {
                    bool left = slot == CarrySlot.LeftHand;
                    var hand = left ? _body.HandL : _body.HandR;
                    if (hand == null) { pos = _t.position + face * new Vector3(left ? -0.42f : 0.42f, 0.7f, 0.12f); rot = face; }
                    else { pos = hand.position; rot = Quaternion.Slerp(face, hand.rotation * (left ? _restL : _restR), 0.15f); }
                    // Held by the top when tall (a lantern), round the middle otherwise.
                    pos -= rot * Vector3.up * (def.Id == "torch" ? 0.16f : size.y > 0.4f ? size.y * 0.92f : size.y * 0.5f);
                    return;
                }
            }
        }
    }
}
