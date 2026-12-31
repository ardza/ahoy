using System;
using UnityEngine;
using Ahoy.AtSea;

namespace Ahoy.Net
{
    // The first leg at sea. The host steps the voyage and says how all of it stands twenty times a second, so a lost message
    // needs no mending and someone who comes late needs nothing special. The guest says what its captain is doing, and sees its
    // own strokes at once: it takes the host's last word and works out from there what will have come of them.
    public sealed partial class Session
    {
        const float LegEvery = 1f / 20f, RowEvery = 1f / 30f, IdleRowEvery = 0.2f;
        /// A friend not heard from for this long has let go of paddle and rope, as far as anyone can tell.
        const double RowLasts = 0.5;
        const int MostDeeds = 16;

        LegState _leg = LegState.New(), _legIn = LegState.New();
        LegAsk _row, _rowSaid, _friendRow;
        double _rowHeard = -9; uint _rowTime, _legTime, _legAt; bool _rowed, _legSet;
        readonly LegAsk[] _deeds = new LegAsk[MostDeeds]; int _deedCount;
        float _legDue, _rowDue, _trip = -1f;
        readonly LegAhead _ahead = new LegAhead();

        void ForgetLeg() { _legSet = false; _legTime = 0; _ahead.Reset(); _row = _rowSaid = default; _trip = -1f; _fishWord = default; ForgetRaft(); ForgetBody(); ForgetChart(); }
        void ForgetRowing() { _friendRow = default; _rowed = false; _rowTime = 0; _rowHeard = -9; _deedCount = _fishAsked = 0; ForgetChart(); }

        // ------------------------------------------------------------------ what the game says and asks

        /// Host: how everything stands, after stepping it.
        public void ShowLeg(in LegState s) { if (!IsHost || _truth.Stage != Stage.Sea) return; _leg.CopyFrom(s); _legSet = true; _legAt = Stamp; }

        /// Guest: how to show everything this frame. Smooth already, and with this captain's own paddling in it. False before the first word.
        public bool Leg(ref LegState into)
        {
            if (IsHost || !_legSet || !_ahead.Any || _shown.Stage != Stage.Sea) return false;
            into.CopyFrom(_ahead.Now); TakeBody(ref into);
            // The rope is in this captain's hands the moment they take it, if nobody else has it, and out of them when they let go.
            bool leaning = _row.Hold == LegHold.Rope;
            if (leaning && into.RopeBy == 0) into.RopeBy = 2; else if (!leaning && into.RopeBy == 2) into.RopeBy = 0;
            return true;
        }

        /// What this PC's captain is doing and asking for at sea, every frame. What is asked for once must be there for one frame only.
        public void Ask(in LegAsk a)
        {
            if (_shown.Stage != Stage.Sea) return;
            _row = a.Held;
            if (IsHost || !FriendHere) return;
            _ahead.Did(_now, _row);
            if (a.Deed == LegDeed.None || _said >= MostShots) return;
            _said++;
            _w.Begin(Msg.Deed); _w.Byte(_shown.Run); _w.Byte((byte)a.Deed); _w.Byte(a.Which); SendReliable();
        }

        /// Host: something the friend asked for once and nobody has dealt with yet, in the order they asked.
        public bool FriendDeed(out LegAsk a)
        {
            a = default;
            if (_deedCount == 0) return false;
            a = FriendRow; a.Deed = _deeds[0].Deed; a.Which = _deeds[0].Which;
            _deedCount--; for (int i = 0; i < _deedCount; i++) _deeds[i] = _deeds[i + 1];
            return true;
        }

        /// Host: what the friend's captain is doing at sea, as far as this PC has heard.
        public LegAsk FriendRow
        {
            get
            {
                if (!FriendHere) return default;
                var a = _friendRow;
                if (_now - _rowHeard > RowLasts) { a.Paddling = false; a.Push = a.Turn = 0f; a.Hold = LegHold.None; }
                return a;
            }
        }

        /// How far the friend is through their stroke, 0..1, in step with how the raft moves here.
        public float FriendStroke => IsHost ? _leg.Stroke1 : _ahead.Now.Stroke0;

