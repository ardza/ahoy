using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ahoy
{
    /// <summary>How the run went, for the haul screen. Complete by the time Run.State becomes Haul.</summary>
    public static class HaulResult
    {
        const string BestKey = "ahoy.best";

        static readonly List<ItemDef> _items = new List<ItemDef>(), _lost = new List<ItemDef>();
        static readonly List<string> _crew = new List<string>();

        public static Ending Ending { get; private set; }
        /// Not on the ship: out at sea, or ashore.
        public static bool AtSea { get; private set; }
        public static bool Survived => Ending == Ending.Aboard || Ending == Ending.Swam;
        /// Playing together: the friend got away with all this, and this captain didn't.
        public static bool LeftBehind { get; private set; }
        /// Saved on the raft.
        public static IReadOnlyList<ItemDef> Items => _items;
        /// Who is on the raft: "wren", and up to two of "pip", "oda" and "doc".
        public static IReadOnlyList<string> Crew => _crew;
        /// Went into the sea and stayed there.
        public static IReadOnlyList<ItemDef> Lost => _lost;
        /// Everything saved, added up in the units of ItemDef.Load. 35 is the whole ship's worth.
        public static int Weight { get; private set; }
        public static int Attempt { get; private set; }
        /// One for each thing and each person saved. Nothing if the captain didn't make it.
        public static int Score { get; private set; }
        /// The best score on this machine, this run included.
        public static int Best { get; private set; }
        public static bool NewBest { get; private set; }
        /// Seconds left on the clock on stepping aboard, or 0.
        public static float TimeLeft { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Clear(); Attempt = 0; Best = PlayerPrefs.GetInt(BestKey, 0); }

        internal static void Clear()
        {
            _items.Clear(); _lost.Clear(); _crew.Clear();
            Ending = Ending.None; Score = Weight = 0; NewBest = LeftBehind = AtSea = false; TimeLeft = 0f;
        }

        internal static void Settle(Ending ending, float timeLeft, IRaft raft, IEnumerable<ItemDef> sunk, bool leftBehind = false, bool atSea = false)
        {
            Clear();
            Ending = ending; LeftBehind = leftBehind; AtSea = atSea;
            Attempt = Run.Attempt;
            TimeLeft = timeLeft;
            if (raft != null) { _items.AddRange(raft.Cargo); _crew.AddRange(raft.Crew); }
            foreach (var d in sunk) if (!_items.Contains(d) && !_lost.Contains(d)) _lost.Add(d);
            Weight = RaftRules.LoadOf(_items);
            int rescued = 0;
            foreach (var c in _crew) if (c != "wren") rescued++;
            Score = RunRules.Score(_items.Count, rescued, Survived);
            NewBest = Score > Best;
            if (!NewBest) return;
            Best = Score;
            PlayerPrefs.SetInt(BestKey, Best);
            PlayerPrefs.Save();
        }
    }
}
