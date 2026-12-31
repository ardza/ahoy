using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// The three crew together. Each frame it looks round once for all of them, lets each decide, then has each shown.
    /// Someone who only watches would skip the deciding and hand the figures states from elsewhere.
    /// </summary>
    [DefaultExecutionOrder(-700)]
    public sealed class CrewRig : MonoBehaviour
    {
        public static CrewRig Current { get; private set; }

        public readonly CrewWorld World = new CrewWorld();
        readonly CrewPlaces _places = new CrewPlaces();
        CrewFigure[] _all;
        CrewDance _dance;
        readonly bool[] _ashore = new bool[3];
        PipRescue _pip;
        SlidingCargo _cargo;
        DoorRig _door;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        internal static bool Playing => Run.State == RunState.Scramble || Run.State == RunState.Leap || Net.Duo.Playing;
        /// Pip is somewhere he can be fetched from.
        public bool PipWaiting => _pip.Mind.CanCome;
        public bool PipHere => !_pip.Mind.Away;
        /// Every place the crew can have on the raft is taken.
        public bool Full => _places.Full;
        /// Somebody is on the way to the raft and needs nothing more from a captain.
        public bool Coming { get { foreach (var f in _all) if (f.Mind.Coming) return true; return false; } }

        public void Build(Transform home, SlidingCargo cargo, DoorRig door)
        {
            Current = this;
            _cargo = cargo; _door = door;
            _cargo.Crew = _door.Crew = this;
            _pip = Make<PipRescue>("Pip");
            _pip.Build(this, home, _places);
            var oda = Make<CrewPost>("Oda");
            oda.Build(home, PostMind.Oda(_places), CrewLook.Oda, "Relieve Oda", 1.2f, 0.29f);
            var doc = Make<CrewPost>("Doc");
            doc.Build(home, PostMind.Doc(_places), CrewLook.Doc, "Fetch Doc", 0.9f, 0.3f);
            _all = new CrewFigure[] { _pip, oda, doc };
            _dance = new CrewDance(_all);
            PumpHandle.Build(home, oda);
        }

        T Make<T>(string name) where T : Component
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            return go.AddComponent<T>();
        }

        void OnDestroy() { if (Current == this) Current = null; }

        /// Everyone back where they were, and off the raft. Call before the raft is cleared.
        public void ResetCrew() => Muster(0, 1);

        /// Who is on the ship for the run about to begin. With one captain, all three. With two, only two, so that everyone they
        /// find can be saved and there are never more than four on the raft; the one who is away changes from run to run.
        public void Muster(int attempt, int captains)
        {
            _places.Clear(captains); _dance.Stop();
            for (int i = 0; i < _all.Length; i++) BackAboard(i);
            int away = captains > 1 && Trying.Afloat ? 0 : CrewPlaces.Away(attempt, captains); // trying things out, Oda is always there
            for (int i = 0; i < _all.Length; i++) { _all[i].Mind.Away = i == away; _all[i].Restart(); }
        }

        /// The run is over and nobody is watching the ship. Whoever isn't on the raft by now has either just about made it or been left.
        public void Finish(bool madeIt)
        {
            Look();
            if (Net.Duo.Guest) { Counted(); return; }
            foreach (var f in _all)
            {
                if (!f.Mind.Coming) continue;
                if (madeIt && f.Mind.Now.Phase != CrewPhase.Waiting) f.Mind.Arrive(World); else f.Mind.Lose();
                Settle(f, 0f, true);
            }
            Tell();
        }

        /// Alone or host: Oda and one more on the raft at once, for a run that begins out at sea.
        internal void Muster()
        {
            Look(); int aboard = 0;
            for (int k = 1; k <= _all.Length && aboard < 2; k++) { var f = _all[k % _all.Length]; if (!f.Mind.PutAboard(World)) continue; aboard++; Settle(f, 0f, true); }
            Tell();
        }

        /// Out at sea: whoever isn't on the raft is out of sight until everyone is put back.
        internal void PutAway() { foreach (var f in _all) if (!f.Mind.Aboard) f.transform.localScale = Vector3.zero; }

        // ------------------------------------------------------------------ ashore. Their seats stay theirs meanwhile.

        /// Somebody who came along on the raft, and where they sit on her.
        internal bool Seat(int i, out Vector3 at) { var m = _all[i].Mind; at = m.Aboard ? RaftRules.CrewSeat(m.Now.Seat) : default; return m.Aboard; }
        internal string Id(int i) => _all[i].Mind.Id;
        /// Something that happened by them: up from their seat, and this, once.
        internal void Feels(string id, CrewAct act, float seconds) { for (int i = 0; i < _all.Length; i++) if (_all[i].Mind.Id == id && _all[i].Mind.Aboard && !_ashore[i]) _all[i].Feels(act, seconds); }
        /// Something of theirs is there on the raft, and they look round at it for as long as it is.
        internal void Miss(string id, Vector2? at) { for (int i = 0; i < _all.Length; i++) if (_all[i].Mind.Id == id) _all[i].Misses = at; }
        internal void ShowAshore(int i, in CrewAshore s, float dt) { _ashore[i] = true; _all[i].ShowAshore(s, dt); }
        internal void BackAboard(int i) { if (_ashore[i]) { _ashore[i] = false; _all[i].LeaveShore(); } }

        /// Guest: whoever the host counted aboard is aboard, and whoever was on the way and isn't counted didn't make it.
        void Counted()
        {
            for (int i = 0; i < _all.Length; i++)
            {
                var f = _all[i]; var now = f.Mind.Now;
                bool saved = Net.Duo.World.Mates[i].Phase == Net.MatePhase.Aboard;
                if (saved && !f.Mind.Aboard) { now.Phase = CrewPhase.Seated; if (now.Seat < 0) now.Seat = (sbyte)(_places.PlaceOf(_all[(i + 1) % 3].Mind.Id) == 0 || _places.PlaceOf(_all[(i + 2) % 3].Mind.Id) == 0 ? 1 : 0); }
                else if (!saved && f.Mind.Coming) { now.Phase = CrewPhase.Gone; now.Seat = -1; }
                else continue;
                f.Mind.Follow(now, 0f);
                Settle(f, 0f, true);
            }
        }

        /// A captain on this PC wants this one to come. The host's PC sees to it.
        internal void Want(CrewFigure f, Vector3 captain)
        {
            if (Net.Duo.Guest) Net.Duo.Ask(System.Array.IndexOf(_all, f)); else f.Asked(captain);
        }

        /// The guest's captain wants this one to come, from where they stand.
        internal void Ask(int i, Vector3 captain) { if (Playing && i >= 0 && i < _all.Length) _all[i].Asked(captain); }

        /// Host: how they all are, for the guest's PC.
        void Tell() { for (int i = 0; i < _all.Length; i++) { var m = _all[i].Mind; Net.Duo.ShowMate(i, m.Now, m.Aboard, m.Coming); } }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f || _all == null) return;
            _dance.Tick(dt);
            if (ShipMotion.AtSea) { for (int i = 0; i < _all.Length; i++) if (_all[i].Mind.Aboard && !_ashore[i]) _all[i].Show(_all[i].Mind.Now, dt); return; } // sitting where they sat
            Look();
            if (Net.Duo.Guest)
            {
                for (int i = 0; i < _all.Length; i++) if (Net.Duo.Mate(i, out var s)) { _all[i].Mind.Follow(s, dt); Settle(_all[i], dt); }
                return;
            }
            if (Playing)
                for (int i = 0; i < Captains.Count; i++)
                    if (Captains.Whistled(i)) _pip.Whistled(Captains.At(i));
            foreach (var f in _all)
            {
                f.Mind.Tick(World, dt);
                if (f.Mind.Struck >= 0) _cargo.Bounce(f.Mind.Struck);
                if (f.Mind.ForcesDoor) _door.Burst();
                Settle(f, dt);
            }
            Tell();
        }

        static void Settle(CrewFigure f, float dt, bool quiet = false)
        {
            if (f.Mind.Aboard) Links.Raft?.Board(f.Mind.Id, f.transform); // only counts once
            f.Show(f.Mind.Now, dt, quiet);
        }

        /// Everything they might need to know this frame.
        void Look()
        {
            var w = World;
            w.Playing = Playing;
            w.Over = Run.State == RunState.Haul;
            w.CaptainCount = Mathf.Min(CrewWorld.MostCaptains, Captains.Count);
            for (int i = 0; i < w.CaptainCount; i++) w.Captains[i] = Captains.View(Captains.At(i));
            var mast = MastRig.Current;
            w.MastGroans = mast != null && mast.State == MastRig.Phase.Warning;
            w.MastFalling = mast != null && mast.State == MastRig.Phase.Falling;
            w.MastDown = mast != null && mast.State == MastRig.Phase.Down;
            w.Lift = w.MastDown ? mast.Lift : 0f;
            w.Perch = mast != null && mast.State != MastRig.Phase.Standing ? mast.Carried(ShipLayout.PipPerch) : ShipLayout.PipPerch;
            w.DoorShut = _door.Jammed;
            w.RollerCount = _cargo.Look(w.Rollers);
            var raft = Links.Raft?.Transform;
            if (raft == null) return;
            w.Raft = raft.position;
            for (int i = 0; i < CrewPlaces.Most; i++) w.Seats[i] = raft.TransformPoint(RaftRules.CrewSeat(i));
        }

        // ------------------------------------------------------------------ for the things that might run into them

        /// Keeps a captain on the raft from standing in the laps of the crew. Raft space.
        public Vector3 BesideCrew(Vector3 local)
        {
            foreach (var f in _all)
            {
                if (!f.Mind.Aboard) continue;
                var s = RaftRules.CrewSeat(f.Mind.Now.Seat);
                float dx = local.x - s.x, dz = local.z - s.z, d = Mathf.Sqrt(dx * dx + dz * dz), need = RaftRules.SeatHalf * 2f;
                if (d >= need) continue;
                if (d < 1e-3f) { dx = 0f; dz = -s.z; d = Mathf.Abs(s.z); } // dead centre: towards the middle of the raft
                local.x = s.x + dx / d * need; local.z = s.z + dz / d * need;
            }
            return local;
        }

        /// The place nearest to this one along an edge of the raft with none of them sitting in it. along: which way the edge runs, raft space.
        public Vector3 ClearAlong(Vector3 local, Vector3 along, float half)
        {
            float from = Vector3.Dot(local, along); var line = local - along * from;
            for (float off = 0f; off <= half * 2f; off += 0.04f)
                for (int s = -1; s <= 1; s += 2)
                {
                    float to = from + off * s; if (Mathf.Abs(to) > half) continue;
                    var at = line + along * to; if ((BesideCrew(at) - at).sqrMagnitude < 1e-6f) return at;
                }
            return local;
        }

        /// One of them is in the water here.
        public bool Swimmer(Vector3 at)
        {
            foreach (var f in _all) if (f.Mind.Now.Phase == CrewPhase.Swimming && (f.Mind.Now.At - at).sqrMagnitude < 4f) return true;
            return false;
        }

        public int Count => _all != null ? _all.Length : 0;
        /// True, and where, if this one is on their feet.
        public bool Afoot(int i, out Vector3 at) { var m = _all[i].Mind; at = m.Now.At; return m.Afoot; }
    }
}
