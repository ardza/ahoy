using UnityEngine;

namespace Ahoy.AtSea
{
    public enum BoardState : byte { Gone, Cracked, Lashed, Sound }

    /// <summary>The raft as twelve boards (4 x 3) that crack, then float away. Extra boards from finds make it bigger.</summary>
    public sealed class RaftHull
    {
        public readonly BoardState[] Boards = new BoardState[SeaTuning.MaxBoards];
        public RaftHull() { for (int i = 0; i < SeaTuning.FullBoards; i++) Boards[i] = BoardState.Sound; }
        public int Count { get { int n = 0; foreach (var b in Boards) if (b != BoardState.Gone) n++; return n; } }
        public int CrackedCount { get { int n = 0; foreach (var b in Boards) if (b == BoardState.Cracked) n++; return n; } }
        public bool Foundered => Count < SeaTuning.FounderBelow;

        /// A blow on one board. A sound one cracks, a cracked or roughly tied one goes. Returns its index, or -1.
        public int Strike(ref Rng r, bool outright = false)
        {
            int n = Count; if (n == 0) return -1;
            int k = r.Range(0, n);
            for (int i = 0; i < Boards.Length; i++)
            {
                if (Boards[i] == BoardState.Gone || k-- > 0) continue;
                Boards[i] = Boards[i] == BoardState.Sound && !outright ? BoardState.Cracked : BoardState.Gone;
                return i;
            }
            return -1;
        }

        /// The next board worth mending: cracked first, then a gap if there is a spare. -1 if none.
        public int NeedsMending(int spares)
        {
            for (int i = 0; i < Boards.Length; i++) if (Boards[i] == BoardState.Cracked) return i;
            if (spares > 0) for (int i = 0; i < Boards.Length; i++) if (Boards[i] == BoardState.Gone) return i;
            return -1;
        }

        /// A hammer and nails mends for good. Rope and rags hold until the next bad knock.
        public void Mend(int i, bool forGood) => Boards[i] = forGood ? BoardState.Sound : BoardState.Lashed;

        /// <summary>A storm wave. Meet it bow-on and it passes under; take it on the side and it breaks things.
        /// side is 0 bow-on .. 1 broadside. Returns boards hit.</summary>
        public int Wave(float size, float side, float light, float heavy, bool seaAnchor, ref Rng r)
        {
            float force = size * (0.22f + 0.95f * side * side) * (seaAnchor ? 0.7f : 1f) * (1f + 0.35f * light - 0.4f * heavy);
            int hits = 0; for (float f = force; f > 0f; f -= 0.5f) if (r.Chance(Mathf.Clamp01(f / 0.5f) * SeaTuning.WaveBreaks)) { Strike(ref r); hits++; }
            return hits;
        }
    }

    public enum SharkMood { Away, Circling, Warning, Lunge, Leaving }

    /// <summary>
    /// One shark at the raft. The fin circles, a board bumps 1.5 s before it comes, then a 0.8 s tell. Strike the edge it is coming at
    /// inside the tell and it is thrown off. A longer reach gives a longer moment to do it.
    /// </summary>
    public sealed class SharkWatch
    {
        public SharkMood Mood; public float Timer = SeaTuning.SharkFirst; public float From; public int Lunges;
        float stir;
        public float Stirred { get => stir; set => stir = value; }
        public bool Fended { get; private set; }
        public bool Bit { get; private set; }

        /// Splashing, blood and fish bring the next one sooner.
        public void Stir(float amount) => stir = Mathf.Min(2f, stir + amount);

        public void Step(float dt, float threat, float reach, bool strike, float strikeAt, bool still, ref Rng r)
        {
            Fended = Bit = false;
            Timer -= dt * (Mood == SharkMood.Away ? (0.8f + 0.2f * threat + 2.5f * stir) * (still ? 0.6f : 1f) : 1f);
            stir = Mathf.Max(0f, stir - dt * 0.03f); held = Mathf.Max(0f, held - dt);
            if (Mood == SharkMood.Away && held > 0f) Timer = Mathf.Max(Timer, 20f);
            if (Mood == SharkMood.Lunge && strike && Timer <= SeaTuning.LungeTell * reach && Mathf.Abs(Chart2.Turn(strikeAt, From)) < 60f) { Fended = true; Next(ref r, true); return; }
            if (Timer > 0f) return;
            switch (Mood)
            {
                case SharkMood.Away: Mood = SharkMood.Circling; Timer = r.Range(9f, 16f); Lunges = 1 + (r.Chance(0.15f + 0.2f * threat) ? 1 : 0) + (r.Chance(0.16f * threat - 0.1f) ? 1 : 0); break;
                case SharkMood.Circling: Mood = SharkMood.Warning; Timer = SeaTuning.LungeWarning; From = r.Range(0f, 360f); break;
                case SharkMood.Warning: Mood = SharkMood.Lunge; Timer = SeaTuning.LungeTell; break;
                case SharkMood.Lunge: Bit = true; Next(ref r, false); break;
                default: Mood = SharkMood.Away; Timer = SeaTuning.SharkGap * r.Range(0.75f, 1.3f) / (1f + 0.12f * threat); break;
            }
        }
        /// Bait in the water, a pistol burst or the edge of an island: it goes.
        public void SendOff() { if (Mood != SharkMood.Away) { Mood = SharkMood.Leaving; Timer = 2f; } }

        /// Nothing comes near for a while. Survives the shark that is leaving now.
        public void Hold(float seconds) => held = Mathf.Max(held, seconds);
        public float Held { get => held; set => held = value; }
        float held;

        void Next(ref Rng r, bool thrown)
        {
            Lunges--;
            if (Lunges > 0 && !(thrown && r.Chance(0.4f))) { Mood = SharkMood.Circling; Timer = r.Range(5f, 9f); } else { Mood = SharkMood.Leaving; Timer = 3f; }
        }
    }
}
