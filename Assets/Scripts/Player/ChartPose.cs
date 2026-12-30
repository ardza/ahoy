using UnityEngine;

namespace Ahoy
{
    /// <summary>A captain holding the map open before them, by its two sides, for either captain. In code on top of whatever the body's clip is doing, so they can walk with it. Call after the body, every frame.</summary>
    public sealed class ChartPose
    {
        /// Where its middle is from the feet, and how far its top is raised.
        public static readonly Vector3 Middle = new Vector3(0f, 0.94f, 0.40f); public const float Tilt = 42f;
        readonly Transform _pivot; readonly EatPose.Arm _right, _left; float _in;

        public ChartPose(Transform pivot, ICaptainBody body) { _pivot = pivot; _right = EatPose.Find(body.HandR); _left = EatPose.Find(body.HandL); }

        float Way => Mathf.SmoothStep(0f, 1f, _in);
        Vector3 At => _pivot.position + _pivot.rotation * Middle;
        Quaternion Turn => _pivot.rotation * Quaternion.Euler(-Tilt, 0f, 0f);

        public void Tick(bool on, float dt)
        {
            _in = Mathf.MoveTowards(_in, on ? 1f : 0f, dt * 4.5f); if (_in <= 0f) return; float k = Way, half = ItemCatalog.Numbered(ItemCatalog.MapNumber).Bounds.x * 0.5f * Mathf.Lerp(0.5f, 1f, k);
            for (int side = -1; side <= 1; side += 2)
            {
                var arm = side < 0 ? _left : _right; if (!arm.Whole) continue;
                // The wrist, so that the fingers have hold of the edge.
                var to = At + Turn * new Vector3(side * (half + 0.02f), -0.03f, -0.15f); EatPose.Bend(arm, Vector3.Lerp(arm.Hand.position, to, k), _pivot.right * (side * 0.8f) - _pivot.up);
            }
        }

        /// The map itself, which otherwise lies small in a pocket. It opens out sideways.
        public void Hold(Transform map)
        {
            if (_in <= 0f) return; float k = Way; map.SetPositionAndRotation(At, Turn); map.localScale = new Vector3(Mathf.Max(0.001f, k), Mathf.Max(0.001f, k), Mathf.Max(0.001f, Mathf.Lerp(0.6f, 1f, k)));
        }
    }
}