        // ------------------------------------------------------------------ sending

        void SpeakOfLeg(float dt)
        {
            if (_shown.Stage != Stage.Sea) return;
            if (IsHost)
            {
                SpeakOfRaft(dt); SpeakOfBody(dt); if (!Due(ref _legDue, dt, LegEvery) || !_legSet) return;
                _w.Begin(Msg.Leg); _w.Byte(_truth.Run); _w.UInt(_legAt); LegWire.Write(_w, _row); LegWire.Write(_w, _leg); SendLatest();
                return;
            }
            _rowDue += dt;
            // Something held is said as often as paddling: it lapses there when it isn't heard.
            bool idle = !_row.Paddling && !_rowSaid.Paddling && _row.Aboard == _rowSaid.Aboard && _row.Hold == LegHold.None && _rowSaid.Hold == LegHold.None;
            if (_rowDue < (idle ? IdleRowEvery : RowEvery)) return;
            _rowDue = 0f; _rowSaid = _row;
            _w.Begin(Msg.Row); _w.Byte(_shown.Run); _w.UInt(Stamp); LegWire.Write(_w, _row); SendLatest();
        }

        // ------------------------------------------------------------------ hearing

        bool ReadLeg()
        {
            byte run = _r.Byte(); uint time = _r.UInt(); var host = LegWire.ReadAsk(_r); LegWire.Read(_r, ref _legIn);
            if (!_r.Done) return false;
            if (run != _shown.Run || _shown.Stage != Stage.Sea || _legSet && time <= _legTime) return true;
            _legSet = true; _legTime = time;
            _legIn.Raft = _raftWord; TakeBody(ref _legIn); _ahead.Told(_legIn, host, time / 1000.0);
            return true;
        }

        bool ReadRow()
        {
            byte run = _r.Byte(); uint time = _r.UInt(); var a = LegWire.ReadAsk(_r);
            if (!_r.Done) return false;
            if (run != _shown.Run || _shown.Stage != Stage.Sea || _rowed && time <= _rowTime) return true;
            _rowed = true; _rowTime = time; _friendRow = a; _rowHeard = _now;
            return true;
        }

        bool ReadDeed()
        {
            byte run = _r.Byte(); var a = new LegAsk { Deed = (LegDeed)_r.Byte((int)LegWire.LastDeed), Which = _r.Byte() };
            if (!_r.Done || a.Deed == LegDeed.None) return false;
            if (run == _shown.Run && _shown.Stage == Stage.Sea && _truth.Fates[1] == Fate.Playing && _deedCount < MostDeeds) _deeds[_deedCount++] = a;
            return true;
        }

        void StepLeg(float dt)
        {
            if (IsHost || !_legSet || _shown.Stage != Stage.Sea) return;
            // How long ago the host's word was true, and how long what this captain does takes to count there.
            // A better guess at the length of the line is taken up slowly, or the raft would hop.
            _trip = _trip < 0f ? RoundTrip : Mathf.MoveTowards(_trip, RoundTrip, 0.05f * dt);
            _ahead.Step(_now, SharedTime - _ahead.Time + _trip * 0.5, dt);
        }
    }

    /// <summary>
    /// The voyage as the guest sees it: the host's last word, plus what both captains have been doing since. When the next word
    /// says otherwise the difference is made up over a moment, so nothing jumps.
    /// </summary>
    public sealed class LegAhead
    {
        struct Doing { public double Since; public LegAsk What; }

        const int Kept = 128;
        const double Grain = 0.015, Furthest = 1.5;
        const float Ease = 7f, TooFar = 8f, SlowEase = 0.1f;

        readonly Doing[] _did = new Doing[Kept]; int _count;
        LegState _told = LegState.New(), _now = LegState.New();
        LegAsk _host;
        bool _news;
        // What was last shown, and how far that is from where it is reckoned to be, with the speed of both: neither place nor speed jumps.
        Vector2 _off, _offSpeed; float _turnOff, _turnSpeed, _hatch;
        readonly LegCrab[] _crabs = new LegCrab[LegState.CrabCount];
        readonly LegMate[] _crew = new LegMate[LegState.CrewCount];
        Vector2 _sharkAt; float _sharkHeading; bool _shark;

