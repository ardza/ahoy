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
    /// Tired: a log that has been in the water too long. It can only be changed for another.
    public enum HurtKind : byte { None, Log, Lash, Leak, Tired }
    /// How old a log looks: dark first, then soft and mossy. From Dark on it can be changed for fresh driftwood.
    public enum LogAge : byte { Fresh, Grey, Dark, Mossy }

    /// What they have: the raft they left the ship on, none, or logs they have laid side by side themselves, whether she floats yet or not.
    public enum RaftSort : byte { Ship, None, Logs }

    /// <summary>
    /// What the raft is made of. Logs lie along her, side by side, and each is tied to the next at the bow end and at the stern end. The same few rules are meant for any
    /// raft that grows out of logs: one for somebody left behind, more logs on a sound one, two made into one. In LegState beside where she lies, so both change in the same moment.
    /// </summary>
    public struct RaftFrame
    {
        /// Fewer than this don't carry anybody; more than that is no small raft any more.
        public const int Fewest = 3, Most = 7, Ends = 2;
        /// The sort, how many logs, and how many of those lie to port of the first one that was laid (of eight, so that it stays right when that one has gone). / A bit for each end of each joint that is tied.
        public byte Data; public ushort Tied;

        public RaftSort Sort { get => (RaftSort)(Data & 3); set => Data = (byte)(Data & ~3 | (int)value); }
        public int Logs { get => Data >> 2 & 7; private set => Data = (byte)(Data & ~(7 << 2) | value << 2); }
        public int Port { get => Data >> 5; private set => Data = (byte)(Data & 31 | value << 5); }
        public static RaftFrame Lost => new RaftFrame { Sort = RaftSort.None };
        public static RaftFrame First => new RaftFrame { Sort = RaftSort.Logs, Logs = 1 };
        public bool Any => Sort != RaftSort.None;
        /// Nothing in it that can't be: for what comes over the line.
        public bool Sound => Sort == RaftSort.Logs ? Logs > 0 && Tied >> (Logs - 1) * Ends == 0 : (int)Sort < 3 && Data >> 2 == 0 && Tied == 0;

        public bool IsTied(int joint, int end) => (Tied >> joint * Ends + end & 1) != 0;
        bool Holds(int joint) => IsTied(joint, 0) && IsTied(joint, 1);
        /// The most logs in a row that hold together, and the first of them.
        public int Run(out int from)
        {
            int best = 0, start = 0; from = 0; for (int i = 0; i < Logs; i++) { if (i > 0 && !Holds(i - 1)) start = i; if (i - start + 1 > best) { best = i - start + 1; from = start; } } return best;
        }
        /// She can be put to sea. / And something on her would stay behind on the sand.
        public bool Floats => Sort == RaftSort.Ship || Sort == RaftSort.Logs && Run(out _) >= Fewest;
        public bool Loose => Sort == RaftSort.Logs && Run(out _) < Logs;
        /// How many people there is room for. / What she carries before the water stands on the boards, as RaftRules counts load; a person is Body.
        public int Room => Sort == RaftSort.Ship ? 9 : Sort == RaftSort.Logs ? Run(out _) - 1 : 0;
        public float Bears => 4.2f * Logs; public const float Body = 3f;
        /// 0 while she carries it easily; 1: twice as much as she can.
        public float Over(float load, int people) => Sort != RaftSort.Logs ? 0f : Mathf.Max(0f, (load + Body * people) / Bears - 1f);

        // ---- where things are: x to starboard, y to the bow, from her middle

        public float LogAt(int i) => (i - (Logs - 1) * 0.5f) * RaftNow.LogWide;
        public Vector2 KnotAt(int joint, int end) => new Vector2(LogAt(joint) + RaftNow.LogWide * 0.5f, end == 0 ? KnotIn : -KnotIn); public const float KnotIn = 0.52f;
        /// The same log keeps this number whatever is laid beside it: so that it keeps its looks.
        public int Which(int i) => (i - Port + 8) & 7;

        // ---- building her

        /// One more log, on that side. shift: how far her middle moves by it, to starboard.
        public bool Add(bool port, out float shift)
        {
            shift = 0f; if (Sort != RaftSort.Logs || Logs >= Most) return false; shift = (port ? -0.5f : 0.5f) * RaftNow.LogWide; Logs++; if (port) { Port = Port + 1 & 7; Tied <<= Ends; } return true;
        }
        public bool Tie(int joint, int end) { if (Sort != RaftSort.Logs || joint < 0 || joint >= Logs - 1 || IsTied(joint, end)) return false; Tied |= (ushort)(1 << joint * Ends + end); return true; }
        /// What isn't tied stays on the sand. left, right: so many logs on either side. shift as in Add.
        public void Trim(out int left, out int right, out float shift)
        {
            int run = Run(out int from); left = from; right = Logs - run - from; shift = (left - right) * 0.5f * RaftNow.LogWide; if (left + right == 0) return;
            Tied = (ushort)(Tied >> from * Ends & (1 << (run - 1) * Ends) - 1); Port = Port - left & 7; Logs = run;
        }
        /// Further than this from a knot nobody can tie it.
        public const float Reach = 1.25f;
        /// Whether rope goes there now. Two logs with one end tied are finished before any others are begun, and the next is begun beside
        /// logs that hold already: so four knots always make three logs float, however many lie there and whoever ties.
        public bool Next(int joint)
        {
            bool half = false, some = false, beside = false; if (Sort != RaftSort.Logs || joint < 0 || joint >= Logs - 1 || Holds(joint)) return false;
            for (int j = 0; j < Logs - 1; j++) { bool holds = Holds(j); if (!holds && (IsTied(j, 0) || IsTied(j, 1))) half = true; if (holds) { some = true; beside |= j == joint - 1 || j == joint + 1; } }
            return half ? IsTied(joint, 0) || IsTied(joint, 1) : !some || beside;
        }
        /// The joint somebody who stands there and faces that way would tie next.
        public bool Find(Vector2 from, Vector2 faces, out int joint, out int end, float slack = 0f)
        {
            joint = end = -1; if (Sort != RaftSort.Logs) return false; float best = float.MaxValue;
            for (int j = 0; j < Logs - 1; j++) for (int e = 0; e < Ends; e++)
                {
                    if (IsTied(j, e) || !Next(j)) continue; var to = KnotAt(j, e) - from; float far = to.magnitude; if (far > Reach + slack) continue;
                    float s = far - 0.4f * Chart2.Dot(to, faces) / Mathf.Max(0.2f, far); if (s < best) { best = s; joint = j; end = e; }
                }
            return joint >= 0;
        }

        // ---- her logs, one by one, as they grow old

        /// The ship's raft is eight logs too, but those lie across her, from the bow to the stern. / How many there are to look after.
        public const int ShipLogs = 8; static readonly float[] Across = { 1.28f, 0.89f, 0.54f, 0.18f, -0.18f, -0.54f, -0.91f, -1.28f };
        public int Timbers => Sort == RaftSort.Ship ? ShipLogs : Sort == RaftSort.Logs ? Logs : 0;
        /// The number a log's age is kept under, whatever is laid beside it. / A bit for each of those that there are.
        public int Key(int i) => Sort == RaftSort.Logs ? Which(i) : i;
        public byte Keys { get { int b = 0; for (int i = 0; i < Timbers; i++) b |= 1 << Key(i); return (byte)b; } }
        /// The middle of log i. / The place on it that is nearest to somebody.
        public Vector2 LogMid(int i) => Sort == RaftSort.Logs ? new Vector2(LogAt(i), 0f) : new Vector2(0f, Across[i & 7]);
        public Vector2 OnLog(int i, Vector2 near) { var m = LogMid(i); return Sort == RaftSort.Logs ? new Vector2(m.x, Mathf.Clamp(near.y, -0.6f, 0.6f)) : new Vector2(Mathf.Clamp(near.x, -1.2f, 1.2f), m.y); }
        /// A place on her edge, as in RaftWear, that is a piece of log i.
        public bool Holds(int i, int place)
        {
            var p = RaftState.LogAt(place); if (Sort == RaftSort.Logs) return Mathf.Clamp(Mathf.RoundToInt(p.x / RaftNow.LogWide + (Logs - 1) * 0.5f), 0, Logs - 1) == i;
            int edge = place / RaftWear.Along; return edge == 0 ? i == 0 : edge == 2 ? i == ShipLogs - 1 : i > 0 && i < ShipLogs - 1 && Mathf.Abs(Across[i] - p.y) < 0.36f;
        }
        /// The log a leak comes up beside: a fresh one there closes it.
        public int LeakLog(int leak) { var p = RaftState.LeakAt(leak); int best = 0; float near = float.MaxValue; for (int i = 0; i < Timbers; i++) { var m = LogMid(i); float d = Sort == RaftSort.Logs ? Mathf.Abs(m.x - p.x) + (i * 2 < Timbers == p.x < 0f ? 0f : 0.01f) : Mathf.Abs(m.y - p.y); if (d < near) { near = d; best = i; } } return best; }
        /// Whether it is time for a fresh one: this is dark with age, or water comes up beside it.
        public bool Spent(in RaftState s, int log) { if (s.Age(Key(log)) >= LogAge.Dark) return true; for (int k = 0; k < RaftState.Leaks; k++) if (s.Open(k) != LeakStage.Dry && LeakLog(k) == log) return true; return false; }
        /// The log somebody who stands there and faces that way would change. False: none within reach.
        public bool FindOld(in RaftState s, Vector2 from, Vector2 faces, out int log, float slack = 0f)
        {
            log = -1; float best = float.MaxValue; for (int i = 0; i < Timbers; i++)
            {
                if (!Spent(s, i)) continue; var to = OnLog(i, from) - from; float far = to.magnitude; if (far > OldReach + slack) continue;
                float d = far - 0.4f * Chart2.Dot(to, faces) / Mathf.Max(0.2f, far) - 0.15f * (int)s.Age(Key(i)); if (d < best) { best = d; log = i; }
            }
            return log >= 0;
        }
        public const float OldReach = 1.0f;

        // ---- how she is at sea

        /// What a stroke is worth on her, how fast she wears, and how high the boards lie.
        public float Pull => Sort == RaftSort.Logs ? 0.52f + 0.045f * Logs : 1f;
        public float Frail => Sort == RaftSort.Logs ? 2.3f - 0.13f * Logs : 1f;
        public float Board(float ships, float load, int people) => Sort == RaftSort.Logs ? Mathf.Lerp(0.22f, 0.04f, Mathf.Clamp01((load + Body * people) / Bears)) - 0.05f * Mathf.Min(1f, Over(load, people)) : ships;
    }

    /// <summary>
    /// How the raft is, apart from what the shark and the rocks have left on her edge (RaftWear): her lashings, her leaks, what has been mended and with what, and
    /// how much water she has taken up. Told whole a few times a second (RaftWire), so whoever comes back knows all of it. How it comes about: RaftMind.
    /// </summary>
    public struct RaftState
    {
        public const int Lashes = 6, Leaks = 4;

        /// Two bits for each: the logs' twelve places as in RaftWear, then the lashings, what they were done again with, the leaks, and what is in those.
        public uint Boards; public ushort Lash, Knots; public byte Leak, Plugs;
        /// Two bits for each log, by RaftFrame.Key: LogAge.
        public ushort Old;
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
        public LogAge Age(int key) => (LogAge)(Old >> key * 2 & 3); internal void SetAge(int key, LogAge a) => Old = (ushort)(Old & ~(3 << key * 2) | (int)a << key * 2);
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
                int k = MendAt >> 4, i = MendAt & 15; return k == 0 ? i == 0 : k == (int)HurtKind.Log ? i < RaftWear.Places : k == (int)HurtKind.Lash ? i < Lashes : k == (int)HurtKind.Leak ? i < Leaks : k == (int)HurtKind.Tired && i < 8;
            }
        }

        // ---- where things are, on the boards: x to starboard, y to the bow

        /// The lashings hold the logs to the two cross beams: three along the starboard one from the bow, then three along the other.
        public static Vector2 LashAt(int i) => RaftNow.Logs == 0 ? new Vector2(i < 3 ? 1.36f : -1.36f, 1.05f * (1 - i % 3)) : new Vector2((Joint(i) + 1 - RaftNow.Logs * 0.5f) * RaftNow.LogWide, i < 3 ? RaftFrame.KnotIn : -RaftFrame.KnotIn);
        /// On a raft of logs: three along the bow end, then three along the stern, where one log is tied to the next. The smallest has only two joints.
        static int Joint(int i) { int j = RaftNow.Logs - 1; return j <= 3 ? Mathf.Min(i % 3, j - 1) : (i % 3) * (j - 1) / 2; }
        public static bool HasLash(int i) => RaftNow.Logs == 0 || i % 3 < RaftNow.Logs - 1;
        /// Between two logs, a little way in from each corner, clear of the coil and of anyone sitting. 0 starboard bow, 1 starboard stern, 2 port stern, 3 port bow.
        public static Vector2 LeakAt(int i) => RaftNow.Logs > 0 ? new Vector2((i < 2 ? 1f : -1f) * (RaftNow.Logs / 2 + 1 - RaftNow.Logs * 0.5f) * RaftNow.LogWide, i == 0 || i == 3 ? 0.28f : -0.24f) : new Vector2(i == 0 ? 0.50f : i == 1 ? 0.78f : -0.95f, i == 0 || i == 3 ? 0.723f : -0.709f);
        public static Vector2 LogAt(int place) => SharkRules.Spot(place / RaftWear.Along, place % RaftWear.Along);
        public static Vector2 At(HurtKind k, int i) => k == HurtKind.Log ? LogAt(i) : k == HurtKind.Lash ? LashAt(i) : LeakAt(i);
        /// The leak that a hurt at this place opens, and the lashing that holds the logs there.
        public static int LeakBy(int place) { var p = LogAt(place); bool right = Mathf.Abs(p.x) > 0.1f ? p.x > 0f : place < 3, bow = Mathf.Abs(p.y) > 0.1f ? p.y > 0f : place < 6; return right ? bow ? 0 : 1 : bow ? 3 : 2; }
        public static int LashBy(int place)
        {
            var p = LogAt(place); if (RaftNow.Logs > 0) { int best = 0; float near = float.MaxValue; for (int i = 0; i < Lashes; i++) { if (!HasLash(i)) continue; float d = (LashAt(i) - p).sqrMagnitude; if (d < near) { near = d; best = i; } } return best; }
            bool right = Mathf.Abs(p.x) > 0.1f ? p.x > 0f : place < 3; return (right ? 0 : 3) + (p.y > 0.5f ? 0 : p.y < -0.5f ? 2 : 1);
        }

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

        /// Where the worst of it is, on the boards. False: there is nothing to mend.
        public bool Worst(in RaftWear w, out Vector2 at)
        {
            at = default; int most = 0; for (int i = 0; i < Leaks; i++) { int n = 3 * (int)Open(i); if (n > most) { most = n; at = LeakAt(i); } } for (int i = 0; i < Lashes; i++) { int n = 2 * (int)Lashing(i); if (n > most) { most = n; at = LashAt(i); } }
            for (int i = 0; i < RaftWear.Places; i++) { int n = Weak(w, i) >= WearStage.Cracked ? (int)Weak(w, i) + 1 : 0; if (n > most) { most = n; at = LogAt(i); } } return most > 0;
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
