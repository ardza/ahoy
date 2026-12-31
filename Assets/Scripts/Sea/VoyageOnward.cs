using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>
    /// Sailing on: from the first island to the second, with everybody aboard. The voyage goes on, with its cargo, stores, needs, the raft as she is and the crew;
    /// only what belongs to an island begins anew. There is no way back yet: what stays ashore stays there.
    /// </summary>
    public sealed partial class Voyage
    {
        /// There are two captains, and neither sails on without the other. Whoever leads says so before each step.
        internal bool Two;
        /// They have been ashore on the first. Nobody gets to the second before that.
        internal bool Landed { get; private set; }
        /// Near enough to the second for it to take over. Until Onward.
        internal bool Arrived { get; private set; }

        const float Holds = 0.1f, Sure = 1f; float nears;

        /// What the water does between two islands. It carries her off again from land they may not go to: the second until they have been ashore and all are aboard, and the first once they have left it.
        Vector2 Between(float dt, in LegAsk one, in LegAsk two)
        {
            if (!leg.AtSecond && sea.Aground) Landed = true;
            bool all = one.Aboard && (!Two || two.Aboard), may = !leg.AtSecond && Landed && all; float by = leg.Other.Off(sea.At);
            nears = may && by < LegPlan.Arrives ? nears + dt : 0f; if (nears > Sure) Arrived = true;
            float keep = leg.AtSecond ? LegPlan.NotBack : may ? 0f : LegPlan.NotYet; return by >= keep ? Vector2.zero : (leg.Island.At - sea.At).normalized * ((keep - by) * Holds);
        }

        /// From here on it is the second island they are at.
        internal void Onward(LegPlan plan)
        {
            leg = plan; Arrived = false; nears = 0f; sea.Seed = plan.Seed; sea.More &= ~(LegMore.Cairns | LegMore.Crabs);
            System.Array.Clear(sea.Spots, 0, LegState.MostSpots); sea.SpotCount = (byte)plan.Spots.Length; for (int i = 0; i < plan.Spots.Length; i++) sea.Spots[i] = LegPlan.UsesOf(plan.Shape.Spots[plan.Spots[i]].Kind);
            System.Array.Clear(sea.Cairns, 0, LegState.CairnCount); System.Array.Clear(dug, 0, dug.Length); InChest = -1; sea.RopeBy = sea.RopeThing = 0; sea.Hatch = 0f;
            System.Array.Clear(sea.Crabs, 0, LegState.CrabCount); System.Array.Clear(sea.Crew, 0, LegState.CrewCount); picked.Clear(); HoldFast = false; shove = 0f; LeaveFire(); BeginFire();
        }

        /// What the second island is good for: one of these is always there, up on the rock, as long as there is one they didn't save. A raft or a camp can use any of them. In no order.
        static readonly string[] Useful = { "sailcloth", "rope", "tar", "hammer", "net", "saw", "barrel", "pot", "shovel", "lantern" };
        public const int Finds = 3;
        /// Numbers of what lies there: something useful first, and two more. Put by before the first island is laid out, or that one would have it all.
        internal readonly List<int> OnTheSecond = new List<int>();

        void PutBy(uint seed)
        {
            var left = new List<int>(StillLeft); left.Sort(); var r = new Rng(Hash.Mix(seed, 0x0F1D5u));
            void Take(List<int> from) { if (from.Count == 0) return; int n = from[Mathf.Min(from.Count - 1, Mathf.FloorToInt(r.Value * from.Count))]; OnTheSecond.Add(n); left.Remove(n); StillLeft.Remove(n); }
            Take(left.FindAll(n => System.Array.IndexOf(Useful, ItemCatalog.All[n].Id) >= 0)); while (OnTheSecond.Count < Finds && left.Count > 0) Take(left);
        }
    }
}
