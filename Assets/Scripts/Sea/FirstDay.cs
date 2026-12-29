using System;

namespace Ahoy.AtSea
{
    /// <summary>
    /// Teaches the raft one job at a time, by the job being there to do. Each lesson is only a control, never advice: UI turns the id into a
    /// button and two or three words. It shows when it first matters, goes when it has been done, and waits for a quiet moment before the next.
    /// The world keeps to the same order: something to grab, then somewhere to steer, a dive, a beach, a squall, and only then a shark.
    /// </summary>
    public sealed class FirstDay
    {
        public static readonly string[] Lessons = { "reach", "paddle", "drink", "steer", "dive", "land", "eat", "mend", "fend", "sail", "lash" };
        public int Done { get; private set; }               // a bit for each, kept with the player's settings, not the voyage
        /// The lesson to show now, or null.
        public string Showing { get; private set; }
        public event Action<string> Changed;
        float rest;
        public const float Between = 12f;

        public FirstDay(int done = 0) { Done = done; }
        public void Reset() { Done = 0; Show(null); }

        /// The player did it, taught or not.
        public void Did(string id)
        {
            int i = Array.IndexOf(Lessons, id); if (i < 0) return;
            Done |= 1 << i; if (Showing == id) { rest = Between; Show(null); }
        }

        public void Step(float dt, Voyage v)
        {
            rest -= dt; bool danger = v.Shark.Mood >= SharkMood.Circling && v.Shark.Mood < SharkMood.Leaving || v.Now.StormTime >= 0f;
            if (Showing != null) { if (!Matters(Showing, v) || danger && Showing != "fend") Show(null); return; }
            for (int i = 0; i < Lessons.Length; i++)
            {
                string id = Lessons[i];
                if ((Done >> i & 1) != 0 || !Matters(id, v)) continue;
                if (id != "fend" && (rest > 0f || danger)) continue;     // a real threat never waits for a lesson, and no lesson talks over one
                Show(id); return;
            }
        }

        static bool Matters(string id, Voyage v)
        {
            switch (id)
            {
                case "reach": return v.Site is DriftSite d && d.Nearest(v.RaftAt) >= 0 && d.Distance(d.Nearest(v.RaftAt), v.RaftAt) < 5f;
                case "paddle": return v.Time > 4f && !v.Ashore && !v.Nav.Aground;
                case "drink": return v.Stores.Drinks >= 1f && v.Body.Water < 0.7f;
                case "steer": return v.Time > 60f && !v.Ashore && v.Nav.SpeedThroughWater > 0.4f;
                case "dive": return v.Site is WreckSite w && w.State == DiveState.Surface && Chart2.Dist(v.RaftAt, w.Find.At) < 16f;
                case "land": return v.Nav.Aground && !v.Ashore;
                case "eat": return v.Stores.Meals > 0 && v.Body.Food < 0.6f;
                case "mend": return v.Hull.NeedsMending(v.Stores.Boards) >= 0 && !v.Ashore;
                case "fend": return v.Shark.Mood == SharkMood.Warning || v.Shark.Mood == SharkMood.Lunge;
                case "sail": return v.HasSail && v.Time > 90f && !v.Ashore;
                default: return v.Has("rope") && !v.Lashed && v.Now.Sky == Sky.StormComing;
            }
        }

        void Show(string id) { if (Showing == id) return; Showing = id; Changed?.Invoke(id); }
    }
}
