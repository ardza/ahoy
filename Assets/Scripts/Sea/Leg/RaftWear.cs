namespace Ahoy.AtSea
{
    /// How bad one place is. Scratches are from bites that were beaten off.
    public enum WearStage : byte { None, Scratched, Cracked, Missing }

    /// <summary>
    /// What the shark has left on the raft. Three places along each of the four edges, two bits for each, so it can never grow. It stays with the raft
    /// from one leg to the next, and goes over the line whole. Only to look at for now; Worn and Mend are what sinking and mending can be built on.
    /// </summary>
    public struct RaftWear
    {
        public const int Edges = 4, Along = 3, Places = Edges * Along;
        /// Metres between two places on the same edge. The middle one is in the middle.
        public const float Apart = 0.75f;
        const uint All = (1u << Places * 2) - 1;

        public uint Bits;
        /// Anything a line or an old save says is taken, without the bits that mean nothing.
        public static RaftWear From(uint bits) => new RaftWear { Bits = bits & All };
        public static bool Sound(uint bits) => (bits & ~All) == 0;

        /// edge as in SharkState.Edge; along 0, 1, 2 is to the left, the middle and the right of whoever stands there and looks out.
        public static int Place(int edge, int along) => (edge & 3) * Along + (along < 0 ? 0 : along >= Along ? Along - 1 : along);
        public static float Offset(int along) => (along - 1) * Apart;

        public WearStage this[int place]
        {
            get => (WearStage)(Bits >> place * 2 & 3);
            set => Bits = Bits & ~(3u << place * 2) | (uint)value << place * 2;
        }

        /// A bite that held: sound or scratched, it cracks; cracked, or bitten hard, a piece is gone.
        public WearStage Bite(int place, bool hard = false) => this[place] = this[place] < WearStage.Cracked && !hard ? WearStage.Cracked : WearStage.Missing;

        /// Beaten off with its teeth already in the log: scratches, and never worse than that.
        public WearStage Graze(int place) { if (this[place] == WearStage.None) this[place] = WearStage.Scratched; return this[place]; }

        /// One stage better. What it costs is for whoever asks. False: nothing to mend.
        public bool Mend(int place) { if (this[place] == WearStage.None) return false; this[place]--; return true; }

        /// The worst place, or -1 if she is sound. Where to mend first.
        public int Worst { get { int at = -1; var worst = WearStage.None; for (int i = 0; i < Places; i++) if (this[i] > worst) { worst = this[i]; at = i; } return at; } }
        /// 0 sound .. 1 bitten to pieces all round. Scratches count for nothing.
        public float Worn { get { int n = 0; for (int i = 0; i < Places; i++) n += this[i] > WearStage.Scratched ? (int)this[i] - 1 : 0; return n / (Places * 2f); } }
    }
}
