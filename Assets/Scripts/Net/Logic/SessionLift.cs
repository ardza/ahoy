using UnityEngine;

namespace Ahoy.Net
{
    public enum LiftKind : byte { None, /* one stands on the other's shoulders */ Shoulders, /* one draws the other up to where they are */ Pull }

    /// <summary>One captain helping the other up, or nobody.</summary>
    public struct LiftNow
    {
        public LiftKind Kind;
        /// The one underneath, or the one pulling: 0 the host, 1 the guest.
        public byte By;
        /// One more for each, so that nobody ends a later one by mistake.
        public byte Number;
        /// Pull: where the friend's feet are to end up.
        public Vector3 To;
        public bool On => Kind != LiftKind.None;
    }

    // Captains lifting each other. The host says who has whom, so two who reach out at once can't both be on top. Either may end it
    // at any moment without asking. Where the lifted one is never crosses the line as a place: each PC puts them on the shoulders it shows.
    public sealed partial class Session
    {
        /// A friend not heard from for this long isn't there to hold on to.
        public const float LiftQuiet = 1f;

        LiftNow _lift; bool _liftEndedHere;

        /// Who has whom, as far as this PC knows. What this PC ended is over at once.
        public LiftNow Lift => _lift;
        /// The last one ended because this PC said so.
        public bool LiftEndedHere => _liftEndedHere;

        /// This captain would like to. If it comes to anything, Lift says so, for the guest after a moment.
        public void AskLift(LiftKind kind, Vector3 to = default)
        {
            if (kind == LiftKind.None || _lift.On || !FriendHere || _shown.Stage != Stage.Sea) return;
            if (IsHost) { BeginLift(kind, 0, to); return; }
            if (_said >= MostShots) return;
            _said++; SendHand(kind, 0, to);
        }

        /// Either of them, whatever the reason.
        public void EndLift()
        {
            if (!_lift.On) return;
            _lift.Kind = LiftKind.None; _liftEndedHere = true;
            if (!FriendHere) return;
            if (IsHost) SendLift(); else SendHand(LiftKind.None, _lift.Number, default);
        }

        void ForgetLift() { _lift.Kind = LiftKind.None; _liftEndedHere = false; }

        void StepLift()
        {
            if (!_lift.On) return;
            if (!FriendHere || _shown.Stage != Stage.Sea) { ForgetLift(); return; }
            if (_silence > LiftQuiet || _shown.Fates[0] != Fate.Playing || _shown.Fates[1] != Fate.Playing) EndLift();
        }

        /// Host. The PC that asks has looked at what is around them, and so will the lifted one's; this is only whether it makes sense at all.
        void BeginLift(LiftKind kind, byte by, Vector3 to)
        {
            if (_lift.On || !_showing || !_friend.Any || _silence > LiftQuiet || _truth.Fates[0] != Fate.Playing || _truth.Fates[1] != Fate.Playing) return;
            ref readonly var them = ref _friend.Now;
            if (_me.OnRaft || them.OnRaft || _me.InWater || them.InWater || _me.Hidden || them.Hidden) return;
            var from = by == 0 ? _me.Pos : them.Pos; var other = by == 0 ? them.Pos : _me.Pos;
            var d = from - other; float rise = d.y; d.y = 0f;
            if (kind == LiftKind.Shoulders ? d.magnitude > 3f || Mathf.Abs(rise) > 1.5f : d.magnitude > 4.5f || rise < 0.8f || rise > 5f || (to - from).magnitude > 4f) return;
            _lift = new LiftNow { Kind = kind, By = by, Number = (byte)(_lift.Number + 1), To = kind == LiftKind.Pull ? to : Vector3.zero };
            _liftEndedHere = false;
            SendLift();
        }

        void SendLift() { _w.Begin(Msg.Lift); _w.Byte(_truth.Run); _w.Byte((byte)_lift.Kind); _w.Byte(_lift.By); _w.Byte(_lift.Number); _w.Far(_lift.To); SendReliable(); }
        /// Guest: takes hold, or with None lets go of the one with this number.
        void SendHand(LiftKind kind, byte number, Vector3 to) { _w.Begin(Msg.Hand); _w.Byte(_shown.Run); _w.Byte((byte)kind); _w.Byte(number); _w.Far(to); SendReliable(); }

        bool ReadLift()
        {
            byte run = _r.Byte(); var l = new LiftNow { Kind = (LiftKind)_r.Byte((int)LiftKind.Pull), By = _r.Byte(1), Number = _r.Byte(), To = _r.Far() };
            if (!_r.Done) return false;
            if (run != _shown.Run || _shown.Stage != Stage.Sea) return true;
            if (_lift.On || l.On) _liftEndedHere = false;
            _lift = l;
            return true;
        }

        bool ReadHand()
        {
            byte run = _r.Byte(); var kind = (LiftKind)_r.Byte((int)LiftKind.Pull); byte number = _r.Byte(); var to = _r.Far();
            if (!_r.Done) return false;
            if (run != _shown.Run || _shown.Stage != Stage.Sea) return true;
            if (kind != LiftKind.None) BeginLift(kind, 1, to);
            else if (_lift.On && _lift.Number == number) { _lift.Kind = LiftKind.None; _liftEndedHere = false; SendLift(); }
            return true;
        }
    }
}