        /// There is something to show.
        public bool Any { get; private set; }
        /// When the host's last word was true, on the host's clock.
        public double Time { get; private set; }
        public ref LegState Now => ref _now;

        public void Reset() { _count = 0; Any = _news = false; Settle(); }
        void Settle() { _off = _offSpeed = Vector2.zero; _turnOff = _turnSpeed = 0f; }

        /// What this captain does from this moment on.
        public void Did(double now, in LegAsk a)
        {
            if (_count > 0)
            {
                ref var last = ref _did[_count - 1];
                if (Alike(last.What, a)) return;
                if (now - last.Since < Grain) { last.What = a; return; }
            }
            if (_count == Kept) { _count--; Array.Copy(_did, 1, _did, 0, _count); }
            _did[_count++] = new Doing { Since = now, What = a };
        }

        static bool Alike(in LegAsk a, in LegAsk b) => a.Aboard == b.Aboard && a.Paddling == b.Paddling && a.Side == b.Side && a.Push == b.Push && a.Turn == b.Turn && a.Hold == b.Hold && a.At == b.At;

        public void Told(in LegState s, in LegAsk host, double time) { _told.CopyFrom(s); _host = host; Time = time; _news = true; }

        /// now: this PC's clock. behind: seconds of what this captain did that the host's word doesn't count yet.
        public void Step(double now, double behind, float dt)
        {
            behind = Math.Max(0.0, Math.Min(Furthest, behind));
            var speed = _now.Velocity + _offSpeed; float turning = _now.Turning + _turnSpeed;
            var at = _now.At + speed * dt; float heading = _now.Heading + turning * dt;
            _now.CopyFrom(_told);
            double t = now - behind;
            int i = 0; while (i + 1 < _count && _did[i + 1].Since <= t) i++;
            while (now - t > 1e-5)
            {
                double until = i + 1 < _count ? Math.Min(now, _did[i + 1].Since) : now; float h = (float)(until - t);
                var mine = _count > 0 ? _did[i].What : default;
                if (h > 0f) { if (mine.Aboard || _host.Aboard) LegMotion.Step(ref _now, _host, mine, h); else _now.Time += h; }
                t = Math.Max(t, until); i++;
            }
            if (_news && Any)
            {
                _off = at - _now.At; _offSpeed = speed - _now.Velocity; _turnSpeed = turning - _now.Turning; _turnOff = heading - _now.Heading; _turnOff -= 360f * Mathf.Round(_turnOff / 360f);
                if (_off.sqrMagnitude > TooFar * TooFar || Math.Abs(_turnOff) > 60f) Settle();
            }
            float keep = Mathf.Exp(-Ease * dt); var pull = _offSpeed + _off * Ease; float twist = _turnSpeed + _turnOff * Ease;
            _off = (_off + pull * dt) * keep; _offSpeed = (_offSpeed - pull * (Ease * dt)) * keep;
            _turnOff = (_turnOff + twist * dt) * keep; _turnSpeed = (_turnSpeed - twist * (Ease * dt)) * keep;
            _now.At += _off; _now.Heading += _turnOff;
            Slow(dt);
            _news = false; Any = true;
        }

