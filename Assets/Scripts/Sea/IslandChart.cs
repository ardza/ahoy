using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// What gets a mark on the map, once somebody carrying it has been there. Never anything that only lies about.
    public enum ChartMark : byte { Spring, Hut, Camp, Wreck }

    public struct ChartPlace { public ChartMark Kind; public Vector3 At; }

    /// <summary>
    /// One island as far as it has been drawn: which squares of it whoever carried the map has seen, which places they came to, and where the
    /// raft was when they last saw it. In the island's own space, +Z up. No picture: that is ChartDrawing's, made from this on every PC alike.
    /// </summary>
    public sealed class IslandChart
    {
        /// Squares to a side, and metres to a square: 512 bytes for the whole.
        public const int Wide = 64, Bytes = Wide * Wide / 8; public const float Square = 3.2f, Half = Wide * Square * 0.5f;
        public const byte NoRaft = 255;

        /// The seed of the voyage it was drawn on, which is the island's too.
        public readonly uint Island;
        readonly byte[] seen = new byte[Bytes];
        public int Count { get; private set; }
        /// A bit for each of ChartEye.Places.
        public byte Found { get; private set; }
        /// Where the raft was last seen, in squares of 256 to a side. NoRaft in X: never.
        public byte RaftX { get; private set; } = NoRaft; public byte RaftZ { get; private set; }
        /// Goes up with everything new on it.
        public int Turn { get; private set; }

        /// Drawn on bark, and not on sailcloth.
        public readonly bool Bark;
        public IslandChart(uint island, bool bark = false) { Island = island; Bark = bark; }

        public static int CellOf(float x, float z) { int i = Mathf.FloorToInt((x + Half) / Square), k = Mathf.FloorToInt((z + Half) / Square); return i < 0 || k < 0 || i >= Wide || k >= Wide ? -1 : k * Wide + i; }
        public static Vector2 Middle(int cell) => new Vector2((cell % Wide + 0.5f) * Square - Half, (cell / Wide + 0.5f) * Square - Half);
        public bool Seen(int cell) => cell >= 0 && (seen[cell >> 3] >> (cell & 7) & 1) != 0;
        public bool See(int cell) { if (cell < 0 || cell >= Wide * Wide || Seen(cell)) return false; seen[cell >> 3] |= (byte)(1 << (cell & 7)); Count++; Turn++; return true; }
        public bool Has(int place) => (Found >> place & 1) != 0;
        public void Mark(int place) { if (!Has(place)) { Found |= (byte)(1 << place); Turn++; } }

        const float RaftGrain = Half * 2f / 250f;
        public bool HasRaft => RaftX != NoRaft;
        public Vector2 Raft => new Vector2(RaftX * RaftGrain - Half, RaftZ * RaftGrain - Half);
        /// Only when it lies somewhere else by now: a new mark takes the old one's place.
        public void SetRaft(Vector2 at)
        {
            if (Mathf.Abs(at.x) >= Half || Mathf.Abs(at.y) >= Half || HasRaft && Chart2.Dist(at, Raft) < 2.5f) return;
            RaftX = (byte)Mathf.RoundToInt((at.x + Half) / RaftGrain); RaftZ = (byte)Mathf.RoundToInt((at.y + Half) / RaftGrain); Turn++;
        }

        /// Straight from another PC.
        public void Marks(byte found, byte raftX, byte raftZ) { if (found == Found && raftX == RaftX && raftZ == RaftZ) return; Found = found; RaftX = raftX; RaftZ = raftZ; Turn++; }
        public byte this[int i] => seen[i];
        /// Eight squares at once, for the wire. What has been seen stays seen.
        public void Add(int i, byte bits) { for (int k = 0; k < 8; k++) if ((bits >> k & 1) != 0) See(i * 8 + k); }
    }

    /// <summary>
    /// What can be seen of an island from a place on it. High ground sees far, unless higher ground is in the way; a spyglass further still, one way.
    /// The heights are taken once, a little at a time, and the drawing uses them too.
    /// </summary>
    public sealed class ChartEye
    {
        public const int Fine = IslandChart.Wide * 2; public const float Step = IslandChart.Square * 0.5f;
        /// Metres one sees among the trees; for every metre of height above the low ground; and along open water and sand.
        public const float Near = 14f, PerMetre = 4.2f, Low = 3.5f, Open = 2.4f;
        /// How much further a spyglass goes, and degrees to either side of where it points.
        public const float Glass = 3.2f, GlassHalf = 9f;
        /// This near, a place has been found. / And the raft is in plain sight.
        public const float Finds = 7f, SeesRaft = 45f;
        const float Eyes = 1.5f;

        readonly IslandShape shape; readonly float[] high = new float[Fine * Fine]; int taken;
        public readonly List<ChartPlace> Places;
        public bool Ready => taken >= high.Length;

        public ChartEye(IslandShape s) { shape = s; Places = PlacesOf(s); }

        /// True once there is nothing left to do.
        public bool Work(System.Diagnostics.Stopwatch clock, double ms)
        {
            while (taken < high.Length) { for (int i = 0; i < 16; i++, taken++) high[taken] = shape.Height(X(taken % Fine), X(taken / Fine)); if (clock.Elapsed.TotalMilliseconds > ms) return Ready; }
            return true;
        }
        public static float X(int i) => (i + 0.5f) * Step - IslandChart.Half;

        public float Height(float x, float z)
        {
            float u = Mathf.Clamp((x + IslandChart.Half) / Step - 0.5f, 0f, Fine - 1.001f), v = Mathf.Clamp((z + IslandChart.Half) / Step - 0.5f, 0f, Fine - 1.001f); int i = (int)u, k = (int)v; u -= i; v -= k; int n = k * Fine + i;
            return (high[n] * (1f - u) + high[n + 1] * u) * (1f - v) + (high[n + Fine] * (1f - u) + high[n + Fine + 1] * u) * v;
        }
        internal float At(int i, int k) => high[k * Fine + i];

        /// The spring, the hut, somebody's camp and the wreck, where the island has them.
        static List<ChartPlace> PlacesOf(IslandShape s)
        {
            var l = new List<ChartPlace>(); void Add(ChartMark k, Vector3 at) { if (l.Count < 8) l.Add(new ChartPlace { Kind = k, At = at }); }
            foreach (var o in s.Spots) if (o.Kind == SpotKind.Spring) Add(ChartMark.Spring, o.At); else if (o.Kind == SpotKind.OldHut || o.Kind == SpotKind.Hut) Add(ChartMark.Hut, o.At); else if (s.Kind != IslandKind.Wild && o.Kind == SpotKind.Camp) Add(ChartMark.Camp, o.At); else if (o.Kind == SpotKind.Timber) Add(ChartMark.Wreck, o.At);
            foreach (var a in s.Areas) if (a.Name == "Old camp") Add(ChartMark.Camp, new Vector3(a.At.x, s.Height(a.At.x, a.At.y), a.At.y));
            foreach (var p in s.Props) if (p.Name == "isle_wreck_ribs") Add(ChartMark.Wreck, p.At);
            return l;
        }

        /// Whoever carries the map stands at feet and looks round. raft: where it is, all in the island's own space. glass: which way they point one, degrees, or null.
        public void Look(IslandChart on, Vector3 feet, float? glass, Vector2? raft)
        {
            if (!Ready || shape.Under != null && shape.Under.Holds(feet, 0.6f)) return; // nothing to be seen of the island from under it
            for (int i = 0; i < Places.Count; i++) if (!on.Has(i) && Chart2.Dist(new Vector2(feet.x, feet.z), new Vector2(Places[i].At.x, Places[i].At.z)) < Finds && Mathf.Abs(feet.y - Places[i].At.y) < 4f) on.Mark(i);
            var eye = new Vector3(feet.x, Mathf.Max(feet.y, 0f) + Eyes, feet.z); float reach = Near + PerMetre * Mathf.Max(0f, feet.y - Low), far = reach * Mathf.Max(Open, glass.HasValue ? Glass : 1f);
            if (raft.HasValue && Chart2.Dist(raft.Value, new Vector2(eye.x, eye.z)) < Mathf.Max(SeesRaft, reach) && Clear(eye, raft.Value.x, raft.Value.y, 1f)) on.SetRaft(raft.Value);
            int x0 = Mathf.Max(0, Mathf.FloorToInt((eye.x - far + IslandChart.Half) / IslandChart.Square)), x1 = Mathf.Min(IslandChart.Wide - 1, Mathf.FloorToInt((eye.x + far + IslandChart.Half) / IslandChart.Square));
            int z0 = Mathf.Max(0, Mathf.FloorToInt((eye.z - far + IslandChart.Half) / IslandChart.Square)), z1 = Mathf.Min(IslandChart.Wide - 1, Mathf.FloorToInt((eye.z + far + IslandChart.Half) / IslandChart.Square));
            for (int k = z0; k <= z1; k++) for (int i = x0; i <= x1; i++)
                {
                    int c = k * IslandChart.Wide + i; if (on.Seen(c)) continue; var m = IslandChart.Middle(c); float dx = m.x - eye.x, dz = m.y - eye.z, d = Mathf.Sqrt(dx * dx + dz * dz); if (d > far) continue;
                    if (d < 5f) { on.See(c); continue; }
                    float h = Height(m.x, m.y), to = h < 0.9f ? Mathf.Max(reach, Near * Open) : reach;
                    if (d > to && !(glass.HasValue && d < reach * Glass && Mathf.Abs(Chart2.Turn(glass.Value, Chart2.Heading(new Vector2(dx, dz)))) < GlassHalf)) continue;
                    if (Clear(eye, m.x, m.y, h + 1.2f)) on.See(c);
                }
        }

        /// No ground stands in the way of it.
        bool Clear(Vector3 eye, float x, float z, float y)
        {
            float dx = x - eye.x, dz = z - eye.z, d = Mathf.Sqrt(dx * dx + dz * dz); y = Mathf.Max(y, 0.5f); int n = Mathf.CeilToInt(d / (Step * 1.3f));
            for (int i = 1; i < n; i++) { float t = i / (float)n; if (Height(eye.x + dx * t, eye.z + dz * t) > eye.y + (y - eye.y) * t + 0.15f) return false; }
            return true;
        }
    }
}
