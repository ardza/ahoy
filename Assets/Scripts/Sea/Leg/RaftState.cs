using UnityEngine;

namespace Ahoy.AtSea
{
    /// What is wrong with a lashing. / How much comes up through a leak.
    public enum LashStage : byte { Sound, Frayed, Parted }
    public enum LeakStage : byte { Dry, Weeps, Runs }
    /// What something has been mended with, for how long it holds: as well as may be, or better, with a hammer, with tarred cloth or with Oda.
    public enum Patched : byte { No, Rough, Well }
    /// What is in a leak. The pillow holds for a while only.
    public enum Plug : byte { None, Pillow, Rough, Well }
    /// What it is mended with. Nails: a board and the hammer.
    public enum MendWith : byte { Rope, Wood, Nails, Tar, Cloth, TarredCloth, Pillow }
    public enum HurtKind : byte { None, Log, Lash, Leak }

    /// <summary>
    /// How the raft is, apart from what the shark and the rocks have left on her edge (RaftWear): her lashings, her leaks, what has been mended and with what, and
    /// how much water she has taken up. Told whole a few times a second (RaftWire), so whoever comes back knows all of it. How it comes about: RaftMind.
    /// </summary>
    public struct RaftState
    {
        public const int Lashes = 6, Leaks = 4;

        /// Two bits for each: the logs' twelve places as in RaftWear, then the lashings, what they were done again with, the leaks, and what is in those.
        public uint Boards; public ushort Lash, Knots; public byte Leak, Plugs;
        /// 0 dry .. 1 the boards are awash.
        public float Water;
        /// Goes up when the sea has broken her up (from 1: at 0 nobody has said yet how she is), and when she runs on a rock. / Where the rock was, a place as in RaftWear.
        public byte Wrecks, Knocks, KnockAt;
        /// Goes up with everything that is mended; and which that was, the kind in the upper four bits.
        public byte Mends, MendAt;

        public Patched Board(int place) => (Patched)(Boards >> place * 2 & 3); internal void SetBoard(int place, Patched p) => Boards = Boards & ~(3u << place * 2) | (uint)p << place * 2;
        public LashStage Lashing(int i) => (LashStage)(Lash >> i * 2 & 3); internal void SetLashing(int i, LashStage s) => Lash = (ushort)(Lash & ~(3 << i * 2) | (int)s << i * 2);
        public Patched Knot(int i) => (Patched)(Knots >> i * 2 & 3); internal void SetKnot(int i, Patched p) => Knots = (ushort)(Knots & ~(3 << i * 2) | (int)p << i * 2);
        public LeakStage Leaking(int i) => (LeakStage)(Leak >> i * 2 & 3); internal void SetLeak(int i, LeakStage s) => Leak = (byte)(Leak & ~(3 << i * 2) | (int)s << i * 2);
        public Plug In(int i) => (Plug)(Plugs >> i * 2 & 3); internal void SetIn(int i, Plug p) => Plugs = (byte)(Plugs & ~(3 << i * 2) | (int)p << i * 2);
        /// How much comes in there now.
        public LeakStage Open(int i) => In(i) == Plug.None ? Leaking(i) : LeakStage.Dry;
        /// A place on her edge as it holds now: what has a new board over it is as good as sound.
        public WearStage Weak(in RaftWear w, int place) => Board(place) == Patched.No ? w[place] : WearStage.None;
        /// The pillow is in one of them, or -1.
        public int Pillow { get { for (int i = 0; i < Leaks; i++) if (In(i) == Plug.Pillow) return i; return -1; } }

        /// Nothing in it that can't be: for what comes over the line.
        public bool Sound
        {
            get
            {
                const uint Twos = 0xAAAAAAAAu; if (Boards >> 24 != 0 || (Boards & Twos & Boards << 1) != 0 || Lash >> 12 != 0 || Knots >> 12 != 0) return false;
                if ((Lash & Twos & (uint)Lash << 1) != 0 || (Knots & Twos & (uint)Knots << 1) != 0 || (Leak & Twos & (uint)Leak << 1) != 0) return false;
                int k = MendAt >> 4, i = MendAt & 15; return k == 0 ? i == 0 : k == (int)HurtKind.Log ? i < RaftWear.Places : k == (int)HurtKind.Lash ? i < Lashes : k == (int)HurtKind.Leak && i < Leaks;
            }
        }

        // ---- where things are, on the boards: x to starboard, y to the bow

        /// The lashings hold the logs to the two cross beams: three along the starboard one from the bow, then three along the other.
        public static Vector2 LashAt(int i) => new Vector2(i < 3 ? 1.36f : -1.36f, 1.05f * (1 - i % 3));
        /// Between two logs, a little way in from each corner, clear of the coil and of anyone sitting. 0 starboard bow, 1 starboard stern, 2 port stern, 3 port bow.
        public static Vector2 LeakAt(int i) => new Vector2(i == 0 ? 0.50f : i == 1 ? 0.78f : -0.95f, i == 0 || i == 3 ? 0.723f : -0.709f);
        public static Vector2 LogAt(int place) => SharkRules.Spot(place / RaftWear.Along, place % RaftWear.Along);
        public static Vector2 At(HurtKind k, int i) => k == HurtKind.Log ? LogAt(i) : k == HurtKind.Lash ? LashAt(i) : LeakAt(i);
        /// The leak that a hurt at this place opens, and the lashing that holds the logs there.
        public static int LeakBy(int place) { var p = LogAt(place); bool right = Mathf.Abs(p.x) > 0.1f ? p.x > 0f : place < 3, bow = Mathf.Abs(p.y) > 0.1f ? p.y > 0f : place < 6; return right ? bow ? 0 : 1 : bow ? 3 : 2; }
        public static int LashBy(int place) { var p = LogAt(place); bool right = Mathf.Abs(p.x) > 0.1f ? p.x > 0f : place < 3; return (right ? 0 : 3) + (p.y > 0.5f ? 0 : p.y < -0.5f ? 2 : 1); }