        /// What only the host moves, and not fast: eased from one word to the next.
        void Slow(float dt)
        {
            float k = Any ? 1f - Mathf.Exp(-dt / SlowEase) : 1f;
            _now.Hatch = _hatch += (_now.Hatch - _hatch) * k;
            for (int i = 0; i < _crabs.Length; i++)
            {
                ref var c = ref _crabs[i]; var to = _now.Crabs[i]; bool jump = (to.At - c.At).sqrMagnitude > 9f || c.Phase == LegCrabPhase.Buried;
                c.At += (to.At - c.At) * (jump ? 1f : k); c.Heading = Pack.Wrap(c.Heading + Pack.Between(c.Heading, to.Heading) * (jump ? 1f : k), 360f); c.Phase = to.Phase; c.Carries = to.Carries;
                _now.Crabs[i] = c;
            }
            // Whoever stands up from their seat starts there, and not where they last sat down.
            for (int i = 0; i < _crew.Length; i++)
            {
                ref var c = ref _crew[i]; var to = _now.Crew[i]; bool jump = c.Phase == AshorePhase.Seated || (to.At - c.At).sqrMagnitude > 9f; float by = jump ? 1f : k;
                var at = c.At + (to.At - c.At) * by; float heading = Pack.Wrap(c.Heading + Pack.Between(c.Heading, to.Heading) * by, 360f); c = to; c.At = at; c.Heading = heading; _now.Crew[i] = c;
            }
            // Coming at the raft it is reckoned from the raft as it is shown here and from the moment of the bite, so nothing need be waited for.
            ref var h = ref _now.Shark; if (h.Phase == SharkPhase.None) { _shark = false; return; }
            if (h.Comes && !_shark) SharkRules.Place(ref h, _now.Time, _now.At, _now.Heading); else if (h.Comes) SharkRules.Swum(ref h, _now.Time, _now.At, _now.Heading, _sharkAt, _sharkHeading, dt, SharkRules.CatchUp);
            else if (_shark && (h.At - _sharkAt).sqrMagnitude < SharkRules.OutOfSight * SharkRules.OutOfSight) { h.At = _sharkAt + Vector2.ClampMagnitude((h.At - _sharkAt) * k, SharkRules.Swims * SharkRules.CatchUp * dt); h.Heading = Pack.Wrap(_sharkHeading + Pack.Between(_sharkHeading, h.Heading) * k, 360f); }
            _sharkAt = h.At; _sharkHeading = h.Heading; _shark = true;
        }
    }

    /// <summary>How the leg looks on the wire.</summary>
    public static class LegWire
    {
        /// Further than anyone paddles.
        const float FarOff = 20000f;
        public const LegDeed LastDeed = LegDeed.Body;
        const int LastHold = (int)LegHold.WakeWet, AllMore = 2047, LastCrab = (int)LegCrabPhase.Fleeing, LastAshore = (int)AshorePhase.GivingUp, LastShark = (int)SharkPhase.Dead, LastDid = (int)SharkDid.Hauled;

        public static void Write(Writer w, in LegAsk a)
        {
            w.Byte((byte)((a.Aboard ? 1 : 0) | (a.Paddling ? 2 : 0) | (a.Side + 1) << 2 | (int)a.Hold << 4)); w.Byte(a.At);
            w.Byte((byte)Pack.Whole(a.Push * 100f + 100f, 0, 200)); w.Byte((byte)Pack.Whole(a.Turn * 100f + 100f, 0, 200));
        }

        public static LegAsk ReadAsk(Reader r)
        {
            int f = r.Byte(), side = f >> 2 & 3, hold = f >> 4; if (side > 2 || hold > LastHold) { r.Fail(); return default; }
            var a = new LegAsk { Aboard = (f & 1) != 0, Paddling = (f & 2) != 0, Side = (sbyte)(side - 1), Hold = (LegHold)hold, At = r.Byte() };
            a.Push = (r.Byte(200) - 100) / 100f; a.Turn = (r.Byte(200) - 100) / 100f;
            return a;
        }

