using UnityEngine;

namespace Ahoy
{
    /// How one of the crew is to be shown ashore. In the world, and worked out already.
    public struct CrewAshore
    {
        public AtSea.AshorePhase Phase;
        public Vector3 At; public float Yaw;
        /// Metres a second over the ground, as it is seen. Below 0 they go backwards.
        public float Speed;
        /// Deep enough to swim.
        public bool Wet;
        /// What they have the other end of, if anything.
        public ItemObject Load;
        /// Things in their arms, and where that puts each hand. In the world.
        public bool Arms; public Vector3 Left, Right;
    }

    /// <summary>
    /// Puts the hands of one of the crew to the thing they carry, after their clip has moved them. The model's own arm bones are turned at the
    /// shoulder and the elbow, no more than they are long.
    /// </summary>
    [DefaultExecutionOrder(120)] // after both captains have put what they hold in their hands
    public sealed class CrewGrip : MonoBehaviour
    {
        struct Arm { public Transform Upper, Fore, Hand; public bool Any => Upper != null && Fore != null && Hand != null; }
        Arm _left, _right; ItemObject _load; float _hold; bool _arms; Vector3 _toLeft, _toRight;

        void Start()
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
                switch (t.name)
                {
                    case "upper_arm_L": _left.Upper = t; break; case "forearm_L": _left.Fore = t; break; case "hand_L": _left.Hand = t; break;
                    case "upper_arm_R": _right.Upper = t; break; case "forearm_R": _right.Fore = t; break; case "hand_R": _right.Hand = t; break;
                }
        }

        /// This one, from now on, or null to let go.
        public void Hold(ItemObject load) { _load = load; _arms = false; }
        /// Each hand here: something in their arms.
        public void Cradle(Vector3 left, Vector3 right) { _load = null; _arms = true; _toLeft = left; _toRight = right; }

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f); _hold = Mathf.MoveTowards(_hold, _load != null || _arms ? 1f : 0f, dt * 6f);
            if (_hold <= 0f || !_left.Any || !_right.Any) return;
            if (_arms) { Bend(_left, _toLeft); Bend(_right, _toRight); return; }
            if (_load == null) return;
            // Under its near edge, a little in from the corners.
            var size = _load.Def.Bounds; var mid = _load.transform.position + _load.transform.up * (size.y * 0.3f); var way = transform.position - mid; way.y = 0f; way = way.sqrMagnitude > 1e-4f ? way.normalized : transform.forward;
            var side = Vector3.Cross(Vector3.up, way); var edge = mid + way * (Mathf.Min(size.z, size.x) * 0.5f - 0.03f); float half = Mathf.Min(0.3f, size.x * 0.4f);
            bool leftIsAlong = Vector3.Dot(_left.Upper.position - _right.Upper.position, side) > 0f;
            Bend(_left, edge + side * (leftIsAlong ? half : -half)); Bend(_right, edge + side * (leftIsAlong ? -half : half));
        }

        void Bend(in Arm a, Vector3 to)
        {
            Vector3 s = a.Upper.position, e = a.Fore.position, h = a.Hand.position; float up = (e - s).magnitude, low = (h - e).magnitude;
            var way = to - s; float far = Mathf.Clamp(way.magnitude, Mathf.Abs(up - low) + 0.02f, (up + low) * 0.995f); if (up < 1e-3f || low < 1e-3f || way.sqrMagnitude < 1e-6f) return; way.Normalize();
            // The elbow hangs down and a little out.
            var hang = Vector3.down + (s - transform.position - Vector3.up * (s.y - transform.position.y)).normalized * 0.4f; hang -= way * Vector3.Dot(hang, way); hang = hang.sqrMagnitude > 1e-4f ? hang.normalized : transform.right;
            float along = (up * up + far * far - low * low) / (2f * far), out_ = Mathf.Sqrt(Mathf.Max(0f, up * up - along * along));
            var elbow = s + way * along + hang * out_; var hand = s + way * far; var turned = a.Hand.rotation;
            var upper = Quaternion.FromToRotation(e - s, elbow - s) * a.Upper.rotation; a.Upper.rotation = Quaternion.Slerp(a.Upper.rotation, upper, _hold);
            e = a.Fore.position; h = a.Hand.position; var fore = Quaternion.FromToRotation(h - e, hand - e) * a.Fore.rotation; a.Fore.rotation = Quaternion.Slerp(a.Fore.rotation, fore, _hold);
            a.Hand.rotation = Quaternion.Slerp(a.Hand.rotation, turned, 0.5f);
        }
    }
}
