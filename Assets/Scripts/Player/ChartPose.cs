using UnityEngine;

namespace Ahoy
{
    /// <summary>A captain holding the map open before them, by its two sides, for either captain. In code on top of whatever the body's clip is doing, so they can walk with it. Call after the body, every frame.</summary>
    public sealed class ChartPose
    {
        /// Where its middle is from the feet, and how far its top is raised.
        public static readonly Vector3 Middle = new Vector3(0f, 0.94f, 0.38f); public const float Tilt = 42f;
        readonly Transform _pivot; readonly EatPose.Arm _right, _left; readonly Transform[] _rightHand, _leftHand; float _in;

        public ChartPose(Transform pivot, ICaptainBody body) { _pivot = pivot; _right = EatPose.Find(body.HandR); _left = EatPose.Find(body.HandL); _rightHand = Fingers(body.HandR); _leftHand = Fingers(body.HandL); }

        /// The roots of the first and the last finger, which say how a hand is turned; null where there are none.
        static Transform[] Fingers(Transform hand)
        {
            Transform a = null, b = null; if (hand != null) foreach (var t in hand.GetComponentsInChildren<Transform>()) if (t.name.StartsWith("index_1")) a = t; else if (t.name.StartsWith("pinky_1")) b = t; return a != null && b != null ? new[] { a, b } : null;
        }

        float Way => Mathf.SmoothStep(0f, 1f, _in);
        Vector3 At => _pivot.position + _pivot.rotation * Middle;
        Quaternion Turn => _pivot.rotation * Quaternion.Euler(-Tilt, 0f, 0f);

        public void Tick(bool on, float dt)
        {
            _in = Mathf.MoveTowards(_in, on ? 1f : 0f, dt * 4.5f); if (_in <= 0f) return; float k = Way, half = ItemCatalog.Numbered(ItemCatalog.MapNumber).Bounds.x * 0.5f * Mathf.Lerp(0.5f, 1f, k);
            for (int side = -1; side <= 1; side += 2)
            {
                var arm = side < 0 ? _left : _right; if (!arm.Whole) continue;
                // Its edge lies on the first finger with the thumb on top of it, the other fingers curled in underneath. All measured from there back to the wrist.
                Vector3 up = Turn * Vector3.up, ahead = Turn * new Vector3(-0.22f * side, 0f, 1f).normalized, inward = Turn * new Vector3(-side, 0f, -0.22f).normalized;
                var to = At + Turn * new Vector3(side * (half - 0.022f), 0.02f * k, -0.13f) - ahead * 0.09f - up * 0.064f - inward * 0.045f;
                EatPose.Bend(arm, Vector3.Lerp(arm.Hand.position, to, k), _pivot.right * (side * 0.8f) - _pivot.up); var f = side < 0 ? _leftHand : _rightHand; if (f == null) continue;
                Vector3 thumb = f[0].position - f[1].position, reach = (f[0].position + f[1].position) * 0.5f - arm.Hand.position; if (thumb.sqrMagnitude < 1e-8f || reach.sqrMagnitude < 1e-8f) continue;
                arm.Hand.rotation = Quaternion.Slerp(arm.Hand.rotation, Quaternion.LookRotation(ahead, up) * Quaternion.Inverse(Quaternion.LookRotation(reach, thumb)) * arm.Hand.rotation, k);
            }
        }

        /// The map itself, which otherwise lies small in a pocket. It opens out sideways.
        public void Hold(Transform map)
        {
            if (_in <= 0f) return; float k = Way; map.SetPositionAndRotation(At, Turn); map.localScale = new Vector3(Mathf.Max(0.001f, k), Mathf.Max(0.001f, k), Mathf.Max(0.001f, Mathf.Lerp(0.6f, 1f, k)));
        }
    }
}
