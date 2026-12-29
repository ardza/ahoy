using System.Collections.Generic;
using UnityEngine;

namespace Ahoy
{
    /// <summary>Where the raft is, how low it rides and what it can hold.</summary>
    public static class RaftRules
    {
        /// The load that counts as fully laden: everything on the ship. Nothing is ever refused or lost for weighing too much.
        public const float Laden = 21f;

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
        public static float Freeboard(int load, int crew) => Mathf.Max(0.05f, 0.38f - 0.0115f * (load + crew * 1.5f));

        /// 0 bare .. 1 fully laden. A laden raft answers the swell slowly and hardly bobs. For show: it changes
        /// neither the drift nor what can be thrown aboard.
        public static float Heft(int load) => Mathf.Clamp01(load / Laden);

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
    /// </summary>
    public sealed class CargoGrid
    {
        public struct Slot { public float X, Z, Y; public bool Turned; }

        const float Cell = 0.1f, Edge = 0.12f, Gap = 0.05f;
        public const float CrewMinX = 0.5f, CrewMaxX = 1.8f, CrewMinZ = -0.75f, CrewMaxZ = 1.3f;
        /// With a crowded raft people make do with a narrower strip.
        public const float TightMinX = 1.0f;
        readonly int _nx, _nz;
        readonly bool[] _used;
        readonly List<Slot> _placed = new List<Slot>();
        readonly List<Vector3> _sizes = new List<Vector3>();
        readonly List<int> _keys = new List<int>();

        public CargoGrid()
        {
            _nx = Mathf.RoundToInt(ShipLayout.RaftSize.x / Cell);
            _nz = Mathf.RoundToInt(ShipLayout.RaftSize.y / Cell);
            _used = new bool[_nx * _nz];
            Clear();
        }

        public void Clear()
        {
            _placed.Clear(); _sizes.Clear(); _keys.Clear();
            Repaint();
        }

        public Slot Add(int key, Vector3 size, bool heavy)
        {
            var best = new Slot();
            float bestCost = float.PositiveInfinity;
            float hx = ShipLayout.RaftSize.x * 0.5f - Edge, hz = ShipLayout.RaftSize.y * 0.5f - Edge;
            for (int squeeze = 0; squeeze < 2 && float.IsPositiveInfinity(bestCost); squeeze++)
            {
                if (squeeze == 1) Repaint(TightMinX);
                for (int turn = 0; turn < 2; turn++)
                {
                    float w = (turn == 0 ? size.x : size.z) * 0.5f, d = (turn == 0 ? size.z : size.x) * 0.5f;
                    for (float x = -hx + w; x <= hx - w + 1e-3f; x += Cell)
                        for (float z = -hz + d; z <= hz - d + 1e-3f; z += Cell)
                        {
                            if (!Free(x, z, w + (squeeze == 0 ? Gap : 0f), d + (squeeze == 0 ? Gap : 0f))) continue;
                            float cost;
                            if (heavy) cost = (x + 0.35f) * (x + 0.35f) + z * z;
                            else cost = Mathf.Min(x - w + hx, Mathf.Min(hz - d - z, z - d + hz)) * 3f + (x + hx) * 0.25f + (turn == 1 ? 0.05f : 0f);
                            if (cost < bestCost) { bestCost = cost; best = new Slot { X = x, Z = z, Turned = turn == 1 }; }
                        }
                }
            }
            if (float.IsPositiveInfinity(bestCost))
            {
                // No room on the boards: on top of the lowest thing it fits on.
                float low = float.PositiveInfinity;
                for (int i = 0; i < _placed.Count; i++)
                {
                    float top = _placed[i].Y + _sizes[i].y + Stacked(i);
                    if (top >= low) continue;
                    low = top;
                    float w = Mathf.Min(hx, (_placed[i].Turned ? size.z : size.x) * 0.5f), d = Mathf.Min(hz, (_placed[i].Turned ? size.x : size.z) * 0.5f);
                    best = new Slot { X = Mathf.Clamp(_placed[i].X, w - hx, hx - w), Z = Mathf.Clamp(_placed[i].Z, d - hz, hz - d), Y = top, Turned = _placed[i].Turned };
                }
            }
            _placed.Add(best); _sizes.Add(size); _keys.Add(key);
            Repaint();
            return best;
        }

        public void Remove(int key)
        {
            int i = _keys.IndexOf(key);
            if (i < 0) return;
            _placed.RemoveAt(i); _sizes.RemoveAt(i); _keys.RemoveAt(i);
            Repaint();
        }

        float Stacked(int i)
        {
            float h = 0f;
            for (int j = 0; j < _placed.Count; j++)
                if (j != i && _placed[j].Y > _placed[i].Y && Mathf.Abs(_placed[j].X - _placed[i].X) < 0.5f && Mathf.Abs(_placed[j].Z - _placed[i].Z) < 0.5f) h += _sizes[j].y;
            return h;
        }

        void Repaint(float crewMinX = CrewMinX)
        {
            for (int i = 0; i < _used.Length; i++) _used[i] = false;
            Fill(crewMinX, CrewMaxX, CrewMinZ, CrewMaxZ);
            for (int i = 0; i < _placed.Count; i++) Paint(_placed[i], _sizes[i]);
        }

        void Paint(Slot s, Vector3 size)
        {
            float w = (s.Turned ? size.z : size.x) * 0.5f, d = (s.Turned ? size.x : size.z) * 0.5f;
            Fill(s.X - w, s.X + w, s.Z - d, s.Z + d);
        }

        void Fill(float x0, float x1, float z0, float z1)
        {
            Span(x0, x1, z0, z1, out int a, out int b, out int c, out int d);
            for (int x = a; x <= b; x++) for (int z = c; z <= d; z++) _used[x + z * _nx] = true;
        }

        bool Free(float x, float z, float w, float d)
        {
            Span(x - w, x + w, z - d, z + d, out int a, out int b, out int c, out int e);
            for (int i = a; i <= b; i++) for (int j = c; j <= e; j++) if (_used[i + j * _nx]) return false;
            return true;
        }

        void Span(float x0, float x1, float z0, float z1, out int a, out int b, out int c, out int d)
        {
            float ox = ShipLayout.RaftSize.x * 0.5f, oz = ShipLayout.RaftSize.y * 0.5f;
            a = Mathf.Clamp(Mathf.FloorToInt((x0 + ox) / Cell + 1e-3f), 0, _nx - 1);
            b = Mathf.Clamp(Mathf.CeilToInt((x1 + ox) / Cell - 1e-3f) - 1, 0, _nx - 1);
            c = Mathf.Clamp(Mathf.FloorToInt((z0 + oz) / Cell + 1e-3f), 0, _nz - 1);
            d = Mathf.Clamp(Mathf.CeilToInt((z1 + oz) / Cell - 1e-3f) - 1, 0, _nz - 1);
        }
    }
}
