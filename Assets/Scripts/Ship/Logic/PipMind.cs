using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// Pip, up the mast. Asked from below, he jumps. Caught, he's off to the raft at once; missed, he lands in a heap first.
    /// If the mast comes down with him on it he's thrown on the deck, winded, and needs picking up. With both places on the
    /// raft taken he stays where he is.
    /// </summary>
    public sealed class PipMind : CrewMind
    {
        const float LeapSeconds = 0.8f, CallRange = 2.6f, CatchRange = 1.25f, RefuseRange = 3.5f, RefuseSeconds = 1.5f;
        /// Clear of the hatch, the fallen mast, the cannon and the gangway.
        static readonly Vector3 HeapSpot = new Vector3(-2.35f, 0f, 2.3f);

        float _cling;
        int _catcher;
        bool _refused, _onDeck;

        public PipMind(CrewPlaces places) : base("pip", places) => Reset();

        protected override float RunSpeed => 5.4f;
        public bool UpMast => Now.Phase == CrewPhase.Clinging || Now.Phase == CrewPhase.Waving || Now.Phase == CrewPhase.Refusing && !_onDeck;
        public bool OnDeck => Now.Phase == CrewPhase.Winded || Now.Phase == CrewPhase.Refusing && _onDeck;
        public override bool Coming => base.Coming || Now.Phase == CrewPhase.Dropping || Now.Phase == CrewPhase.Caught || Now.Phase == CrewPhase.Heap;
        public override bool CanCome => (UpMast || OnDeck) && Places.Open(Id);
        static float MastYaw => YawOf(ShipLayout.MastBase - ShipLayout.PipPerch);

        public override void Reset() { Begin(CrewPhase.Clinging, ShipLayout.PipPerch, MastYaw); _cling = 0f; _catcher = -1; _refused = _onDeck = false; }

        protected override void Told() { if (Now.Phase == CrewPhase.Flung || Now.Phase == CrewPhase.Winded) _onDeck = true; }

        /// Is a captain standing here near enough underneath him?
        public static bool Under(Vector3 captain)
        {
            var d = captain - ShipLayout.PipCatchSpot;
            return d.y > -0.6f && d.y < 1.6f && d.x * d.x + d.z * d.z < CallRange * CallRange;
        }

        public bool Hears(Vector3 captain) => CanCome && (OnDeck || Under(captain));

        /// A captain calls him down, or helps him up. False if there is no place left.
        public bool Ask(CrewWorld w, Vector3 captain)
        {
            if (!Hears(captain) || !TakePlace()) return false;
            if (OnDeck) { SetOff(w); return true; }
            // He jumps for wherever the captain is standing, within reason.
            To = ShipLayout.PipCatchSpot + Within(Flat(captain - ShipLayout.PipCatchSpot), 1.7f);
            From = Now.At;
            Go(CrewPhase.Dropping);
            return true;
        }

        protected override void Think(CrewWorld w, float dt)
        {
            if (Travel(w, dt)) return;
            // Left aboard. The camera looks away before the end.
            if (w.Over && !Coming && ShipSolids.SeaHeight(Now.At.x, Now.At.z) > 1.2f) { Go(CrewPhase.Gone); return; }
            if (UpMast) { Cling(w, dt); return; }
            switch (Now.Phase)
            {
                case CrewPhase.Dropping: Drop(w, dt); break;
                case CrewPhase.Caught: Held(w, dt); break;
                case CrewPhase.Heap: Settle(w, dt); if (Now.Time > 1.15f) SetOff(w); break;
                case CrewPhase.Flung: Thrown(dt); break;
                default:
                    Settle(w, dt);
                    int who = w.Nearest(Now.At);
                    if (who >= 0) Face(w.Captains[who].At - Now.At, 6f, dt);
                    if (Now.Phase == CrewPhase.Refusing) { if (Now.Time > RefuseSeconds) Go(CrewPhase.Winded); }
                    else Refuse(w, Now.At);
                    break;
            }
        }

        /// Says once that there's no room, if a captain is near this spot.
        bool Refuse(CrewWorld w, Vector3 near)
        {
            if (_refused || !w.Playing || Places.Open(Id) || w.Near(near, RefuseRange) < 0) return false;
            _refused = true;
            Go(CrewPhase.Refusing);
            return true;
        }

        void Cling(CrewWorld w, float dt)
        {
            _cling += dt;
            Now.At = w.Perch;
            if (w.MastFalling || w.MastDown)
            {
                // Lets go halfway down and lands on the deck side.
                if (w.MastDown || Vector3.Angle(Vector3.up, Now.At - ShipLayout.MastBase) > 38f)
                {
                    From = Now.At; To = HeapSpot;
                    Go(CrewPhase.Flung);
                }
                return;
            }
            int who = w.Playing ? w.Nearest(Now.At) : -1;
            var at = who >= 0 ? w.Captains[who].At : Vector3.zero;
            bool near = who >= 0 && at.x * at.x + at.z * at.z < 49f && at.y > -0.5f;
            if (Now.Phase == CrewPhase.Refusing) { if (Now.Time > RefuseSeconds) Go(CrewPhase.Clinging); }
            else if (!Refuse(w, ShipLayout.PipCatchSpot))
            {
                // Hugs the mast; leans out to wave when help is in sight.
                bool wave = near && !w.MastGroans && Places.Open(Id) && _cling % 4.2f < 2.4f;
                if (wave != (Now.Phase == CrewPhase.Waving)) Go(wave ? CrewPhase.Waving : CrewPhase.Clinging);
            }
            var look = Flat(at - Now.At);
            bool out_ = near && Now.Phase != CrewPhase.Clinging && look.sqrMagnitude > 0.1f;
            Face(out_ ? look : ShipLayout.MastBase - ShipLayout.PipPerch, 7f, dt);
        }

        void Drop(CrewWorld w, float dt)
        {
            float k = Mathf.Clamp01(Now.Time / LeapSeconds);
            int who = w.Nearest(To);
            // Bends towards the captain a little, so shuffling into place feels rewarded.
            if (who >= 0 && k < 0.75f)
                To = Toward(To, ShipLayout.PipCatchSpot + Within(Flat(w.Captains[who].At - ShipLayout.PipCatchSpot), 1.9f), 1.6f * dt);
            var land = To + Vector3.up * 0.75f;
            var p = Vector3.Lerp(From, land, k);
            p.y = Mathf.Lerp(From.y, land.y, k * k) + 0.55f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, k * 1.6f)) * (1f - k);
            Now.At = p;
            Face(To - From, 12f, dt);
            if (k < 1f) return;

            _catcher = -1;
            float best = CatchRange;
            for (int i = 0; i < w.CaptainCount; i++)
            {
                var c = w.Captains[i];
                float d = Flat(c.At - To).magnitude;
                if (c.InWater || !c.FreeArms || d >= best) continue;
                best = d; _catcher = i;
            }
            if (_catcher >= 0) { Go(CrewPhase.Caught); return; }
            Now.At = Feet(w, To, dt);
            Go(CrewPhase.Heap);
        }

        /// Whose arms he is in, or -1.
        public int Catcher => Now.Phase == CrewPhase.Caught ? _catcher : -1;

        void Held(CrewWorld w, float dt)
        {
            if (_catcher >= 0 && _catcher < w.CaptainCount)
            {
                var c = w.Captains[_catcher];
                Now.At = Vector3.Lerp(Now.At, c.At + c.Forward * 0.42f + Vector3.up * 0.55f, 1f - Mathf.Exp(-20f * dt));
                Face(-c.Forward, 14f, dt);
            }
            if (Now.Time < 0.4f) return;
            Now.At = DeckPlan.Nudge(Feet(w, Now.At, dt), 0.34f);
            SetOff(w);
        }

        void Thrown(float dt)
        {
            float k = Mathf.Clamp01(Now.Time / 0.75f);
            var p = Vector3.Lerp(From, To, k);
            p.y = Mathf.Lerp(From.y, 0f, k * k) + 0.8f * Mathf.Sin(Mathf.PI * k);
            Now.At = p;
            Now.Yaw += 420f * dt;
            if (k < 1f) return;
            _onDeck = true;
            Go(CrewPhase.Winded);
        }

        void Settle(CrewWorld w, float dt) => Now.At = Vector3.Lerp(Now.At, Feet(w, Now.At, dt), 1f - Mathf.Exp(-10f * dt));

        static Vector3 Within(Vector3 v, float most) { float m = v.magnitude; return m > most ? v * (most / m) : v; }
    }
}