        // ---- what it does to her

        /// How high her deck lies over the water, of what it would be: lower with every log that is gone, and under the water once she is full.
        public float Lies(float board, in RaftWear w) { float d = 0f; for (int i = 0; i < RaftWear.Places; i++) if (Weak(w, i) == WearStage.Missing) d += 0.008f; return Mathf.Lerp(Mathf.Max(Mathf.Min(board, 0.04f), board - d), Under, Water); }
        public const float Under = -0.05f;
        /// Which way she hangs, as Raft.Hangs: towards what is broken and where the water comes in, and more so the more of it there is.
        public Vector2 Lists(in RaftWear w)
        {
            var d = Vector2.zero; for (int i = 0; i < RaftWear.Places; i++) if (Weak(w, i) == WearStage.Missing) d += LogAt(i) * 0.011f;
            for (int i = 0; i < Lashes; i++) if (Lashing(i) == LashStage.Parted) d += LashAt(i) * 0.007f; for (int i = 0; i < Leaks; i++) d += LeakAt(i) * (0.012f * (int)Open(i));
            return Vector2.ClampMagnitude(d * (1f + Water), 0.085f);
        }
        /// What is left of a stroke, and how much heavier she is in the water.
        public float Pull(in RaftWear w) { float p = 1f - 0.35f * Water; for (int i = 0; i < RaftWear.Places; i++) if (Weak(w, i) == WearStage.Missing) p -= 0.02f; for (int i = 0; i < Lashes; i++) if (Lashing(i) == LashStage.Parted) p -= 0.03f; return Mathf.Max(0.35f, p); }
        public float Heavy => 1f + 0.8f * Water;
        /// 0 as new .. 1: how much there is to be mended. For how often she creaks.
        public float Bad(in RaftWear w)
        {
            float d = 0f; for (int i = 0; i < RaftWear.Places; i++) { var s = Weak(w, i); d += s == WearStage.Missing ? 0.12f : s == WearStage.Cracked ? 0.05f : 0f; }
            for (int i = 0; i < Lashes; i++) d += 0.08f * (int)Lashing(i); for (int i = 0; i < Leaks; i++) d += 0.12f * (int)Open(i); return Mathf.Clamp01(d);
        }

        // ---- mending

        /// Further than this from the damaged place, along the boards, nobody can get at it.
        public const float Reach = 1.35f;

        /// Whether that is any use there.
        public bool Helps(MendWith with, HurtKind k, int i, in RaftWear w)
        {
            switch (k)
            {
                case HurtKind.Lash: return with == MendWith.Rope && Lashing(i) != LashStage.Sound;
                case HurtKind.Leak: return with >= MendWith.Tar && Leaking(i) != LeakStage.Dry && (In(i) == Plug.None || In(i) == Plug.Pillow && with != MendWith.Pillow);
                case HurtKind.Log: var s = Weak(w, i); return s >= WearStage.Cracked && (with == MendWith.Wood || with == MendWith.Nails || s == WearStage.Cracked && (with == MendWith.Tar || with == MendWith.TarredCloth));
                default: return false;
            }
        }

        /// slack: how much further, where whoever leads goes by what it has seen of the friend.
        /// What somebody who stands there, on the boards, and faces that way would mend with it. False: nothing within reach.
        public bool Find(MendWith with, Vector2 from, Vector2 faces, in RaftWear w, out HurtKind kind, out int at, float slack = 0f)
        {
            kind = HurtKind.None; at = -1; float best = float.MaxValue;
            for (var k = HurtKind.Log; k <= HurtKind.Leak; k++)
                for (int i = 0, n = k == HurtKind.Log ? RaftWear.Places : k == HurtKind.Lash ? Lashes : Leaks; i < n; i++)
                {
                    if (!Helps(with, k, i, w)) continue; var to = At(k, i) - from; float far = to.magnitude; if (far > Reach + slack) continue;
                    // The nearest, of those before them; and with tar a leak rather than a crack.
                    float s = far - 0.5f * Chart2.Dot(to, faces) / Mathf.Max(0.2f, far) + (k == HurtKind.Log && with >= MendWith.Tar ? 1f : 0f); if (s < best) { best = s; kind = k; at = i; }
                }
            return at >= 0;
        }

        /// Done. better: it holds for good, or nearly.
        internal void Mend(MendWith with, HurtKind k, int i, bool better)
        {
            better |= with == MendWith.TarredCloth || with == MendWith.Nails; Mends++; MendAt = (byte)((int)k << 4 | i);
            if (k == HurtKind.Lash) { SetLashing(i, LashStage.Sound); SetKnot(i, better ? Patched.Well : Patched.Rough); }
            else if (k == HurtKind.Log) SetBoard(i, better ? Patched.Well : Patched.Rough);
            else SetIn(i, with == MendWith.Pillow ? Plug.Pillow : better ? Plug.Well : Plug.Rough);
        }
    }
}
