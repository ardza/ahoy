using UnityEngine;

namespace Ahoy
{
    /// Paddling the raft: Grab held at an edge with nothing there to take hold of.
    public sealed partial class Captain
    {
        const float EdgeReach = 0.8f, KneelIn = 0.33f;

        /// Kneeling at the edge and at it.
        public bool Paddling { get; private set; }
        /// Down at the edge: a shuffle to get there is done on their feet.
        bool Kneeling => Paddling && _down;
        readonly CargoPress _cargo = new CargoPress(); bool _waits;
        PaddlePose _paddle; int _side; Vector3 _kneel; bool _down; float _shuffle;

        /// Up onto the raft from beside it.
        internal void ClimbAboard() => _motor.ClimbAboard();

        /// True while Grab belongs to the paddle. She goes where they look, or where the stick says, and the captain stays put.
        bool TickPaddle(bool press, bool steer, Vector2 stick, float dt, ref Vector3 wish, out Vector3 outward)
        {
            outward = Vector3.zero; var sea = AtSea.LegSea.Current; var raft = Links.Raft?.Transform;
            if (sea == null || raft == null || !_motor.OnRaft) { Paddling = _waits = false; _cargo.Cancel(); sea?.Row(false, false, 0, 0f, 0f); return false; }

            // Only a fresh press begins it: whoever is still holding the button after taking something isn't asking to paddle.
            // Over cargo a tap takes the thing and holding on is the paddle.
            bool cargo = !Paddling && press && Using.Here && _reach.FocusItem != null && _reach.FocusItem.Aboard, edge = !Paddling && press && (_reach.Focus == null || cargo) && AtEdge();
            var asked = _cargo.Tick(press && Controls.GrabDown, Controls.GrabHeld, cargo && edge, dt); if (asked == CargoPress.Out.Take && cargo) Take(_reach.FocusItem);
            if (asked != CargoPress.Out.Nothing) _grabBuffer = -1f; _waits = asked != CargoPress.Out.Nothing;
            if (edge && (asked == CargoPress.Out.Paddle || !cargo && Controls.GrabDown))
            {
                Paddling = true; _down = false; _shuffle = 0f;
                if (_hands.Active != null) _hands.DropAll(Vector3.zero, true, 0f); // it takes both hands: whatever is in them goes with the cargo
            }
            else if (Paddling && (!steer || !Controls.GrabHeld || _motor.Stumbling || Controls.JumpDown)) Paddling = false;
            if (!Paddling) { sea.Row(true, false, 0, 0f, 0f); return false; }

            _grabBuffer = 0f; StopHolding(); _reach.Clear();
            // Nothing but Grab: she goes where they look. A stick says it more exactly, and pulled back it backs her.
            bool led = stick.sqrMagnitude > 0.04f; var way = Rig.Heading * (led ? new Vector3(stick.x, 0f, stick.y) : Vector3.forward);
            AtSea.LegMotion.Aim(new Vector2(way.x, way.z), sea.State.Heading, out float push, out float turn, sea.State.Turning, !led || stick.y > -0.5f * stick.magnitude, _side);
            // A shuffle to the edge, then still.
            var to = _kneel - _motor.OnBoard; to.y = 0f; float far = to.magnitude;
            if (far < 0.22f || (_shuffle += dt) > 1.5f) _down = true;
            sea.Row(true, _down, _side, push, turn);
            wish = far < 0.05f ? Vector3.zero : raft.rotation * to / far * Mathf.Clamp(far * 1.6f, 0.08f, _down ? 0.2f : 0.5f);
            outward = raft.rotation * _faceOut; outward.y = 0f;
            return true;
        }
        Vector3 _faceOut;

        /// Finds the edge to kneel at. The long sides first: that is where a paddle does the most.
        bool AtEdge()
        {
            var p = _motor.OnBoard; float hx = ShipLayout.RaftSize.x * 0.5f, hz = ShipLayout.RaftSize.y * 0.5f, x = hx - Mathf.Abs(p.x), z = hz - Mathf.Abs(p.z);
            if (x > EdgeReach && z > EdgeReach) return false;
            _side = p.x < 0f ? -1 : 1;
            bool flank = x <= EdgeReach;
            _faceOut = flank ? new Vector3(_side, 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(p.z));
            _kneel = flank ? new Vector3(_side * (hx - KneelIn), 0f, Mathf.Clamp(p.z, -hz + 0.5f, hz - 0.5f)) : new Vector3(Mathf.Clamp(p.x, -hx + 0.5f, hx - 0.5f), 0f, Mathf.Sign(p.z) * (hz - KneelIn));
            // Not in the lap of anyone sitting there.
            if (CrewRig.Current != null) _kneel = CrewRig.Current.ClearAlong(_kneel, flank ? Vector3.forward : Vector3.right, (flank ? hz : hx) - 0.5f);
            return true;
        }
    }
}
