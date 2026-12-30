using UnityEngine;

namespace Ahoy
{
    /// <summary>A captain looking through a spyglass, as the friend sees it: one arm up, the glass at the eye and pointing where they look.</summary>
    public sealed class SpyPose
    {
        readonly Transform _pivot; readonly ICaptainBody _body; readonly EatPose.Arm _right, _left; float _in; Vector3 _eye; Quaternion _way = Quaternion.identity;

        public SpyPose(Transform pivot, ICaptainBody body) { _pivot = pivot; _body = body; _right = EatPose.Find(body.HandR); _left = EatPose.Find(body.HandL); }

        /// left: the right hand has something in it. way: where they look. After the body, every frame.
        public void Tick(bool on, bool left, Quaternion way, float dt)
        {
            _in = Mathf.MoveTowards(_in, on ? 1f : 0f, dt * 6f); if (_in <= 0f) return;
            _way = way; bool l = left && _left.Whole; var arm = l ? _left : _right; var head = _body.Head != null ? _body.Head.position : _pivot.position + _pivot.up * 1.09f;
            _eye = head + _pivot.rotation * new Vector3(l ? -0.045f : 0.045f, 0.13f, 0.17f); if (!arm.Whole) return;
            var to = Vector3.Lerp(arm.Hand.position, _eye + _way * new Vector3(0f, -0.05f, 0.2f), Mathf.SmoothStep(0f, 1f, _in));
            EatPose.Bend(arm, to, _pivot.right * (l ? -1f : 1f) - _pivot.up * 0.5f);
        }

        /// The glass itself, which otherwise lies small in a pocket.
        public void Hold(Transform glass)
        {
            if (_in <= 0f) return; float k = Mathf.SmoothStep(0f, 1f, _in);
            glass.SetPositionAndRotation(_eye + _way * new Vector3(0f, -0.06f, 0.26f), _way); glass.localScale = Vector3.one * Mathf.Max(0.001f, k);
        }
    }
}
