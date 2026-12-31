using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>
    /// What the shark's teeth have left on the raft, seen. raft_wear.fbx holds a piece for every place and stage (raft_wear_crack_7), cut out of the raft itself and lying
    /// where it belongs; it stands in for that bit of the edge (raft_edge_7 in raft.fbx). Until the file is there a plain shape lies on top. Every PC goes by LegState.Wear alone.
    /// </summary>
    sealed class RaftMarks
    {
        const string File = "raft_wear", Edge = "raft_edge_";
        static readonly string[] Stages = { null, "raft_wear_scratch_", "raft_wear_crack_", "raft_wear_chunk_" };
        static readonly Color Bare = new Color(0.72f, 0.56f, 0.38f), Split = new Color(0.16f, 0.1f, 0.07f), Hole = new Color(0.05f, 0.05f, 0.05f);

        readonly GameObject[] edges = new GameObject[RaftWear.Places], plain = new GameObject[RaftWear.Places]; readonly GameObject[,] pieces = new GameObject[RaftWear.Places, 4];
        GameObject file; uint shown; bool began; Raft of;

        /// Goes up when the bitten pieces have come in.
        internal int Brought { get; private set; }
        internal void Show(RaftWear wear)
        {
            var raft = Raft.Current; if (raft == null) return; if (raft != of) { End(); of = raft; }
            if (began && wear.Bits == shown) return;
            if (wear.Bits != 0 && file == null) Bring(raft.transform);
            var was = RaftWear.From(shown);
            for (int i = 0; i < RaftWear.Places; i++)
            {
                if (wear[i] == was[i]) continue; var old = pieces[i, (int)was[i]]; var now = pieces[i, (int)wear[i]];
                if (old != null) old.SetActive(false); if (plain[i] != null) { Object.Destroy(plain[i]); plain[i] = null; }
                if (now != null) now.SetActive(true); else if (wear[i] != WearStage.None) plain[i] = Lay(raft.transform, i, wear[i]);
                if (edges[i] != null) edges[i].SetActive(now == null);
                // What was there when they came aboard makes no sound.
                var at = SharkRules.Spot(i / RaftWear.Along, i % RaftWear.Along); if (began && wear[i] > was[i] && wear[i] > WearStage.Scratched) Sfx.PlayAt("wood_crack", raft.transform.TransformPoint(new Vector3(at.x, 0f, at.y)), 1f);
            }
            shown = wear.Bits; began = true;
        }

        /// The raft is whole again: a new game begins with a sound one.
        internal void End()
        {
            for (int i = 0; i < RaftWear.Places; i++) { if (plain[i] != null) Object.Destroy(plain[i]); if (edges[i] != null) edges[i].SetActive(true); plain[i] = edges[i] = null; for (int s = 0; s < 4; s++) pieces[i, s] = null; }
            if (file != null) Object.Destroy(file); file = null; shown = 0; began = false; of = null;
        }

        void Bring(Transform raft)
        {
            if (Resources.Load<GameObject>("Models/" + File) == null) return;
            var all = new List<Transform>(); raft.GetComponentsInChildren(true, all); Material wood = null;
            foreach (var t in all) if (Number(t.name, Edge, out int n)) { edges[n] = t.gameObject; if (wood == null && t.TryGetComponent(out Renderer r)) wood = r.sharedMaterial; }
            Brought++; file = Art.Spawn(File, raft, Vector3.one, Bare); all.Clear(); file.GetComponentsInChildren(true, all);
            foreach (var t in all)
            {
                for (int s = 1; s < 4; s++) if (Number(t.name, Stages[s], out int n)) { pieces[n, s] = t.gameObject; t.gameObject.SetActive(false); }
                // The raft's own wood, not a second copy of its pictures. The other slot is the bare inside.
                if (wood == null || !t.TryGetComponent(out Renderer r)) continue;
                var m = r.sharedMaterials; for (int i = 0; i < m.Length; i++) if (m[i] != null && m[i].name.StartsWith("raft", System.StringComparison.Ordinal)) m[i] = wood; r.sharedMaterials = m;
            }
        }

        static bool Number(string name, string start, out int n) { n = -1; return name.StartsWith(start, System.StringComparison.Ordinal) && int.TryParse(name.Substring(start.Length), out n) && n >= 0 && n < RaftWear.Places; }

        /// A plain shape on the outer edge, just proud of the wood.
        static GameObject Lay(Transform raft, int place, WearStage s)
        {
            int edge = place / RaftWear.Along; var at = SharkRules.Spot(edge, place % RaftWear.Along); var size = s == WearStage.Scratched ? new Vector3(0.4f, 0.1f, 0.24f) : s == WearStage.Cracked ? new Vector3(0.55f, 0.16f, 0.32f) : new Vector3(0.68f, 0.24f, 0.42f);
            var g = Art.Spawn("raft_wear_plain", raft, size, s == WearStage.Scratched ? Bare : s == WearStage.Cracked ? Split : Hole, new Vector3(0f, 0.012f - size.y * 0.5f, 0.012f - size.z * 0.5f));
            g.transform.localPosition = new Vector3(at.x, 0f, at.y); g.transform.localRotation = Quaternion.Euler(0f, edge * 90f, 0f); return g;
        }
    }
}
