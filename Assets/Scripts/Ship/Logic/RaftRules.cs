using System.Collections.Generic;
using UnityEngine;

namespace Ahoy
{
    /// <summary>Where the raft is, how low it rides and what it can hold.</summary>
    public static class RaftRules
    {
        /// The load that counts as fully laden: everything on the ship. Nothing is ever refused or lost for weighing too much.
        public const float Laden = 36f;

        // Share of the way from RaftStart to RaftEnd. Heavy shoves (2 m) reach until about 0:25 and big throws (6 m)
        // until about 0:40, then the falling mast's splash pushes it off and the frayed rope lets it go.
        static readonly float[] T = { 0f, 12f, 25f, 40f, 42.5f, 44.5f, 52f, 60f };
        static readonly float[] S = { 0f, 0.05f, 0.20f, 0.53f, 0.60f, 0.74f, 0.84f, 1f };

        public static float Drift01(float t)
        {
            if (t <= T[0]) return 0f;
            for (int i = 1; i < T.Length; i++)
                if (t < T[i]) return Mathf.Lerp(S[i - 1], S[i], (t - T[i - 1]) / (T[i] - T[i - 1]));
            return 1f;
        }

        public static Vector3 Place(float t) => Vector3.Lerp(ShipLayout.RaftStart, ShipLayout.RaftEnd, Drift01(t));

        /// Height of the boards above the water: visibly lower with each load, never awash.
        public static float Freeboard(int load, int crew) => Mathf.Max(0.05f, 0.38f - 0.0082f * (load + crew * 1.5f));

        /// 0 bare .. 1 fully laden. A laden raft answers the swell slowly and hardly bobs. For show: it changes
        /// neither the drift nor what can be thrown aboard.
        public static float Heft(int load) => Mathf.Clamp01(load / Laden);

        /// Four people sit in a row along the side facing the ship: crew at the ends, captains between them. Raft space.
        /// `place` is the one CrewPlaces gave them.
        /// The third sits where a second captain would, and there is never both.
        public static Vector3 CrewSeat(int place) => RaftNow.Logs > 0 ? LogSeat(place) : place == 2 ? CaptainSeat(1) : new Vector3(SeatX, 0f, place == 0 ? 0.99f : -0.69f);
        public static Vector3 CaptainSeat(int captain) => new Vector3(SeatX, 0f, captain == 0 ? 0.43f : -0.13f);
        const float SeatX = 1.29f;
        /// On a raft of logs they sit in the middle, towards the stern, so that a captain can kneel on either side; on a wide one two sit abreast.
        static Vector3 LogSeat(int place) => RaftNow.Logs < 5 ? new Vector3(0f, 0f, place == 0 ? 0.08f : place == 1 ? -0.50f : 0.62f) : new Vector3(place == 0 ? 0.30f : place == 1 ? -0.30f : 0f, 0f, place == 2 ? 0.10f : -0.46f);
        /// Half the room each of them has.
        public const float SeatHalf = 0.28f;

        public static int LoadOf(IReadOnlyList<ItemDef> cargo)
        {
            int n = 0;
            for (int i = 0; i < cargo.Count; i++) n += cargo[i].Load;
            return n;
        }
    }

    /// <summary>
    /// Packs cargo on the raft in raft space (x to starboard, z to the bow, metres from its centre).
    /// Heavy things go amidships, the rest line the edges, and the side facing the ship stays clear for people.
    /// When the boards run out, small things sit on top of broad flat ones. There is always somewhere.
    /// </summary>
    public sealed class CargoGrid
    {
        public struct Slot { public float X, Z, Y; public bool Turned; }

        const float Cell = 0.1f, Edge = 0.12f, Gap = 0.05f;
        public const float CrewMinX = 0.5f, CrewMaxX = 1.8f, CrewMinZ = -1.0f, CrewMaxZ = 1.3f;
        /// With a crowded raft people make do with a narrower strip.
        public const float TightMinX = 1.0f;
        readonly int _nx, _nz; readonly Vector2 _deck; readonly bool _logs;
        /// How high the cargo stands in each cell, and whether its top will carry something else.
        readonly float[] _top;
        readonly bool[] _flat;

