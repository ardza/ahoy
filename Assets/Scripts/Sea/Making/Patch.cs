using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>
    /// Mending the raft with what is in the hands, at the damaged place: rope for a lashing, wood for a log, tar or cloth for a leak, both together best of all, and a pillow
    /// for a while. The lines for it are the last of Crafts.All; what each does is in RaftState and RaftMind. Oda aboard, it goes twice as fast and holds.
    /// </summary>
    static class Patch
    {
        /// Places one patch of tarred cloth sees to.
        const int Places = 2;

        static bool Find(LegSea sea, Vector3 at, Vector3 faces, MendWith with, out HurtKind kind, out int n, float slack = 0f)
        {
            kind = HurtKind.None; n = -1; var raft = Raft.Current; if (raft == null || !sea.State.Wears) return false; var l = raft.transform.InverseTransformPoint(at); var f = raft.transform.InverseTransformDirection(faces);
            return sea.State.Raft.Find(with, new Vector2(l.x, l.z), new Vector2(f.x, f.z).normalized, sea.State.Wear, out kind, out n, slack);
        }
        internal static bool Any(LegSea sea, IPlayer p, MendWith with) => p != null && p.Transform != null && Find(sea, p.Transform.position, p.Transform.forward, with, out _, out _, Slack(p));
        static float Slack(IPlayer p) => ReferenceEquals(p, Links.Player) ? 0f : 0.5f;
        /// Where the hands go.
        internal static Vector3 At(LegSea sea, IPlayer p, MendWith with) => Find(sea, p.Transform.position, p.Transform.forward, with, out var k, out int n) ? World(k, n) : p.Transform.position + p.Transform.forward * 0.5f;
        internal static Vector3 World(HurtKind k, int n) { var q = RaftState.At(k, n); return Raft.Current.transform.TransformPoint(new Vector3(q.x, 0.08f, q.y)); }

        /// Sitting in her place on the raft, not off ashore.
        internal static bool Helps(LegSea sea, string mate)
        {
            var rig = CrewRig.Current; if (rig == null) return false;
            for (int i = 0; i < rig.Count; i++) if (rig.Id(i) == mate) return rig.Seat(i, out _) && (i >= sea.State.Crew.Length || sea.State.Crew[i].Phase == AshorePhase.Seated); return false;
        }
        internal static float Takes(LegSea sea, float seconds) => Helps(sea, "oda") ? seconds * 0.5f : seconds;

        /// Whoever leads. Done, and what it was done with is a little less.
        internal static bool Put(LegSea sea, int who, MendWith with)
        {
            var p = LegMaking.Who(who); if (p == null || p.Transform == null || !Find(sea, p.Transform.position, p.Transform.forward, with, out var kind, out int n, Slack(p))) return false;
            if (with == MendWith.Nails && sea.Making.Using.Count < 2 && !sea.Leg.Voyage.TakePlank()) return false;
            if (!sea.Leg.Voyage.MendRaft(with, kind, n, Helps(sea, "oda"), out bool freed)) return false; if (freed) sea.PillowBack();
            Tell(sea); foreach (int number in sea.Making.Using) Used(sea, number); return true;
        }
        static void Tell(LegSea sea) { sea.State.Raft = sea.Leg.Voyage.Timbers.State; }
        internal static void Used(LegSea sea, int number)
        {
            var id = ItemCatalog.Numbered(number)?.Id; if (id == null || !sea.Leg.Voyage.Timbers.Used(number, id)) return; var it = LegMaking.Find(number); if (it != null) sea.Gone(it);
        }

        /// Tarred cloth, for the lines that were there before: over the worst within reach, two at most.
        public static bool Near(LegSea sea, Vector3 worldPoint) => Find(sea, worldPoint, Vector3.zero, MendWith.TarredCloth, out _, out _);
        public static bool Put(LegSea sea, Vector3 worldPoint)
        {
            int done = 0; for (; done < Places && Find(sea, worldPoint, Vector3.zero, MendWith.TarredCloth, out var kind, out int n, 0.5f) && sea.Leg.Voyage.MendRaft(MendWith.TarredCloth, kind, n, true, out bool freed); done++) { if (freed) sea.PillowBack(); Tell(sea); }
            if (done > 0) foreach (int number in sea.Making.Using) Used(sea, number); return done > 0;
        }
    }
}
