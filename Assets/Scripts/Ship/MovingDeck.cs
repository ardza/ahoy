using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// Something you can stand on that moves by script: the raft and the fallen mast. It moves early in the frame,
    /// before anyone standing on it. Whoever rides it adds DeltaAt(feet) to their own movement.
    /// </summary>
    public sealed class MovingDeck : MonoBehaviour
    {
        Vector3 _wasPos;
        Quaternion _wasRot = Quaternion.identity;
        float _dt = 1f;
        bool _started;

        public void MoveTo(Vector3 pos, Quaternion rot, float dt)
        {
            var t = transform;
            _wasPos = _started ? t.position : pos;
            _wasRot = _started ? t.rotation : rot;
            _started = true;
            _dt = dt;
            t.SetPositionAndRotation(pos, rot);
        }

        /// After a jump cut, so nobody is dragged along by it.
        public void Cut() => _started = false;

        /// How far a point fixed to this deck moved this frame, given where it was before.
        public Vector3 DeltaAt(Vector3 before) =>
            transform.position + transform.rotation * (Quaternion.Inverse(_wasRot) * (before - _wasPos)) - before;

        public Vector3 VelocityAt(Vector3 p) => _dt > 1e-5f ? DeltaAt(p) / _dt : Vector3.zero;

        public static MovingDeck Under(Collider c) => c == null ? null : c.GetComponentInParent<MovingDeck>();
    }
}