        /// Everything that takes two hands has its own place, kept for it whatever comes aboard first: the rest is
        /// packed round them.
        static Dictionary<string, Slot> _places;
        readonly HashSet<string> _here = new HashSet<string>();

        public CargoGrid()
        {
            _deck = RaftNow.Deck; _logs = RaftNow.Logs > 0;
            _nx = Mathf.RoundToInt(_deck.x / Cell);
            _nz = Mathf.RoundToInt(_deck.y / Cell);
            _top = new float[_nx * _nz];
            _flat = new bool[_nx * _nz];
            if (_logs || _places != null) return;
            var plan = new Dictionary<string, Slot>();
            var big = ItemCatalog.All.FindAll(d => d.Hands == 2);
            big.Sort((p, q) => Rank(q).CompareTo(Rank(p)));
            foreach (var d in big)
                if (OnBoards(d.Bounds, d.Size == ItemSize.Heavy, TightMinX, 0f, out var s)) { plan[d.Id] = s; Fill(s, d.Bounds, Kept, false); }
            Clear();
            _places = plan;
        }

        /// Long things first, for the edges, then the heavy ones for the middle.
        static float Rank(ItemDef d) => Mathf.Max(d.Bounds.x, d.Bounds.z) > 1.6f ? 100f : d.Size == ItemSize.Heavy ? 50f : d.Bounds.x * d.Bounds.z;

        public void Clear() { _here.Clear(); for (int i = 0; i < _top.Length; i++) { _top[i] = 0f; _flat[i] = false; } }

        /// Broad, steady things that others can be stood on.
        static bool Carries(string id) => id == "water" || id == "keg" || id == "barrel" || id == "hardtack" || id == "docbag" || id == "sailcloth" || id == "rope" || id == "blanket" || id == "pillow" || id == "tar" || id == "concertina" || id == "pot";

        public Slot Add(ItemDef d)
        {
            var size = d.Bounds;
            bool heavy = d.Size == ItemSize.Heavy;
            Slot s = default; if (_logs || !_places.TryGetValue(d.Id, out s) || !Bare(s, size))
            {
                Keep(true);
                bool found = OnBoards(size, heavy, CrewMinX, Gap, out s) || OnBoards(size, heavy, TightMinX, 0f, out s) || OnTop(size, 0.8f, 0.5f, out s)
                             || OnTop(size, 0.8f, 9f, out s) || OnTop(size, 0.6f, 9f, out s) || OnTop(size, 0.45f, 9f, out s)
                             || OnTop(size, 0.5f, 9f, out s, true) || OnTop(size, 0f, 9f, out s, true);
                Keep(false);
            }
            _here.Add(d.Id);
            Fill(s, size, s.Y + size.y, Carries(d.Id));
            return s;
        }

        /// Marks, or unmarks, the places of what isn't here yet.
        void Keep(bool on)
        {
            if (_logs) return;
            foreach (var d in ItemCatalog.All)
                if (!_here.Contains(d.Id) && _places.TryGetValue(d.Id, out var s)) Fill(s, d.Bounds, on ? Kept : 0f, false);
        }
        const float Kept = 50f;

        void Fill(Slot s, Vector3 size, float top, bool flat)
        {
            Span(s, size, out int a, out int b, out int c, out int e);
            for (int x = a; x <= b; x++) for (int z = c; z <= e; z++) { _top[x + z * _nx] = top; _flat[x + z * _nx] = flat; }
        }

        bool Bare(Slot s, Vector3 size) { float w = (s.Turned ? size.z : size.x) * 0.5f, d = (s.Turned ? size.x : size.z) * 0.5f; return Bare(s.X, s.Z, w, d); }

        void Span(Slot s, Vector3 size, out int a, out int b, out int c, out int d)
        {
            float w = (s.Turned ? size.z : size.x) * 0.5f, l = (s.Turned ? size.x : size.z) * 0.5f;
            Span(s.X - w, s.X + w, s.Z - l, s.Z + l, out a, out b, out c, out d);
        }

