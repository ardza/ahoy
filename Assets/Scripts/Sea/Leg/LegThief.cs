using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>
    /// Whoever gets up by themselves may find that something has been at their things: one thing at most, taken by what lives in that place. Food may be eaten; anything
    /// else lies some way off, where somebody on their feet can get at it, and never what the raft can't do without. No message says so. The marks on the ground lead there.
    /// Whoever leads decides (Comes); the marks both PCs lay from LegState.Bodies.Mark.
    /// </summary>
    sealed class LegThief
    {
        /// How often something comes at all. / How near they lie. / Seconds until the marks have gone.
        const float Comes_ = 0.65f, By = 3.6f, Lasts = 300f; const float Near = 8f, Far = 14f;
        static readonly string[] Needed = { "oar", "rope", "hammer", "tar", "sailcloth", "map", "water", "cutlass", "docbag", "pole", "bell", "keg" }, Light = { "blanket", "hats", "pillow", "bark", "vine", "twisted" };

        readonly LegSea sea; int shown = -1; float left; GameObject marks; readonly List<Object> made = new List<Object>();
        internal LegThief(LegSea s) { sea = s; }

        internal void End() { left = 0f; if (marks != null) Object.Destroy(marks); marks = null; foreach (var o in made) if (o != null) Object.Destroy(o); made.Clear(); }

        // ------------------------------------------------------------ whoever leads

        internal enum Place { Raft, Beach, Jungle, Cave, Rock }
        Vector3 Local(Vector3 world) => sea.Island.transform.InverseTransformPoint(world);
        IslandShape Shape => sea.Plan.Shape;

        internal Place Where(Vector3 world)
        {
            if (Raft.Current != null && Raft.Current.Contains(world, 0.1f)) return Place.Raft; var l = Local(world);
            if (Shape.Under != null && Shape.Under.Holds(l, 0.5f)) return Place.Cave; if (l.y < 1.35f) return Place.Beach;
            return Shape.Kind != IslandKind.Wild || ShipProbe.OnRock(world) || !Wooded(l) ? Place.Rock : Place.Jungle;
        }
        /// Trees and rocks stand about within a few steps.
        bool Wooded(Vector3 l) { int n = 0; for (int k = 0; k < 12; k++) { float a = k * Mathf.PI / 6f, r = k % 2 == 0 ? 3f : 5.5f; if (Shape.Blocks(l.x + Mathf.Sin(a) * r, l.z + Mathf.Cos(a) * r, 0.8f)) n++; } return n >= 2; }

        static bool Food(string id) => id == "limes" || ItemCatalog.IsFish(id) || id == "oysters" || id == "mussels" || id == "crab";
        static bool Is(string[] of, string id) => System.Array.IndexOf(of, id) >= 0;

        /// who has just been told that they may get up. True if something has come.
        internal bool Comes(int who, IPlayer p, BodyMind mind)
        {
            if (p == null || p.Transform == null) return false; var at = p.Transform.position; uint dice = Hash.Mix(sea.State.Seed + (uint)who * 97u, (uint)(sea.State.Time * 7f) + 13u); float Roll(uint n) => Hash.Unit(Hash.Mix(dice, n));
            if (Roll(1) > Comes_) return false; var place = Where(at); ItemObject best = null; float most = 0f;
            var live = ItemSpawner.Live;
            for (int i = 0; i < live.Count; i++)
            {
                var it = live[i]; if (it == null || !it.gameObject.activeInHierarchy || it.Def == null || it.Held || it.Number < 0 || it.Number >= ItemCatalog.All.Count && !Food(it.Def.Id) || Is(Needed, it.Def.Id) || it.Def.Size == ItemSize.Heavy || it.Aboard != (place == Place.Raft)) continue;
                if (sea.Fire != null && sea.Fire.Holds(it.Number) || (it.transform.position - at).sqrMagnitude > By * By || sea.Emptying(it.Number)) continue; if (Who(place, it.Def, Roll(2)) == Thief.None) continue;
                float good = (Food(it.Def.Id) ? 1.6f : 1f) * (0.4f + Roll(20u + (uint)i)); if (good > most) { most = good; best = it; }
            }
            if (best == null) return false; var thief = Who(place, best.Def, Roll(2)); var from = place == Place.Raft ? Raft.Current.transform.InverseTransformPoint(best.transform.position) : Local(best.transform.position); var to = from;
            bool eats = Food(best.Def.Id) && (thief == Thief.Gulls || thief == Thief.Pig || thief == Thief.Rats);
            if (place != Place.Raft && !Way(thief, from, dice, out to)) return false;
            if (eats) sea.Gone(best); else Move(best, to, Roll(4) * 360f);
            mind.Mark = new ThiefMark { Who = thief, Turn = (byte)(mind.Mark.Turn + 1), From = from, To = to }; return true;
        }

        static Thief Who(Place at, ItemDef d, float roll)
        {
            bool food = Food(d.Id), light = Is(Light, d.Id), small = d.Size <= ItemSize.Small;
            switch (at)
            {
                case Place.Raft: return food ? Thief.Gulls : Thief.None;
                case Place.Beach: return food ? roll < 0.6f ? Thief.Gulls : Thief.Crabs : small && roll < 0.45f ? Thief.Crabs : d.Sinks ? small ? Thief.Crabs : Thief.None : Thief.Tide;
                case Place.Jungle: return food ? Thief.Pig : small ? Thief.Monkey : Thief.None;
                case Place.Cave: return food ? Thief.Rats : Thief.Rolled;
                default: return food ? Thief.Gulls : light ? Thief.Wind : Thief.None;
            }
        }

        /// Somewhere that thief would go, and a captain can follow.
        bool Way(Thief who, Vector3 from, uint dice, out Vector3 to)
        {
            to = from; var u = Shape.Under;
            if (who == Thief.Rats || who == Thief.Rolled)
            {
                for (uint k = 0; k < 24; k++)
                {
                    bool pool = (k + dice & 1) == 0; var c = pool ? u.Pool : u.Crack; float a = Hash.Unit(Hash.Mix(dice, 40u + k)) * 2f * Mathf.PI, r = pool ? u.PoolR * 0.8f : u.CrackR + 0.55f, x = c.x + Mathf.Sin(a) * r, z = c.z + Mathf.Cos(a) * r;
                    to = new Vector3(x, u.Floor(x, z), z); if (u.Holds(to, 0.2f) && to.y > -0.6f && (to - from).sqrMagnitude > 2f) return true;
                }
                return false;
            }
            var shore = sea.Leg.Shore; if (shore == null || !shore.Ready) return false; float best = float.MinValue; bool any = false, near = who == Thief.Crabs || who == Thief.Gulls || who == Thief.Tide;
            for (uint k = 0; k < 90; k++)
            {
                float a = Hash.Unit(Hash.Mix(dice, 100u + k)) * 2f * Mathf.PI, r = Mathf.Lerp(near ? 5f : Near, near ? 10f : Far, Hash.Unit(Hash.Mix(dice, 200u + k))), x = from.x + Mathf.Sin(a) * r, z = from.z + Mathf.Cos(a) * r;
                if (!shore.Reached(x, z)) continue; float h = Shape.Height(x, z); if (h < 0.12f || Mathf.Abs(h - from.y) > 4f || u != null && u.Holds(new Vector3(x, h, z), 0.5f)) continue; bool low = h < 1.3f, tree = Shape.Blocks(x, z, 2.4f); float good;
                switch (who)
                {
                    case Thief.Tide: if (!low) continue; good = -Mathf.Abs(h - 0.35f); break;
                    case Thief.Crabs: if (!low) continue; good = -h; break;
                    case Thief.Monkey: good = tree ? r + 99f : r; break; // at the foot of a tree if there is one to be had
                    case Thief.Wind: if (h > from.y + 0.2f) continue; good = from.y - h; break;
                    default: good = Hash.Unit(Hash.Mix(dice, 300u + k)); break;
                }
                if (good <= best) continue; best = good; to = new Vector3(x, h, z); any = true;
            }
            return any;
        }

        void Move(ItemObject i, Vector3 local, float yaw)
        {
            var up = Shape.Under != null && Shape.Under.Holds(local, 0.5f) ? Vector3.up : sea.Island.transform.TransformDirection(Shape.Normal(local.x, local.z)); ItemSpawner.Lie(i.Def, sea.Island.transform.TransformPoint(local), up, yaw, out var pos, out var rot);
            if (!i.Body.isKinematic) i.Body.linearVelocity = i.Body.angularVelocity = Vector3.zero;
            i.transform.SetPositionAndRotation(pos, rot); i.Body.position = pos; i.Body.rotation = rot; i.WetSince = -1f; Net.Duo.WashUp(i.Number, pos, rot);
        }

        // ------------------------------------------------------------ the marks, on both PCs

        internal void Tick(float dt)
        {
            var m = sea.State.Bodies.Mark; if (shown < 0) { shown = m.Turn; return; }
            if (m.Turn != shown) { shown = m.Turn; End(); if (m.Who != Thief.None) { Lay(m); left = Lasts; } }
            if (marks != null && (left -= dt) <= 0f) End();
        }

        readonly List<Vector3> dark = new List<Vector3>(), pale = new List<Vector3>(); Transform on; bool raft; uint seed;
        float Any(uint n) => Hash.Unit(Hash.Mix(seed, n));

        void Lay(in ThiefMark m)
        {
            raft = m.From == m.To; if (raft && Raft.Current == null) return; seed = Hash.Mix(m.Turn + 5u, (uint)m.Who); on = raft ? Raft.Current.transform : sea.Island.transform; dark.Clear(); pale.Clear();
            var way = m.To - m.From; way.y = 0f; float far = way.magnitude, yaw = Mathf.Atan2(way.x, way.z); Vector2 f = new Vector2(m.From.x, m.From.z), d = far > 0.01f ? new Vector2(way.x, way.z) / far : Vector2.up, s = new Vector2(d.y, -d.x); uint n = 0;
            Vector2 On(float t, float aside) => f + d * t + s * (aside + 0.35f * Mathf.Sin(t * 0.7f) * Mathf.Clamp01(Mathf.Min(t, far - t)));
            void Steps(float every, float wide, float size, int toes) { for (float t = 0.5f; t < far - 0.3f; t += every) { float side = (n++ & 1) == 0 ? 1f : -1f; var at = On(t, side * wide); if (toes == 0) Blot(dark, at, yaw, size, size * 1.4f); else for (int k = 0; k < toes; k++) Blot(dark, at + (d * Mathf.Cos((k - (toes - 1) * 0.5f) * 0.6f) + s * Mathf.Sin((k - (toes - 1) * 0.5f) * 0.6f)) * size, yaw + (k - (toes - 1) * 0.5f) * 0.6f, size * 0.28f, size * 0.9f); } }
            void Strew(List<Vector3> into, Vector2 about, int count, float wide, float a, float b) { for (int k = 0; k < count; k++) { float r = Mathf.Sqrt(Any(500u + n)) * wide, w = Any(700u + n) * 6.28f; Blot(into, about + new Vector2(Mathf.Sin(w), Mathf.Cos(w)) * r, Any(900u + n) * 6.28f, a, b); n++; } }
            switch (m.Who)
            {
                case Thief.Tide: for (float t = 0f; t < far; t += 0.32f) { Blot(dark, On(t, 0f), yaw, 0.16f, 0.2f); if (Any(n++) < 0.3f) Blot(pale, On(t, (Any(n) - 0.5f) * 0.8f), Any(n + 50u) * 6f, 0.05f, 0.07f); } break;
                case Thief.Gulls: if (!raft) Strew(dark, f, 7, 0.6f, 0.02f, 0.06f); Strew(pale, f, 9, raft ? 0.45f : 0.9f, 0.03f, 0.11f); if (!raft) Steps(0.45f, 0.06f, 0.06f, 3); break;
                case Thief.Crabs: Steps(0.16f, 0.13f, 0.022f, 0); for (float t = 0f; t < far; t += 0.22f) Blot(dark, On(t, 0f), yaw, 0.03f, 0.13f); break;
                case Thief.Pig: Strew(dark, f, 16, 0.8f, 0.1f, 0.17f); Steps(0.42f, 0.11f, 0.05f, 2); Strew(pale, f, 5, 0.5f, 0.03f, 0.04f); break;
                case Thief.Monkey: Steps(0.5f, 0.12f, 0.06f, 4); Strew(dark, new Vector2(m.To.x, m.To.z), 9, 0.8f, 0.05f, 0.1f); break;
                case Thief.Rats: Steps(0.13f, 0.04f, 0.014f, 3); for (float t = 0.3f; t < far; t += 0.5f) Blot(pale, On(t, (Any(n++) - 0.5f) * 0.2f), 0f, 0.018f, 0.022f); break;
                case Thief.Rolled: for (float t = 0f; t < far; t += 0.2f) Blot(dark, On(t, 0f), yaw, 0.025f, 0.12f); break;
                case Thief.Wind: for (float t = 0f; t < far; t += 0.7f) Blot(dark, On(t, (Any(n++) - 0.5f) * 0.5f), yaw, 0.03f, 0.3f * (0.5f + Any(n))); break;
            }
            marks = new GameObject("marks"); marks.transform.SetParent(on, false); bool cave = m.Who == Thief.Rats || m.Who == Thief.Rolled;
            Sheet(dark, cave ? new Color(0.17f, 0.15f, 0.13f) : m.From.y < 1.35f && !raft ? new Color(0.58f, 0.47f, 0.31f) : new Color(0.22f, 0.16f, 0.1f)); Sheet(pale, m.Who == Thief.Gulls ? new Color(0.93f, 0.93f, 0.9f) : new Color(0.8f, 0.68f, 0.45f));
        }

        float High(float x, float z, float near) { if (raft) return 0.012f; var u = Shape.Under; if (u != null) { float floor = u.Floor(x, z); if (u.Holds(new Vector3(x, floor, z), 0.5f) && Mathf.Abs(floor - near) < Mathf.Abs(Shape.Height(x, z) - near)) return floor; } return Shape.Height(x, z); }

        /// One flat mark, six-cornered, pressed onto the ground. half as wide, half as long.
        void Blot(List<Vector3> into, Vector2 at, float yaw, float wide, float length)
        {
            Vector2 d = new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw)), s = new Vector2(d.y, -d.x); float near = sea.State.Bodies.Mark.From.y; Vector3 Corner(int k) { float a = k * Mathf.PI / 3f; var p = at + d * (Mathf.Cos(a) * length) + s * (Mathf.Sin(a) * wide); return new Vector3(p.x, High(p.x, p.y, near) + 0.014f, p.y); }
            for (int k = 1; k < 5; k++) { into.Add(Corner(0)); into.Add(Corner(k)); into.Add(Corner(k + 1)); }
        }

        void Sheet(List<Vector3> points, Color tint)
        {
            if (points.Count == 0) return; var mesh = new Mesh { name = "marks" }; var flat = new int[points.Count]; var up = new Vector3[points.Count]; for (int i = 0; i < flat.Length; i++) { flat[i] = i; up[i] = Vector3.up; }
            mesh.SetVertices(points); mesh.triangles = flat; mesh.normals = up; mesh.RecalculateBounds(); made.Add(mesh); var paint = Art.Paint(tint);
            var g = new GameObject("marks"); g.transform.SetParent(marks.transform, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = paint; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
