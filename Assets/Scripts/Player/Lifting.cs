using UnityEngine;
using Ahoy.Net;

namespace Ahoy
{
    /// <summary>
    /// Two captains ashore helping each other up: what is possible from where they stand. Who has whom is the host's to say
    /// (Duo.Lift), what the captains do about it is in CaptainLift.
    /// </summary>
    public static class Lifting
    {
        /// Only ever acts ashore on the sea leg with a friend there. Set AtStart to false to take it out of the game.
        const bool AtStart = true;
        public static bool Enabled = AtStart;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => Enabled = AtStart;

        /// Where the lifted one's weight rests, above the feet of the one below.
        public const float Shoulder = 1.35f;
        /// Where they are drawn sitting: lower and further back, behind the head and hat of the one below. Only for the eye; reach, headroom and jumping go by Shoulder.
        public static readonly Vector3 Seat = new Vector3(0f, 1.04f, -0.24f);
        /// How high above the feet of whoever stands on the ground a hand can reach, alone and lifted.
        public const float GroundReach = 2.3f, RaisedReach = 4f;
        /// Pulling a friend up: how far below they may be.
        public const float LeastDrop = 1.2f, MostDrop = 4f;
        /// Seconds to get up there, and to be drawn up over an edge.
        public const float UpSeconds = 0.35f, PullSeconds = 1f;
        /// The one below goes at this share of a run.
        public const float Pace = 0.42f;

        /// Can they get a hand to something at this height? Not in the middle of a jump.
        public static bool Reaches(IPlayer p, Vector3 at)
        {
            if (p == null || p.Transform == null) return false;
            float up = at.y - p.Transform.position.y;
            if (ReferenceEquals(p, Captain.Instance) && Captain.Instance.Lifted) return up <= RaisedReach - Shoulder;
            return up <= GroundReach && !Airborne(p.Transform.position);
        }
        static bool Airborne(Vector3 feet) => !ShipProbe.Sphere(feet + Vector3.up * 0.5f, 0.25f, Vector3.down, 0.55f, true, out _);

        /// Is there room for somebody on the shoulders of whoever stands here?
        public static bool Room(Vector3 feet) => ShipProbe.Fits(feet + Vector3.up * Shoulder, CaptainMotor.Radius, CaptainMotor.Height);

        /// Straight up from here, over and down onto that place, with nothing in the way.
        public static bool WayUp(Vector3 from, Vector3 to)
        {
            float rise = to.y - from.y; var flat = to - from; flat.y = 0f;
            if (rise < LeastDrop - 0.5f || rise > MostDrop + 0.4f || flat.magnitude > 3.4f) return false;
            var above = new Vector3(from.x, to.y + 0.05f, from.z);
            if (ShipProbe.Blocked(from + Vector3.up * 0.9f, above + Vector3.up * CaptainMotor.Height)) return false;
            if (ShipProbe.Blocked(above + Vector3.up * 0.9f, to + Vector3.up * 0.95f) || ShipProbe.Blocked(above + Vector3.up * 0.3f, to + Vector3.up * 0.35f)) return false;
            return ShipProbe.Fits(above, CaptainMotor.Radius, CaptainMotor.Height) && ShipProbe.Fits(to, CaptainMotor.Radius, CaptainMotor.Height);
        }

        /// What the captain here could do for the friend there, both standing.
        public static LiftKind For(Vector3 me, Vector3 friend, out Vector3 to)
        {
            to = default;
            var d = me - friend; float rise = d.y; d.y = 0f; float flat = d.magnitude;
            if (flat < 1.6f && Mathf.Abs(rise) < 0.8f)
                return Room(me) && !ShipProbe.Blocked(friend + Vector3.up * 1.2f, me + Vector3.up * (Shoulder + 0.4f)) ? LiftKind.Shoulders : LiftKind.None;
            if (flat < 0.05f || flat > 2.8f || rise < LeastDrop || rise > MostDrop) return LiftKind.None;
            // The first firm place in from the edge, coming from the friend's side.
            var dir = d / flat;
            for (float t = 0.4f; t < flat + 0.9f; t += 0.2f)
            {
                var over = new Vector3(friend.x, me.y + 0.9f, friend.z) + dir * t;
                if (!ShipProbe.Ray(over, Vector3.down, 1.5f, false, out var h) || h.normal.y < 0.65f) continue;
                to = h.point + Vector3.up * 0.03f;
                if (WayUp(friend, to)) return LiftKind.Pull;
            }
            return LiftKind.None;
        }
    }

    /// <summary>The friend as something to take hold of, with the ordinary prompt.</summary>
    public sealed class LiftGrip : MonoBehaviour, IInteractable, IReachable
    {
        LiftKind _kind; Vector3 _to;

        public float Reach => 1.7f;
        public float HoldSeconds => 0f;
        public string Prompt => _kind == LiftKind.Pull ? "Pull up" : "Lift";
        public Vector3 PromptPoint
        {
            get
            {
                var at = transform.position; var me = Captain.Instance;
                if (_kind != LiftKind.Pull || me == null) return at + Vector3.up * 1.1f;
                // Over the edge above their head, where it can be seen.
                var p = me.transform.position; var d = at - p; d.y = 0f;
                return p + Vector3.ClampMagnitude(d, 1f) + Vector3.up * 0.35f;
            }
        }

        public bool CanUse(IPlayer p)
        {
            _kind = LiftKind.None;
            var me = Captain.Instance; var f = Duo.Friend;
            if (!Lifting.Enabled || me == null || !ReferenceEquals(p, me) || f == null || !me.CanLift || !f.CanBeLifted || !Duo.FriendAtSea || Duo.Lift.On) return false;
            _kind = Lifting.For(me.transform.position, transform.position, out _to);
            return _kind != LiftKind.None;
        }

        public void Use(IPlayer p) { if (CanUse(p)) Captain.Instance.TakeHold(_kind, _to); }
    }
}
