using UnityEngine;

namespace Ahoy
{
    /// Paddling the raft: Throw held, aboard at sea. There it never throws anything unless it is aimed.
    public sealed partial class Captain
    {
        /// So near an edge they kneel at it with whatever they have; with the oar in their hands they go to one from anywhere aboard.
        internal const float EdgeReach = 0.8f; const float KneelIn = 0.33f;
        /// With something else in the hands it has to be meant: a tap does nothing at all.
        const float Meant = 0.2f;

        /// Kneeling at the edge and at it.
        public bool Paddling { get; private set; }
        /// Down at the edge: a shuffle to get there is done on their feet.
        bool Kneeling => Paddling && _down;
        PaddlePose _paddle; int _side; Vector3 _kneel; bool _down, _asks; float _shuffle, _asked, _laidFor;
        /// What they had in their hands: with the cargo while they paddle, and in their hands again when they get up.
        readonly System.Collections.Generic.List<ItemObject> _laid = new System.Collections.Generic.List<ItemObject>(2);

        /// Up onto the raft from beside it.
        internal void ClimbAboard() => _motor.ClimbAboard();

        /// On the raft, or in the air over it or beside it, out at sea: here Throw is the paddle, and nothing is thrown but by aiming.
        internal bool Rows => AtSea.LegSea.Current != null && Links.Raft?.Transform != null && (_motor.OnRaft || Links.Raft.Contains(transform.position, _motor.Grounded ? 0f : 3f)); // landing on her, for one frame they stand and aren't aboard yet
        /// Holding Throw here would paddle.
        internal bool CanPaddle => !Paddling && _motor.OnRaft && Rows && AtEdge(_hands.HoldsOar);

        /// True while the paddle has them. She goes where they look, or where the stick says, and the captain stays put.
        bool TickPaddle(bool press, bool steer, Vector2 stick, float dt, ref Vector3 wish, out Vector3 outward)
        {
            outward = Vector3.zero; var sea = AtSea.LegSea.Current; var raft = Links.Raft?.Transform;
            if (sea == null || raft == null || !_motor.OnRaft) { Paddling = _asks = false; PickUpAgain(steer, dt); sea?.Row(false, false, 0, 0f, 0f); return false; }

            // Only a fresh press begins it, and never one that is a throw.
            if (!press || Paddling || Aiming || _throwIn >= 0f || Striking || _holding != null || EmoteWheelOpen || !InputReader.ThrowHeld && !Controls.ThrowDown) _asks = false;
            else if (Controls.ThrowDown) { _asks = true; _asked = 0f; }
            if (_asks)
            {
                bool oar = _hands.HoldsOar, bites = _eats != BodyAct.Move && _eatTime < EatPose.Taken; // a bite once begun is finished first
                if ((!_hands.HandsBusy || oar || _asked >= Meant) && !bites && AtEdge(oar))
                {
                    _asks = false; Paddling = true; _down = false; _shuffle = 0f; _hands.LayDown(_laid); // it takes both hands
                }
                _asked += dt;
            }
            else if (Paddling && (!steer || !InputReader.ThrowHeld || _motor.Stumbling || Controls.JumpDown)) Paddling = false;
            if (!Paddling) { PickUpAgain(steer, dt); sea.Row(true, false, 0, 0f, 0f); return false; }

            _laidFor = 0f;
            _grabBuffer = 0f; StopHolding(); _reach.Clear();
            // Nothing but the button: she goes where they look. A stick says it more exactly, and pulled back it backs her.
            bool led = stick.sqrMagnitude > 0.04f; var way = Rig.Heading * (led ? new Vector3(stick.x, 0f, stick.y) : Vector3.forward);
            AtSea.LegMotion.Aim(new Vector2(way.x, way.z), sea.State.Heading, out float push, out float turn, sea.State.Turning, !led || stick.y > -0.5f * stick.magnitude, _side);
            // A shuffle to the edge, then still.
            var to = _kneel - _motor.OnBoard; to.y = 0f; float far = to.magnitude;
            if (far < 0.22f || (_shuffle += dt) > 2.5f) _down = true;
            sea.Row(true, _down, _side, push, turn);
            wish = far < 0.05f ? Vector3.zero : raft.rotation * to / far * Mathf.Clamp(far * 1.6f, 0.08f, _down ? 0.2f : far > 0.6f ? 1.6f : 0.6f);
            outward = raft.rotation * _faceOut; outward.y = 0f;
            return true;
        }
        Vector3 _faceOut;

        void PickUpAgain(bool steer, float dt)
        {
            if (_laid.Count == 0) return;
            // Knocked over, off the raft or with something else in hand by now: then it stays where it lies, with the cargo.
            if (!steer || _motor.Stumbling || _motor.Swimming || _hands.HandsBusy || (_laidFor += dt) > 1f) { _laid.Clear(); return; }
            if (_motor.OnRaft && _hands.TakeBack(_laid)) { _body.Grab(); _reach.Clear(); }
        }

        /// Finds the edge to kneel at. The long sides first: that is where a paddle does the most. anywhere: also from further in.
        bool AtEdge(bool anywhere)
        {
            var p = _motor.OnBoard; float hx = ShipLayout.RaftSize.x * 0.5f, hz = ShipLayout.RaftSize.y * 0.5f, x = hx - Mathf.Abs(p.x), z = hz - Mathf.Abs(p.z);
            bool inside = x > EdgeReach && z > EdgeReach; if (inside && !anywhere) return false;
            _side = p.x < 0f ? -1 : 1;
            bool flank = x <= EdgeReach || inside;
            _faceOut = flank ? new Vector3(_side, 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(p.z));
            _kneel = flank ? new Vector3(_side * (hx - KneelIn), 0f, Mathf.Clamp(p.z, -hz + 0.5f, hz - 0.5f)) : new Vector3(Mathf.Clamp(p.x, -hx + 0.5f, hx - 0.5f), 0f, Mathf.Sign(p.z) * (hz - KneelIn));
            // Not in the lap of anyone sitting there.
            if (CrewRig.Current != null) _kneel = CrewRig.Current.ClearAlong(_kneel, flank ? Vector3.forward : Vector3.right, (flank ? hz : hx) - 0.5f);
            return true;
        }
    }
}
