using System.Collections.Generic;
using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// On the page after getting away, the crew who were saved each do one of the two dances on the raft. Every PC works this out for
    /// itself from the run's numbers and the clock they share; nothing is sent. Whoever has no room, or no clip, cheers as before.
    /// </summary>
    public sealed class CrewDance
    {
        /// Set to false to have them cheer on the raft instead.
        const bool AtStart = true;
        public static bool Enabled = AtStart;
        /// On the page after a captain has gone down with the ship: nobody dances or cheers, they sit.
        public static bool Quiet
        {
            get
            {
                if (Run.State != RunState.Haul) return false;
                if (!HaulResult.Survived || HaulResult.LeftBehind) return true;
                if (!Net.Duo.On) return false;
                var f = Net.Duo.World.Fates; return f[0] == Net.Fate.Lost || f[1] == Net.Fate.Lost;
            }
        }
        /// Somebody is dancing, or just about to.
        public static bool On { get; private set; }
        /// Beats a minute, 0 while nobody dances, and the moment of the beat the first of them begins on, by Net.Duo.SharedTime.
        public static float Pace { get; private set; }
        public static double Began { get; private set; }
        /// Alone there is no shared number to pick by, so each time the game is opened it goes differently.
        static int _salt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Enabled = AtStart; On = false; Pace = 0f; Began = 0d; _salt = System.Environment.TickCount; }

        readonly CrewFigure[] _all;
        readonly List<int> _who = new List<int>();
        readonly int[] _dance = new int[3];
        readonly Vector2[] _at = new Vector2[3];
        readonly bool[] _dances = new bool[3];
        readonly double[] _from = new double[3];
        float _time, _pace, _share = 1f; bool _on;

        internal CrewDance(CrewFigure[] all) { _all = all; }

        /// Back to sitting, at once: whatever comes next comes out of the dark.
        internal void Stop() { if (_time <= 0f) return; _time = 0f; _on = On = false; Pace = 0f; foreach (var f in _all) f.Dancing = default; }

        /// Each frame, before they are shown.
        internal void Tick(float dt)
        {
            if (!Enabled || Run.State != RunState.Haul || Quiet) { Stop(); return; }
            _time += dt;
            if (_time < DanceRules.First) return;
            if (!_on) Begin();
            double now = Net.Duo.SharedTime;
            for (int k = 0; k < _who.Count; k++)
            {
                if (!_dances[k] || now < _from[k]) continue;
                int d = _dance[k];
                _all[_who[k]].Dancing = new DanceStep { On = true, Act = d == 0 ? CrewAct.Jig : CrewAct.Smooth, At = _at[k], Since = (float)(now - _from[k]), Round = DanceRules.Round(d, now, _pace), Share = _share };
            }
        }

        void Begin()
        {
            _on = true; _who.Clear();
            int seed = Net.Duo.On ? Net.Duo.World.Seed : _salt, run = Net.Duo.Attempt;
            var seats = new List<Vector2>(3); bool jig = false, smooth = false;
            for (int i = 0; i < _all.Length; i++)
            {
                if (!_all[i].Mind.Aboard) continue;
                int d = DanceRules.Pick(seed, run, i); if (!_all[i].CanDance(d == 0 ? CrewAct.Jig : CrewAct.Smooth)) continue;
                _dance[_who.Count] = d; _who.Add(i); seats.Add(Flat(RaftRules.CrewSeat(_all[i].Mind.Now.Seat)));
            }
            var raft = Raft.Current; if (_who.Count == 0 || raft == null) { _who.Clear(); return; }
            // Captains, and those of the crew who stay as they are.
            var still = new List<Vector2>(4); for (int c = 0; c < (Net.Duo.On ? 2 : 1); c++) still.Add(Flat(RaftRules.CaptainSeat(c)));
            for (int i = 0; i < _all.Length; i++) if (_all[i].Mind.Aboard && !_who.Contains(i)) still.Add(Flat(RaftRules.CrewSeat(_all[i].Mind.Now.Seat)));
            var cargo = new List<DanceRules.Thing>();
            raft.Standing(cargo);
            _share = DanceRules.Settle(seats, _dance, still, cargo, _at, _dances);
            double now = Net.Duo.SharedTime;
            for (int k = 0; k < _who.Count; k++) if (_dances[k]) { if (_dance[k] == 0) jig = true; else smooth = true; }
            _pace = DanceRules.Pace(jig, smooth); On = jig || smooth; Pace = On ? _pace : 0f;
            // One after another, each on a beat.
            double beat = 60d / _pace; Began = System.Math.Ceiling(now / beat) * beat; int turn = 0;
            for (int k = 0; k < _who.Count; k++) if (_dances[k]) _from[k] = System.Math.Ceiling((now + turn++ * DanceRules.Between) / beat) * beat;
        }

        static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);
    }

    /// <summary>One of the crew dancing, this frame. At is in raft space; Round is how far through the clip, Share how
    /// much of it they do, both 0..1.</summary>
    public struct DanceStep { public bool On; public CrewAct Act; public Vector2 At; public float Since, Round, Share; }
}