        public static void Write(Writer w, in LegState s)
        {
            w.UInt(s.Seed); w.Real(s.Time); w.Real(s.At.x); w.Real(s.At.y); w.Real(s.Velocity.x); w.Real(s.Velocity.y); w.Real(s.Heading); w.Real(s.Turning); w.Real(s.Drift.x); w.Real(s.Drift.y);
            w.Byte((byte)((s.Aground ? 1 : 0) | (s.Oar ? 2 : 0) | (s.FireLit ? 4 : 0))); w.Real(s.Ride);
            w.Fine(s.Stroke0); w.Fine(s.Stroke1); w.Fine(s.Effort0); w.Fine(s.Effort1); w.Fine(s.Food); w.Fine(s.Water);
            w.Byte(s.Drinks); w.Byte(s.Meals); w.Byte(s.Planks); w.Byte(s.Wood); w.Byte((byte)(s.Cask | s.Tin << 4)); w.Byte((byte)(s.Net | s.Jug << 4)); w.UInt(s.Catch); w.Byte(s.PieceCount); w.Byte(s.SpotCount);
            for (int i = 0; i < s.PieceCount; i++) { var p = s.Pieces[i]; w.Byte(p.Kind); w.Byte((byte)((int)p.Bit | p.By << 4)); }
            for (int i = 0; i < s.SpotCount; i++) w.Byte(s.Spots[i]);
            w.UShort((ushort)s.More); w.Byte(s.RopeBy); w.Byte(s.RopeThing); w.Fine(s.Hatch); w.Byte(s.FireWood);
            for (int i = 0; i < LegState.CairnCount; i++) w.Byte(s.Cairns[i]);
            for (int i = 0; i < LegState.CrabCount; i++) { var c = s.Crabs[i]; w.Byte((byte)c.Phase); w.Byte(c.Carries); w.Real(c.At.x); w.Real(c.At.y); w.Turn(c.Heading); }
            for (int i = 0; i < LegState.CrewCount; i++) { var c = s.Crew[i]; int arms = c.Phase == AshorePhase.Seated ? 0 : c.Arms; w.Byte((byte)((int)c.Phase | c.With << 4 | arms << 6)); if (c.Phase == AshorePhase.Seated) continue; w.Real(c.At.x); w.Real(c.At.y); w.Turn(c.Heading); w.Real(c.Speed); for (int k = 0; k < arms; k++) w.Byte((byte)(c.Arm(k) + 1)); }
            var h = s.Shark; w.Byte((byte)((int)h.Phase | h.Edge << 4 | h.Prey << 6)); w.Byte((byte)(h.Wounds | h.Along << 2 | (int)h.Did << 4 | (h.Low ? 128 : 0))); w.Byte(h.Whom); w.Byte(h.Scrapes); w.Byte(h.Fresh); w.Byte(h.Go);
            if (h.Phase != SharkPhase.None) { w.Real(h.At.x); w.Real(h.At.y); w.Turn(h.Heading); w.Real(h.BiteAt); w.Fine(h.Hauled); }
            w.UInt(s.Wear.Bits);
            if ((s.More & LegMore.Fire) != 0) FireWire.Write(w, s.Fire);
            if ((s.More & LegMore.Making) != 0) { w.UInt(s.Rigs.First); w.UInt(s.Rigs.Second); w.UInt(s.Made); w.Byte(s.Frame.Data); w.UShort(s.Frame.Tied); }
        }

