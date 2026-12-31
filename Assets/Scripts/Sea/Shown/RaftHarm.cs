using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>
    /// How worn the raft is and what she has been mended with, seen: rope that frays and lies parted, water that wells up between the logs, boards, tar, cloth and the pillow.
    /// All from the state, so both PCs see the same. raft_mend.fbx holds one of each piece, made around its own middle with y = 0 at the deck; without it there are plain shapes.
    /// The bitten and cracked logs themselves are RaftMarks.
    /// </summary>
    sealed class RaftHarm
    {
        static readonly Color Hemp = new Color(0.70f, 0.58f, 0.40f), Pale = new Color(0.86f, 0.76f, 0.56f), Wood = new Color(0.62f, 0.45f, 0.28f), Pitch = new Color(0.08f, 0.07f, 0.06f), Canvas = new Color(0.80f, 0.73f, 0.58f), Wet = new Color(0.16f, 0.30f, 0.33f);
        readonly LegSea sea; GameObject file; bool began; RaftState was; float creak, clock; Raft of;
        readonly GameObject[] lash = new GameObject[RaftState.Lashes], knot = new GameObject[RaftState.Lashes], board = new GameObject[RaftWear.Places], plug = new GameObject[RaftState.Leaks], pool = new GameObject[RaftState.Leaks]; readonly float[] wells = new float[RaftState.Leaks], wide = new float[RaftState.Leaks];

        internal RaftHarm(LegSea s) { sea = s; }
        internal void End()
        {
            Clear(lash); Clear(knot); Clear(board); Clear(plug); Clear(pool); if (file != null) Object.Destroy(file); file = null; began = false; was = default; if (of != null) { of.Lists = default; of.Lies = null; } of = null;
        }
        static void Clear(GameObject[] all) { for (int i = 0; i < all.Length; i++) { if (all[i] != null) Object.Destroy(all[i]); all[i] = null; } }

        internal void Tick(in RaftState s, in RaftWear wear, float dt)
        {
            var raft = Raft.Current; if (raft == null || s.Wrecks == 0) return; if (of != raft) { if (of != null) End(); of = raft; }
            clock += dt; var t = raft.transform; if (file == null && Art.Has("raft_mend")) { file = Art.Spawn("raft_mend", t, Vector3.one, Wood); file.SetActive(false); }
            for (int i = 0; i < RaftState.Lashes; i++)
            {
                var p = RaftState.LashAt(i); var now = s.Lashing(i);
                if (now != was.Lashing(i)) { Set(ref lash[i], t, now == LashStage.Frayed ? "frayed" : now == LashStage.Parted ? "parted" : null, p, 0f, new Vector3(0.36f, 0.05f, 0.16f), Pale); if (began && now > was.Lashing(i)) { var at = t.TransformPoint(new Vector3(p.x, 0f, p.y)); Sfx.PlayAt("wood_creak", at, now == LashStage.Parted ? 1f : 0.6f); if (now == LashStage.Parted) Jolt(at, 0.15f); } }
                if (s.Knot(i) != was.Knot(i)) Set(ref knot[i], t, s.Knot(i) == Patched.No ? null : s.Knot(i) == Patched.Well ? "knot_well" : "knot_rough", p, 0f, new Vector3(0.40f, 0.09f, 0.22f), Hemp);
                // New rope that has gone again is what is frayed now: the piece lies over it.
            }
            for (int i = 0; i < RaftWear.Places; i++)
                if (s.Board(i) != was.Board(i))
                {
                    int edge = i / RaftWear.Along; var p = RaftState.LogAt(i) - SharkRules.Out(edge) * 0.20f; bool well = s.Board(i) == Patched.Well;
                    Set(ref board[i], t, s.Board(i) == Patched.No ? null : well ? "board_well" : "board_rough", p, edge * 90f, well ? new Vector3(0.78f, 0.05f, 0.40f) : new Vector3(0.80f, 0.12f, 0.30f), Wood);
                    if (began && s.Board(i) == Patched.No) Sfx.PlayAt("wood_crack", t.TransformPoint(new Vector3(p.x, 0f, p.y)), 0.8f);
                }
            for (int i = 0; i < RaftState.Leaks; i++)
            {
                var p = RaftState.LeakAt(i); var q = s.In(i);
                if (q != was.In(i)) { Set(ref plug[i], t, q == Plug.None ? null : q == Plug.Pillow ? "pillow" : q == Plug.Well ? "plug_well" : "plug_rough", p, 0f, new Vector3(0.40f, 0.05f, 0.24f), q == Plug.Well ? Canvas : Pitch); if (began && q == Plug.Pillow) Pip(); }
                Leak(s, i, t, p, dt);
            }
            if (began && s.Knocks != was.Knocks) { var p = RaftState.LogAt(s.KnockAt); var at = t.TransformPoint(new Vector3(p.x, 0f, p.y)); Sfx.PlayAt("wood_crack", at, 0.9f); Fx.Debris(at, 0.5f); raft.Knock(-p.normalized, 0.6f); Jolt(at, 0.3f); }
            if (began && s.Mends != was.Mends) { var kind = (HurtKind)(s.MendAt >> 4); int n = s.MendAt & 15; var at = kind == HurtKind.Tired ? t.TransformPoint(Mid(n)) : Patch.World(kind, n); if (kind == HurtKind.Tired) Sfx.PlayAt("land_raft", at, 0.7f); Sfx.PlayAt("lift", at, 0.7f); Fx.Puff(at, 0.2f); }
            // Loose, she works and groans with every swell.
            float bad = s.Bad(wear); if (bad > 0.05f && !sea.State.Aground && (creak -= dt * (0.3f + bad)) < 0f) { creak = 3f + 3f * Random.value; Sfx.PlayAt("wood_creak", t.TransformPoint(new Vector3(Random.value * 2f - 1f, 0f, Random.value * 2f - 1f)), 0.25f + 0.4f * bad); }
            was = s; began = true;
        }

        Vector3 Mid(int key) { var f = sea.State.Frame; for (int i = 0; i < f.Timbers; i++) if (f.Key(i) == key) { var p = f.LogMid(i); return new Vector3(p.x, 0.1f, p.y); } return Vector3.zero; }
        static void Jolt(Vector3 at, float hard) { if (!LegSea.OnRaft) return; Links.Shake(hard, at); Controls.Rumble(hard, hard, 0.2f); }

        /// Between the logs it is dark and wet; then a pool stands there, and at last it bubbles up. The pool grows with what she has taken in, wherever it came from.
        void Leak(in RaftState s, int i, Transform t, Vector2 p, float dt)
        {
            var open = s.Open(i); float to = open == LeakStage.Runs ? 0.34f : open == LeakStage.Weeps ? 0.16f : 0f; if (s.Water > 0.08f && s.Leaking(i) != LeakStage.Dry) to += 0.35f * Mathf.Min(s.Water, 0.6f);
            wide[i] = began ? Mathf.MoveTowards(wide[i], to, dt * 0.05f) : to; bool on = wide[i] > 0.01f; if (on && pool[i] == null) pool[i] = RigShow.Disc(t, 1f, Wet); if (pool[i] == null) return; if (pool[i].activeSelf != on) pool[i].SetActive(on); if (!on) return;
            float up = open == LeakStage.Runs ? 0.008f * Mathf.Sin(clock * 5f + i) : 0f; pool[i].transform.localPosition = new Vector3(p.x, -0.030f + 0.05f * s.Water + up, p.y); pool[i].transform.localScale = new Vector3(wide[i] * 1.5f, 1f, wide[i]);
            if (open == LeakStage.Dry || sea.State.Aground || (wells[i] -= dt) > 0f) return; bool runs = open == LeakStage.Runs; wells[i] = runs ? 0.45f + 0.35f * Random.value : 2.2f + 1.5f * Random.value;
            var at = t.TransformPoint(new Vector3(p.x, 0f, p.y)); if (runs) Fx.Splash(at, 0.18f); Fx.Bubbles(at, runs ? 5 : 2); Sfx.PlayAt("drip_pool", at, runs ? 0.7f : 0.45f);
        }

        /// It was his, and he has had it since he was small.
        static void Pip() { if (LegSea.Current != null && Patch.Helps(LegSea.Current, "pip")) CrewRig.Current.Feels("pip", CrewAct.GiveUp, 3.2f); }

        void Set(ref GameObject g, Transform t, string piece, Vector2 at, float yaw, Vector3 plain, Color tint)
        {
            if (g != null) { g.SetActive(false); Object.Destroy(g); g = null; } if (piece == null) return; Transform found = null; if (file != null) foreach (Transform c in file.GetComponentsInChildren<Transform>(true)) if (c.name == piece) found = c;
            if (piece == "pillow") { g = Art.Spawn("item_pillow", t, plain, Canvas); g.transform.localScale = new Vector3(0.8f, 0.6f, 0.8f); }
            else if (found != null) { g = Object.Instantiate(found.gameObject, t, false); g.SetActive(true); } else g = Art.Spawn("raft_mend_plain", t, plain, tint);
            g.name = piece; g.transform.localPosition = new Vector3(at.x, piece == "pillow" ? -0.03f : 0f, at.y); g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * (found != null ? found.localRotation : Quaternion.identity);
        }
    }
}
