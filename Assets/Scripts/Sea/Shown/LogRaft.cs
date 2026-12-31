using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>
    /// A raft of driftwood, seen: every log where it was laid, rope over each joint once it is tied, and what has been broken off since. All from RaftFrame, so both PCs see the same.
    /// The logs are the driftwood the captains carried there, with its stubs off (raft_log.fbx, in the driftwood's own pictures), the rope is a piece of raft_mend.fbx.
    /// </summary>
    sealed class LogRaft
    {
        static readonly Color Hemp = new Color(0.70f, 0.58f, 0.40f), Split = new Color(0.16f, 0.10f, 0.07f);
        const float High = 0.40f, Sunk = 0.02f, Thick = 0.245f;
        readonly LegSea sea; readonly GameObject[] logs = new GameObject[RaftFrame.Most], ties = new GameObject[(RaftFrame.Most - 1) * RaftFrame.Ends], splits = new GameObject[RaftFrame.Most];
        GameObject file; Material wood; Transform on; RaftFrame was; uint worn; bool began;

        internal LogRaft(LegSea s) { sea = s; }
        readonly RaftAge age = new RaftAge(); int bites;
        internal void End() { age.End(); Down(); }
        void Down() { Clear(logs); Clear(ties); Clear(splits); if (file != null) Object.Destroy(file); file = null; on = null; was = default; worn = 0u; }
        static void Clear(GameObject[] all) { for (int i = 0; i < all.Length; i++) { if (all[i] != null) { all[i].SetActive(false); Object.Destroy(all[i]); } all[i] = null; } }

        /// bitten: how often other pieces have come in at the edge of the ship's raft.
        internal void Tick(in RaftFrame f, in RaftWear wear, in RaftState hold, int bitten) { bool again = Lay(f, wear, hold) || bitten != bites; bites = bitten; age.Show(f, hold, logs, again); }
        bool Lay(in RaftFrame f, in RaftWear wear, in RaftState hold)
        {
            var raft = Raft.Current; uint bits = 0u; if (f.Sort == RaftSort.Logs) for (int i = 0; i < RaftWear.Places; i++) if (hold.Weak(wear, i) >= WearStage.Cracked) bits |= (uint)hold.Weak(wear, i) << i * 2;
            if (began && f.Data == was.Data && f.Tied == was.Tied && bits == worn) { Whole(f, hold); return false; }
            var old = was; uint before = worn; Down(); was = f; worn = bits; bool heard = began; began = true; if (f.Sort != RaftSort.Logs || raft == null) return true; on = raft.transform;
            for (int i = 0; i < f.Logs; i++)
            {
                // What the places nearest to it have come to: broken at one end, it is that much shorter there.
                float bow = 0.5f, stern = -0.5f; bool split = false;
                for (int k = 0; k < RaftWear.Places; k++)
                {
                    var s = (WearStage)(bits >> k * 2 & 3); if (s < WearStage.Cracked) continue; var p = RaftState.LogAt(k); if (Mathf.Clamp(Mathf.RoundToInt(p.x / RaftNow.LogWide + (f.Logs - 1) * 0.5f), 0, f.Logs - 1) != i) continue;
                    if (s == WearStage.Cracked) split = true; else if (p.y >= 0f) bow = 0.12f; else stern = -0.12f;
                }
                int which = f.Which(i); var g = new GameObject("log " + which); g.transform.SetParent(on, false); logs[i] = g; float mid = (bow + stern) * 0.5f, part = bow - stern;
                g.transform.localPosition = new Vector3(f.LogAt(i), Sunk - High, mid * RaftNow.LogLong + 0.05f * ((which * 5 & 7) - 3.5f) / 3.5f); g.transform.localRotation = Quaternion.Euler(0f, which % 2 == 0 ? 90f : -90f, 0f) * Quaternion.Euler((which * 3 % 7 - 3) * 6f, 0f, 0f); g.transform.localPosition = new Vector3(f.LogAt(i), Sunk - Thick, g.transform.localPosition.z); g.transform.localScale = new Vector3(part, 1f, 1f);
                Log(g.transform);
                if (split) { splits[i] = Art.Spawn("raft_wear_plain", on, new Vector3(0.05f, 0.03f, 0.7f), Split); splits[i].transform.localPosition = new Vector3(f.LogAt(i) + 0.06f, 0.012f, 0.1f); splits[i].transform.localRotation = Quaternion.Euler(0f, 7f, 0f); }
            }
            for (int j = 0; j < f.Logs - 1; j++) for (int e = 0; e < RaftFrame.Ends; e++) if (f.IsTied(j, e)) ties[j * RaftFrame.Ends + e] = Tie(f.KnotAt(j, e), (f.Which(j) + e) % 2 == 0);
            Whole(f, hold); if (!heard || old.Sort != RaftSort.Logs && f.Logs != 1) return true;
            if (f.Logs > old.Logs) { Sfx.PlayAt("land_raft", on.position, 0.7f); Fx.Puff(on.position, 0.3f); } else if (f.Tied != old.Tied) Sfx.PlayAt("lift", on.position, 0.7f); if ((bits & ~before) != 0) Sfx.PlayAt("wood_crack", on.position, 1f); return true;
        }

        /// Where one has frayed or been tied again, RaftHarm shows it instead.
        void Whole(in RaftFrame f, in RaftState hold)
        {
            if (f.Sort != RaftSort.Logs || !f.Floats) return;
            for (int i = 0; i < RaftState.Lashes; i++)
            {
                if (!RaftState.HasLash(i)) continue; var at = RaftState.LashAt(i); bool whole = hold.Lashing(i) == LashStage.Sound && hold.Knot(i) == Patched.No;
                for (int k = 0; k < (f.Logs - 1) * RaftFrame.Ends; k++) if (ties[k] != null && (f.KnotAt(k / RaftFrame.Ends, k % RaftFrame.Ends) - at).sqrMagnitude < 1e-4f && ties[k].activeSelf != whole) ties[k].SetActive(whole);
            }
        }

        /// Its middle at the middle of g, so that it can be rolled a little: no two lie the same way up.
        void Log(Transform g)
        {
            if (!Art.Has("raft_log")) { Art.Spawn("isle_driftwood", g, ItemCatalog.Log.Bounds, ItemCatalog.Log.Tint, new Vector3(0f, Thick - High * 0.5f, 0f)); return; }
            if (wood == null) { var like = Art.Spawn("isle_driftwood", g, ItemCatalog.Log.Bounds, ItemCatalog.Log.Tint); wood = like.GetComponentInChildren<Renderer>().sharedMaterial; like.SetActive(false); Object.Destroy(like); }
            var l = Art.Spawn("raft_log", g, ItemCatalog.Log.Bounds, ItemCatalog.Log.Tint); l.transform.localPosition += Vector3.up * Thick; foreach (var r in l.GetComponentsInChildren<Renderer>()) r.sharedMaterial = wood;
        }

        GameObject Tie(Vector2 at, bool turned)
        {
            if (file == null && Art.Has("raft_mend")) { file = Art.Spawn("raft_mend", on, Vector3.one, Hemp); file.SetActive(false); }
            Transform found = null; if (file != null) foreach (var c in file.GetComponentsInChildren<Transform>(true)) if (c.name == "tie") found = c;
            GameObject g; if (found != null) { g = Object.Instantiate(found.gameObject, on, false); g.SetActive(true); } else g = Art.Spawn("raft_mend_plain", on, new Vector3(0.56f, 0.07f, 0.16f), Hemp);
            g.name = "tie"; g.transform.localPosition = new Vector3(at.x, 0f, at.y); g.transform.localRotation = Quaternion.Euler(0f, turned ? 180f : 0f, 0f) * (found != null ? found.localRotation : Quaternion.identity); return g;
        }
    }
}
