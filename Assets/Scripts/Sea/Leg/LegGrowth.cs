using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>
    /// Vines and undergrowth across a gap. Each stroke of the cutlass takes a third of it, and then the way is open for good. How many strokes
    /// it still takes is the spot's byte, which both PCs have, so it falls on both and stays down.
    /// </summary>
    sealed class LegGrowth
    {
        static readonly Color Green = new Color(0.45f, 0.62f, 0.2f);
        /// Which strip goes first: left, right, and the middle last.
        static readonly string[] Strips = { "strip_a", "strip_c", "strip_b" }; static readonly float[] Aside = { -1.05f, 1.05f, 0f };
        const float Falls = 0.45f, GiveUp = 2.5f, Reach = 1.75f;

        readonly LegSea sea; readonly int spot; readonly Vector3 at; readonly Quaternion turn;
        GameObject whole, rest; Collider wall; readonly Transform[] strips = new Transform[Strips.Length]; readonly Quaternion[] stood = new Quaternion[Strips.Length]; readonly Vector3[] size = new Vector3[Strips.Length]; readonly float[] fell = { -1f, -1f, -1f };
        /// Strokes of this captain's that the host hasn't told of yet, and how long since the last.
        int ahead, was = LegPlan.CutStrokes, shown = LegPlan.CutStrokes; float since;

        public LegGrowth(LegSea s, int n)
        {
            sea = s; spot = n; int i = s.Plan.Spots[n]; at = s.Plan.Shape.Spots[i].At; turn = Quaternion.Euler(0f, s.Plan.Shape.Through(i), 0f); was = s.State.Spots[n];
        }

        int Left => Mathf.Max(0, sea.State.Spots[spot] - ahead);

        /// A blow by this captain, from here, that way. True if it cut something.
        public bool Cut(Vector3 from, Vector3 faces)
        {
            if (whole == null || Left <= 0) return false;
            var l = whole.transform.InverseTransformPoint(from); var f = whole.transform.InverseTransformDirection(faces); float deep = Mathf.Abs(l.z);
            if (Mathf.Abs(l.y) > 1.8f || Mathf.Abs(l.x) > IslandShape.GrowthHalf.x + 0.3f || deep > IslandShape.GrowthHalf.z + Reach || f.z * -Mathf.Sign(l.z) < 0.35f && deep > 0.4f) return false;
            ahead++; since = 0f; sea.Ask(LegDeed.Spot, spot); return true;
        }

        public void Tick(float dt)
        {
            if (whole == null) { if (!sea.Island.Solid) return; Stand(); }
            int now = sea.State.Spots[spot];
            // Told of it: the stroke isn't ahead any more. Never told: it was never given.
            if (now < was) ahead = Mathf.Max(0, ahead - (was - now)); was = now;
            if (ahead > 0 && (since += dt) > GiveUp) ahead = 0;
            while (shown > Left) Fall(--shown);
            for (int i = 0; i < fell.Length; i++)
            {
                if (fell[i] < 0f || fell[i] >= Falls) continue;
                fell[i] += dt; float k = Mathf.Clamp01(fell[i] / Falls); var s = strips[i]; if (s == null) continue;
                if (k >= 1f) { s.gameObject.SetActive(false); continue; }
                // Its foot is where the whole has its middle, on the ground.
                s.localScale = size[i] * (1f - 0.6f * k * k); s.localRotation = Quaternion.Euler(38f * k * k, 0f, Mathf.Sign(Aside[i]) * -7f * k) * stood[i];
            }
        }

        void Stand()
        {
            var half = IslandShape.GrowthHalf; var isle = sea.Island.transform; shown = LegPlan.CutStrokes;
            whole = new GameObject("Growth"); whole.transform.SetParent(isle, false); whole.transform.localPosition = at; whole.transform.localRotation = turn;
            var box = whole.AddComponent<BoxCollider>(); box.center = new Vector3(0f, half.y, 0f); box.size = half * 2f; wall = box;
            var look = Art.Spawn("isle_curtain", whole.transform, half * 2f, Green, new Vector3(0f, half.y, 0f)).transform;
            foreach (var t in look.GetComponentsInChildren<Transform>(true)) for (int i = 0; i < Strips.Length; i++) if (t.name.StartsWith(Strips[i], System.StringComparison.Ordinal)) { strips[i] = t; stood[i] = t.localRotation; size[i] = t.localScale; }
            for (int i = Left; i < LegPlan.CutStrokes; i++) { int n = LegPlan.CutStrokes - 1 - i; if (strips[n] != null) strips[n].gameObject.SetActive(false); fell[n] = Falls; }
            shown = Left; if (shown == 0) Open();
        }

        /// One strip comes down, on both PCs. left: how many still stand.
        void Fall(int left)
        {
            int n = LegPlan.CutStrokes - 1 - left; fell[n] = 0f; var to = whole.transform.TransformPoint(new Vector3(Aside[n], 1.3f, 0f));
            Fx.Debris(to, 0.7f, Green); Fx.Debris(to + Vector3.down * 0.5f, 0.45f, new Color(0.7f, 0.74f, 0.3f)); Fx.Puff(to, 0.6f, new Color(0.45f, 0.6f, 0.25f, 0.45f));
            Sfx.PlayAt("vine_cut", to, 0.9f); sea.Making?.Fallen(sea.Island.transform.InverseTransformPoint(whole.transform.TransformPoint(new Vector3(Aside[n] * 0.6f, 0.1f, n == 2 ? 0f : 0.7f)))); if (left == 0) { Sfx.PlayAt("vine_fall", to, 0.9f); Open(); }
        }

        void Open()
        {
            wall.enabled = false; if (rest != null || !Art.Has("isle_curtain_cut")) return;
            rest = Art.Spawn("isle_curtain_cut", whole.transform, Vector3.one, Green);
        }
    }
}