        bool OnBoards(Vector3 size, bool heavy, float crewMinX, float gap, out Slot best)
        {
            best = default;
            float cost = float.PositiveInfinity, hx = _deck.x * 0.5f - Edge, hz = _deck.y * 0.5f - Edge;
            for (int turn = 0; turn < 2; turn++)
            {
                float w = (turn == 0 ? size.x : size.z) * 0.5f, d = (turn == 0 ? size.z : size.x) * 0.5f;
                for (float x = -hx + w; x <= hx - w + 1e-3f; x += Cell)
                    for (float z = -hz + d; z <= hz - d + 1e-3f; z += Cell)
                    {
                        if (InTheWay(x, z, w, d, crewMinX) || !Bare(x, z, w + gap, d + gap)) continue;
                        float k = heavy ? (x + 0.35f) * (x + 0.35f) + z * z
                            : Mathf.Min(x - w + hx, Mathf.Min(hz - d - z, z - d + hz)) * 3f + (x + hx) * 0.25f + turn * 0.05f;
                        if (k < cost) { cost = k; best = new Slot { X = x, Z = z, Turned = turn == 1 }; }
                    }
            }
            return cost < float.PositiveInfinity;
        }

        /// The lowest place to stand it where at least `steady` of its base rests on something made to carry it.
        bool OnTop(Vector3 size, float steady, float highest, out Slot best, bool anything = false)
        {
            best = default;
            float cost = float.PositiveInfinity, hx = _deck.x * 0.5f - Edge, hz = _deck.y * 0.5f - Edge;
            for (int turn = 0; turn < 2; turn++)
            {
                float w = (turn == 0 ? size.x : size.z) * 0.5f, d = (turn == 0 ? size.z : size.x) * 0.5f;
                for (float x = -hx + w; x <= hx - w + 1e-3f; x += Cell)
                    for (float z = -hz + d; z <= hz - d + 1e-3f; z += Cell)
                    {
                        if (InTheWay(x, z, w, d, TightMinX)) continue;
                        Span(x - w, x + w, z - d, z + d, out int a, out int b, out int c, out int e);
                        float y = 0f;
                        for (int i = a; i <= b; i++) for (int j = c; j <= e; j++) y = Mathf.Max(y, _top[i + j * _nx]);
                        if (y >= Kept || y > highest) continue;
                        int under = 0, all = (b - a + 1) * (e - c + 1);
                        for (int i = a; i <= b; i++) for (int j = c; j <= e; j++) if (_top[i + j * _nx] > y - 0.03f && (_flat[i + j * _nx] || anything)) under++;
                        float rests = under / (float)all;
                        if (rests < steady) continue;
                        float k = y + (1f - rests) * 0.6f;
                        if (k < cost) { cost = k; best = new Slot { X = x, Z = z, Y = y, Turned = turn == 1 }; }
                    }
            }
            return cost < float.PositiveInfinity;
        }

        bool InTheWay(float x, float z, float w, float d, float crewMinX) => _logs ? crewMinX < TightMinX && z - d < 0.24f : x + w > crewMinX && x - w < CrewMaxX && z + d > CrewMinZ && z - d < CrewMaxZ;

        bool Bare(float x, float z, float w, float d)
        {
            Span(x - w, x + w, z - d, z + d, out int a, out int b, out int c, out int e);
            for (int i = a; i <= b; i++) for (int j = c; j <= e; j++) if (_top[i + j * _nx] > 0f) return false;
            return true;
        }

        void Span(float x0, float x1, float z0, float z1, out int a, out int b, out int c, out int d)
        {
            float ox = _deck.x * 0.5f, oz = _deck.y * 0.5f;
            a = Mathf.Clamp(Mathf.FloorToInt((x0 + ox) / Cell + 1e-3f), 0, _nx - 1);
            b = Mathf.Clamp(Mathf.CeilToInt((x1 + ox) / Cell - 1e-3f) - 1, 0, _nx - 1);
            c = Mathf.Clamp(Mathf.FloorToInt((z0 + oz) / Cell + 1e-3f), 0, _nz - 1);
            d = Mathf.Clamp(Mathf.CeilToInt((z1 + oz) / Cell - 1e-3f) - 1, 0, _nz - 1);
        }
    }
}
