using UnityEngine;

namespace Ahoy.AtSea
{
    /// A patch of tarred cloth on the raft's worst places. What damage is and how it is mended: RaftWear.
    static class Patch
    {
        const float Reach = 1.5f; const int Places = 2;

        static int Worst(LegSea sea, Vector3 at)
        {
            var raft = Raft.Current; if (raft == null) return -1; var l = raft.transform.InverseTransformPoint(at); var worst = WearStage.Scratched; int best = -1;
            for (int i = 0; i < RaftWear.Places; i++)
            {
                var w = sea.State.Wear[i]; if (w <= worst || w == WearStage.Missing) continue;
                var s = SharkRules.Spot(i / RaftWear.Along, i % RaftWear.Along); if ((new Vector2(l.x, l.z) - s).sqrMagnitude < Reach * Reach) { worst = w; best = i; }
            }
            return best;
        }
        /// Something cracked is within reach there.
        public static bool Near(LegSea sea, Vector3 worldPoint) => Worst(sea, worldPoint) >= 0;
        /// Whoever leads: over the worst of them, two at most.
        public static bool Put(LegSea sea, Vector3 worldPoint)
        {
            int n = 0; for (int i; n < Places && (i = Worst(sea, worldPoint)) >= 0; n++) sea.MendRaft(i);
            return n > 0;
        }
    }
}
