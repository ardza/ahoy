using UnityEngine;
using Ahoy.Net;

namespace Ahoy
{
    /// Two captains helping each other up: the one below, the one on top, the one pulling and the one pulled.
    public sealed partial class Captain
    {
        const float AskSeconds = 1f, TooFast = 3f;

        /// Has the friend on their shoulders. / Is drawing them up.
        public bool Carrying { get; private set; }
        public bool Pulling { get; private set; }
        /// Up on the friend's shoulders.
        public bool Lifted => _motor != null && _motor.Lifted;
        /// Free to take hold of the friend.
        internal bool CanLift => Steering && _motor.Grounded && !_motor.OnRaft && !_motor.Swimming && !_motor.Stumbling && !_motor.Hauling && !_motor.Lifted && !Paddling && !_hands.TwoHanded && _hands.Active == null;

        FriendCaptain _friend; float _asking, _upT; bool _pulled, _answered; byte _liftNumber; Vector3 _upFrom, _upLast;

        /// The prompt on the friend was taken up. The host has the last word on it.
        internal void TakeHold(LiftKind kind, Vector3 to) { _asking = AskSeconds; Duo.AskLift(kind, to); }

        void ForgetLift() { Carrying = Pulling = _pulled = false; _asking = 0f; }

        /// Before anything else is done with the buttons. True while both arms belong to the friend.
        bool TickLift(bool press, bool steer, float dt, ref Vector3 wish)
        {
            if (!Lifting.Enabled) return false;
            // A friend who has just come is something new to take hold of.
            var f = Duo.Friend; if (!ReferenceEquals(f, _friend)) { _friend = f; _rescan = true; }
            var l = Duo.Lift;
            if (!l.On)
            {
                if (_motor.Lifted) StepDown();
                if (_pulled) { _motor.PullOff(); _pulled = false; }
                if (Carrying || Pulling) _holdSpent = true; // the same press isn't asking for the next thing
                Carrying = Pulling = false;
                _asking = Controls.GrabHeld && steer ? _asking - dt : 0f;
                if (_asking <= 0f) return false;
                wish = Vector3.zero;
                return true;
            }
            _asking = 0f;
            bool fresh = !_answered || l.Number != _liftNumber; _answered = true; _liftNumber = l.Number;
            if (l.By == Duo.Me)
            {
                bool holding = steer && Controls.GrabHeld && !Controls.JumpDown && f != null && !_motor.OnRaft && !_motor.Swimming && !_motor.Stumbling && !_motor.Hauling && !_motor.Sliding && !_motor.Lifted && !_hands.TwoHanded;
                if (!holding) { Duo.EndLift(); Carrying = Pulling = false; _holdSpent = true; return false; }
                Carrying = l.Kind == LiftKind.Shoulders; Pulling = !Carrying;
                if (fresh) { _body.Grab(); _squashSpeed -= Carrying ? 1.6f : 0.6f; Sfx.PlayAt("grab", transform.position, 0.6f); Controls.Rumble(0.3f, 0.3f, 0.12f); }
                if (Pulling) wish = Vector3.zero;
                // Not under a branch that the one on top wouldn't pass.
                else if (wish.sqrMagnitude > 0.01f && !Lifting.Room(transform.position + wish.normalized * 0.4f) && Lifting.Room(transform.position)) wish = Vector3.zero;
                return true;
            }
            Carrying = Pulling = false;
            if (fresh)
            {
                bool able = steer && f != null && !_motor.OnRaft && !_motor.Swimming && !_motor.Stumbling && !_motor.Hauling && !_motor.Lifted && !Paddling;
                if (able && l.Kind == LiftKind.Pull) able = _pulled = _motor.PullUp(l.To, Lifting.PullSeconds);
                else if (able)
                {
                    var at = f.transform.position;
                    able = (at - transform.position).sqrMagnitude < 16f && Lifting.Room(at);
                    if (able) { StopHolding(); _reach.Clear(); _upFrom = _upLast = transform.position; _upT = 0f; _motor.GoUp(); Sfx.PlayAt("grab", transform.position, 0.5f); Controls.Rumble(0.15f, 0.3f, 0.12f); }
                }
                if (!able) { Duo.EndLift(); return false; }
            }
            if (_pulled)
            {
                if (!_motor.Hauling) { _pulled = false; Duo.EndLift(); return false; } // up
                if ((!steer || press && Controls.JumpDown) && _motor.PullOff()) { _pulled = false; Duo.EndLift(); return false; }
                return true;
            }
            if (!_motor.Lifted) { Duo.EndLift(); return false; } // put somewhere else meanwhile
            if (!steer || f == null || _motor.Stumbling) { Duo.EndLift(); StepDown(); }
            else if (press && Controls.JumpDown)
            {
                Duo.EndLift(); _motor.ComeDown(wish * 5f + Vector3.up * CaptainMotor.JumpSpeed);
                Sfx.PlayAt("jump", transform.position, 0.6f); _squashSpeed += 2.6f;
            }
            return false; // the hands are their own
        }

        /// After the friend's captain has been put where they are this frame, and before the camera looks.
        void RideAlong(float dt)
        {
            if (!_motor.Lifted) return;
            var f = Duo.Friend;
            if (f == null || !Duo.Lift.On) return; // seen to in the next Update
            var to = f.transform.position + Vector3.up * Lifting.Shoulder;
            _upT = Mathf.Min(1f, _upT + dt / Lifting.UpSeconds);
            if (_upT >= 1f && ((to - _upLast).magnitude > TooFast * Mathf.Max(dt, 0.02f) + 1f || !ShipProbe.Fits(to, CaptainMotor.Radius, CaptainMotor.Height))) { Duo.EndLift(); StepDown(); return; }
            float k = Mathf.SmoothStep(0f, 1f, _upT);
            // Up a little ahead of over, so nobody goes up through the friend's back.
            var at = Vector3.Lerp(_upFrom, to, k); at.y = Mathf.Lerp(_upFrom.y, to.y, Mathf.Sin(k * Mathf.PI * 0.5f));
            _upLast = at;
            _motor.UpAt(at, Mathf.LerpAngle(transform.eulerAngles.y, f.transform.eulerAngles.y, 1f - Mathf.Exp(-14f * dt)), f.Velocity);
        }

        /// Off the shoulders to whichever side there is ground to stand on, behind the friend for choice.
        void StepDown()
        {
            var at = transform.position; var back = -transform.forward; back.y = 0f; var way = Vector3.zero;
            for (int i = 0; i < 8; i++)
            {
                var d = Quaternion.Euler(0f, (i % 2 == 0 ? 1f : -1f) * 45f * ((i + 1) / 2), 0f) * back;
                var by = at + d * 0.9f;
                if (ShipProbe.Blocked(at + Vector3.up * 0.8f, by + Vector3.up * 0.8f) || !ShipProbe.Fits(by, CaptainMotor.Radius, CaptainMotor.Height) || !ShipProbe.Ray(by + Vector3.up * 0.3f, Vector3.down, 2.6f, false, out var h) || h.normal.y < 0.6f) continue;
                way = d; break;
            }
            _motor.ComeDown(way * 2f + Vector3.up * 1.2f);
        }
    }
}
