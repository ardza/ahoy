using System.Diagnostics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ahoy.AtSea
{
    /// <summary>"One up, one down" as it is seen: the cairns, the pale stones and the grass over them, and the chest. Goes by LegState alone, so it is the same on both PCs.</summary>
    sealed class LegMeadow
    {
        const float ChestYaw = 180f;
        const int Gone = 35, Lid = 70; // how far down the cairn is off, and the lid shows

        readonly LegSea sea; readonly LegCairns c; readonly Transform root; readonly GameObject[] shown = new GameObject[LegState.CairnCount], dish = new GameObject[LegState.CairnCount];
        readonly int[] was = new int[LegState.CairnCount]; GameObject chest; bool open, up; int next; float puff;
        static readonly Color Sand = new Color(0.86f, 0.74f, 0.54f, 0.55f);

        public LegMeadow(LegSea s)
        {
            sea = s; c = s.Plan.Cairns; root = new GameObject("Meadow").transform; root.SetParent(s.Island.transform, false);
            // The prompts from the start: a captain looks for them only when the scene has just changed.
            for (int i = 0; i < was.Length; i++)
            {
                int n = i; was[i] = -1;
                sea.Thing("Dig", () => c.Ready ? sea.Island.transform.TransformPoint(c.Cairns[n].At) + Vector3.up * 0.55f : Vector3.down * 1000f, 1.5f, p => up && Free(p) && sea.State.Cairns[n] < LegState.Dug, null).Hold(() => sea.Dig(n), () => sea.State.Cairns[n] / (float)LegState.Dug);
            }
        }

        /// Puts it up a little at a time; then follows the digging.
        public void Tick(Stopwatch clock, double ms, float dt)
        {
            if (!c.Ready) { c.Work(clock, ms); return; }
            if (!sea.Island.Solid) return;
            int cairns = c.Cairns.Length, stones = cairns + c.Stones.Count, all = stones + c.Grass.Count;
            for (; next < all; next++)
            {
                if (next < cairns)
                {
                    int n = next; shown[n] = Stand("isle_cairn", c.Cairns[n], new Vector3(0.7f, 0.7f, 0.6f), IslandShape.RockLow, true); var body = shown[n].AddComponent<CapsuleCollider>(); body.radius = 0.3f; body.height = 0.75f; body.center = new Vector3(0f, 0.37f, 0f);
                }
                else if (next < stones) Stand("isle_markstone", c.Stones[next - cairns], new Vector3(0.9f, 0.15f, 0.76f), new Color(0.85f, 0.79f, 0.66f), false);
                else Stand("isle_grass", c.Grass[next - stones], new Vector3(0.5f, 0.5f, 0.5f), IslandShape.GrassLow, false);
                if (clock.Elapsed.TotalMilliseconds >= ms) { next++; return; }
            }
            up = true;
            puff -= dt; for (int i = 0; i < was.Length; i++) if (was[i] != sea.State.Cairns[i]) Follow(i, was[i] < 0);
        }

        /// It takes both hands, and feet on the ground.
        static bool Free(IPlayer p) => !p.InWater && !LegSea.OnRaft && CaptainHands.Own != null && !CaptainHands.Own.TwoHanded;

        GameObject Stand(string name, in LegCairns.Thing t, Vector3 size, Color tint, bool shadow)
        {
            var go = Art.Spawn(name, root, size, tint, new Vector3(0f, size.y * 0.5f, 0f)); go.transform.localPosition = t.At; go.transform.localScale = Vector3.one * t.Scale;
            // Flat things lie with the ground, the rest stand up in it.
            go.transform.localRotation = (shadow ? Quaternion.identity : Quaternion.FromToRotation(Vector3.up, sea.Plan.Shape.Normal(t.At.x, t.At.z))) * Quaternion.Euler(0f, t.Yaw, 0f);
            if (!shadow) foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        /// first: it was like that before anybody here saw it, so without a sound.
        void Follow(int i, bool first)
        {
            int n = sea.State.Cairns[i]; was[i] = n; if (n <= 0) return;
            var t = c.Cairns[i]; var at = sea.Island.transform.TransformPoint(t.At); bool right = i == c.Right;
            if (!first && puff <= 0f) { puff = 0.42f; Sfx.PlayAt("step_wet", at, 0.8f); Fx.Puff(at + Vector3.up * 0.15f, 0.5f, Sand); }
            if (n < Gone)
            {
                // It leans and sinks as the sand goes from under it.
                float k = n / (float)Gone; if (shown[i] != null) shown[i].transform.localRotation = Quaternion.Euler(9f * k, t.Yaw, 7f * k); if (shown[i] != null) shown[i].transform.localPosition = t.At + Vector3.down * (0.22f * k);
                return;
            }
            if (shown[i] != null) { Object.Destroy(shown[i]); shown[i] = null; if (!first) Sfx.PlayAt("drop", at, 0.7f); }
            if (dish[i] == null) dish[i] = Stand("isle_cairn_dug", t, new Vector3(1.3f, 0.1f, 1.3f), IslandShape.WetSand, false);
            dish[i].transform.localScale = Vector3.one * (t.Scale * Mathf.Lerp(0.55f, 1f, (n - Gone) / (float)(LegState.Dug - Gone)));
            if (!right || n < Lid || open) return;
            bool now = n >= LegState.Dug;
            if (chest == null || now)
            {
                if (chest != null) Object.Destroy(chest); open = now;
                chest = Stand(now ? "isle_chest_open" : "isle_chest", new LegCairns.Thing { At = t.At, Yaw = ChestYaw, Scale = 1f }, new Vector3(0.64f, 0.35f, 0.42f), new Color(0.5f, 0.33f, 0.2f), false);
                if (now) { var floor = chest.AddComponent<BoxCollider>(); floor.center = new Vector3(0f, 0.035f, 0f); floor.size = new Vector3(0.56f, 0.07f, 0.34f); if (!first) { Sfx.PlayAt("wood_creak", at, 0.9f); Fx.Puff(at + Vector3.up * 0.3f, 0.7f, Sand); } }
            }
            // Out of the sand as they get to it.
            chest.transform.localPosition = t.At + Vector3.up * (now ? 0f : Mathf.Lerp(-0.3f, -0.02f, (n - Lid) / (float)(LegState.Dug - Lid)));
        }

        /// Where what was in the chest lies, and how.
        public void InChest(ItemDef d, out Vector3 pos, out Quaternion rot)
        {
            var t = c.Cairns[c.Right]; var up = sea.Plan.Shape.Normal(t.At.x, t.At.z); var turn = Quaternion.FromToRotation(Vector3.up, up);
            ItemSpawner.Lie(d, sea.Island.transform.TransformPoint(t.At + turn * new Vector3(0f, 0.07f, 0f)), sea.Island.transform.TransformDirection(up), sea.Island.transform.eulerAngles.y + ChestYaw + (d.Bounds.z > d.Bounds.x ? 90f : 0f), out pos, out rot);
        }
        public bool Open => open;
    }
}
