using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>
    /// How old each log of the raft is, seen: grey, then dark with the water it has drunk, at last soft and grown over with moss. A log that has been changed looks as it did when she was new.
    /// All from RaftState.Old, so both PCs see the same. raft_age.fbx holds a thin skin for each log of the ship's raft and the moss for all of them; the pieces that can
    /// be bitten off her edge, and driftwood, are darkened themselves.
    /// </summary>
    sealed class RaftAge
    {
        static readonly Color[] Tints = { Color.white, new Color(0.88f, 0.88f, 0.87f), new Color(0.65f, 0.63f, 0.58f), new Color(0.53f, 0.56f, 0.45f) };
        static readonly int Base = Shader.PropertyToID("_BaseColor"); static readonly Color Green = new Color(0.27f, 0.35f, 0.14f);
        readonly GameObject[] skins = new GameObject[RaftFrame.ShipLogs], moss = new GameObject[RaftFrame.ShipLogs]; readonly List<Renderer>[] edges = new List<Renderer>[RaftWear.Places];
        readonly List<Renderer> all = new List<Renderer>(); MaterialPropertyBlock block; GameObject file; Raft of; RaftFrame made; ushort was; bool began;

        internal void End()
        {
            for (int i = 0; i < skins.Length; i++) { Tint(skins[i], Color.white); if (moss[i] != null) Object.Destroy(moss[i]); skins[i] = moss[i] = null; }
            for (int i = 0; i < edges.Length; i++) { if (edges[i] != null) foreach (var r in edges[i]) Tint(r, Color.white); edges[i] = null; }
            if (file != null) Object.Destroy(file); file = null; of = null; made = default; was = 0; began = false;
        }

        /// logs: the driftwood, for a raft of that; again: it has just been laid out anew.
        internal void Show(in RaftFrame f, in RaftState s, GameObject[] logs, bool again)
        {
            var raft = Raft.Current; if (raft == null || !f.Any) { if (of != null) End(); return; } if (raft != of || f.Data != made.Data || again) { End(); of = raft; made = f; }
            if (began && s.Old == was || !began && s.Old == 0) return;
            if (!began) { if (f.Sort == RaftSort.Ship) Bring(raft.transform); else File(raft.transform); }
            began = true; was = s.Old;
            for (int i = 0; i < f.Timbers; i++)
            {
                var a = s.Age(f.Key(i)); if (f.Sort == RaftSort.Logs) Tint(logs[i], Tints[(int)a]);
                else if (skins[i] != null) { skins[i].SetActive(a != LogAge.Fresh); Tint(skins[i], Tints[(int)a]); }
                bool green = a == LogAge.Mossy; if (green && moss[i] == null) moss[i] = Grow(raft.transform, f, i); if (moss[i] != null && moss[i].activeSelf != green) moss[i].SetActive(green);
            }
            if (f.Sort != RaftSort.Ship) return;
            for (int p = 0; p < RaftWear.Places; p++)
            {
                if (edges[p] == null) continue; var c = Color.black; int n = 0; for (int i = 0; i < f.Timbers; i++) if (f.Holds(i, p)) { c += Tints[(int)s.Age(i)]; n++; }
                if (n > 0) c *= 1f / n; c.a = 1f; foreach (var r in edges[p]) Tint(r, c);
            }
        }

        void Tint(GameObject g, Color c) { if (g == null) return; g.GetComponentsInChildren(true, all); foreach (var r in all) Tint(r, c); }
        void Tint(Renderer r, Color c)
        {
            if (r == null) return; if (c == Color.white) { r.SetPropertyBlock(null); return; } block ??= new MaterialPropertyBlock(); var m = r.sharedMaterial; block.SetColor(Base, (m != null && m.HasProperty(Base) ? m.GetColor(Base) : Color.white) * c); r.SetPropertyBlock(block);
        }

        void File(Transform raft) { if (file != null || !Art.Has("raft_age")) return; file = Art.Spawn("raft_age", raft, Vector3.one, Green); foreach (Transform t in file.GetComponentsInChildren<Transform>(true)) if (t.gameObject != file && t.name.StartsWith("moss", System.StringComparison.Ordinal)) t.gameObject.SetActive(false); }

        /// The pieces at the edge, sound or bitten, and the skins over the rest.
        void Bring(Transform raft)
        {
            File(raft); Material wood = null;
            foreach (var r in raft.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.name; int cut = n.LastIndexOf('_'); if (!int.TryParse(n.Substring(cut + 1), out int k) || k < 0) continue;
                if (k < RaftWear.Places && (n.StartsWith("raft_edge_", System.StringComparison.Ordinal) || n.StartsWith("raft_wear_", System.StringComparison.Ordinal))) { (edges[k] ??= new List<Renderer>()).Add(r); if (wood == null && n.StartsWith("raft_edge_", System.StringComparison.Ordinal)) wood = r.sharedMaterial; }
                else if (k < RaftFrame.ShipLogs && n.StartsWith("skin_", System.StringComparison.Ordinal)) { skins[k] = r.gameObject; r.gameObject.SetActive(false); }
            }
            if (wood != null) foreach (var s in skins) if (s != null) s.GetComponent<Renderer>().sharedMaterial = wood;
        }

        GameObject Grow(Transform raft, in RaftFrame f, int i)
        {
            string name = f.Sort == RaftSort.Ship ? "moss_" + i : "moss_log"; Transform found = null; if (file != null) foreach (var t in file.GetComponentsInChildren<Transform>(true)) if (t.name == name) found = t;
            var at = f.LogMid(i); if (found == null) { var g = Art.Spawn("raft_moss_plain", raft, f.Sort == RaftSort.Ship ? new Vector3(1.6f, 0.03f, 0.16f) : new Vector3(0.16f, 0.03f, 1.0f), Green); g.transform.localPosition = new Vector3(at.x, 0f, at.y); return g; }
            var m = Object.Instantiate(found.gameObject, raft, false); m.name = name; if (f.Sort == RaftSort.Logs) { m.transform.localPosition = new Vector3(at.x, 0.015f, at.y); if (f.Which(i) % 2 != 0) m.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * m.transform.localRotation; } return m;
        }
    }
}