        /// Into one made with New. Keep it only if the reader says all was well.
        public static void Read(Reader r, ref LegState s)
        {
            s.Seed = r.UInt(); s.Time = r.Real(1e7f); s.At.x = r.Real(FarOff); s.At.y = r.Real(FarOff); s.Velocity.x = r.Real(50f); s.Velocity.y = r.Real(50f); s.Heading = r.Real(1e6f); s.Turning = r.Real(1000f); s.Drift.x = r.Real(50f); s.Drift.y = r.Real(50f);
            int f = r.Byte(7); s.Aground = (f & 1) != 0; s.Oar = (f & 2) != 0; s.FireLit = (f & 4) != 0; s.Ride = r.Real(1000f);
            s.Stroke0 = r.Fine(); s.Stroke1 = r.Fine(); s.Effort0 = r.Fine(); s.Effort1 = r.Fine(); s.Food = r.Fine(); s.Water = r.Fine();
            s.Drinks = r.Byte(); s.Meals = r.Byte(); s.Planks = r.Byte(); s.Wood = r.Byte(); int l = r.Byte(); s.Cask = (byte)(l & 15); s.Tin = (byte)(l >> 4); l = r.Byte(); s.Net = (byte)(l & 15); s.Jug = (byte)(l >> 4); s.Catch = r.UInt(); s.PieceCount = r.Byte(LegState.MostPieces); s.SpotCount = r.Byte(LegState.MostSpots);
            for (int i = 0; i < LegState.MostPieces; i++)
            {
                if (i >= s.PieceCount) { s.Pieces[i] = default; continue; }
                byte kind = r.Byte(); int b = r.Byte(); if ((b & 15) > (int)LegBit.Gone || b >> 4 > 1) r.Fail();
                s.Pieces[i] = new LegPiece { Kind = kind, Bit = (LegBit)(b & 15), By = (byte)(b >> 4) };
            }
            for (int i = 0; i < LegState.MostSpots; i++) s.Spots[i] = i < s.SpotCount ? r.Byte() : (byte)0;
            int more = r.UShort(); if (more > AllMore) r.Fail(); s.More = (LegMore)(more & AllMore); s.RopeBy = r.Byte(3); s.RopeThing = r.Byte(World.MostThings); s.Hatch = r.Fine(); s.FireWood = r.Byte();
            for (int i = 0; i < LegState.CairnCount; i++) s.Cairns[i] = r.Byte(LegState.Dug);
            for (int i = 0; i < LegState.CrabCount; i++) s.Crabs[i] = new LegCrab { Phase = (LegCrabPhase)r.Byte(LastCrab), Carries = r.Byte(World.MostThings), At = new Vector2(r.Real(FarOff), r.Real(FarOff)), Heading = r.Turn() };
            for (int i = 0; i < LegState.CrewCount; i++)
            {
                int b = r.Byte(), what = b & 15, with = b >> 4 & 3, arms = b >> 6; if (what > LastAshore || what == 0 && arms > 0) { r.Fail(); s.Crew[i] = default; continue; }
                s.Crew[i] = what == 0 ? default : new LegMate { Phase = (AshorePhase)what, With = (byte)with, At = new Vector2(r.Real(FarOff), r.Real(FarOff)), Heading = r.Turn(), Speed = r.Real(50f) };
                for (int k = 0; k < arms; k++) { int n = r.Byte(World.MostThings); if (n == 0) r.Fail(); else s.Crew[i].Load(n - 1); }
            }
            int p1 = r.Byte(), p2 = r.Byte(); if ((p1 & 15) > LastShark || p1 >> 6 > 2 || (p2 >> 4 & 7) > LastDid || (p2 >> 2 & 3) >= RaftWear.Along) r.Fail();
            s.Shark = new SharkState { Phase = (SharkPhase)(p1 & 15), Edge = (byte)(p1 >> 4 & 3), Prey = (byte)(p1 >> 6), Wounds = (byte)(p2 & 3), Along = (byte)(p2 >> 2 & 3), Did = (SharkDid)(p2 >> 4 & 7), Low = p2 > 127, Whom = r.Byte(), Scrapes = r.Byte((1 << SharkRules.MostScrapes) - 1), Fresh = r.Byte(), Go = r.Byte() };
            if (s.Shark.Phase != SharkPhase.None) { s.Shark.At = new Vector2(r.Real(FarOff), r.Real(FarOff)); s.Shark.Heading = r.Turn(); s.Shark.BiteAt = r.Real(1e7f); s.Shark.Hauled = r.Fine(); }
            uint worn = r.UInt(); if (!RaftWear.Sound(worn)) r.Fail(); s.Wear = RaftWear.From(worn);
            s.Fire = (s.More & LegMore.Fire) != 0 ? FireWire.Read(r) : default;
            s.Rigs = default; s.Made = 0u; s.Frame = default; if ((s.More & LegMore.Making) == 0) return; s.Rigs.First = r.UInt(); s.Rigs.Second = r.UInt(); s.Made = r.UInt(); s.Frame = new Ahoy.AtSea.RaftFrame { Data = r.Byte(), Tied = r.UShort() }; if (!s.Frame.Sound) r.Fail();
            for (int i = 0; i < RaftRigs.Kinds; i++) if (s.Rigs.Part((RigKind)i, 0) >= World.MostThings || s.Rigs.Part((RigKind)i, 1) >= World.MostThings) r.Fail();
        }
    }
}
