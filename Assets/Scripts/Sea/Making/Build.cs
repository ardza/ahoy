using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>
    /// Building a raft by hand, once the sea has had the old one: driftwood laid down at the water's edge, log beside log, and each tied to the next with rope at both ends.
    /// Three that hold together float. The lines for it are at the end of Crafts.All, what it comes to is in RaftFrame, and where logs can lie is LegPlan.BuildAt. Bailing is here too.
    /// Every hand helps: two captains tie two knots at once, and with Oda beside her each knot takes half as long.
    /// </summary>
    static class Build
    {
        /// Seconds for one log, and for one knot.
        internal const float LaySeconds = 1.8f, TieSeconds = 4.2f;
        /// Of the water that stands in her: what a potful and two cupped hands are, and how long each takes.
        internal const float PotTakes = 0.046f, HandsTake = 0.027f, PotSeconds = 1.7f, HandsSeconds = 1.3f; const float Puddle = 0.03f;

        static bool Here(LegSea sea, IPlayer p) => p != null && p.Transform != null && !p.InWater && sea.State.Wears;

        // ---- logs

        /// Before their feet, where the log would go.
        static Vector2 Before(LegSea sea, IPlayer p) => sea.Plan.OnChart(p.Transform.position + p.Transform.forward * 0.5f);
        static bool Place(LegSea sea, IPlayer p, out Vector3 at)
        {
            at = default; if (!Here(sea, p) || !Voyage.CanLay(sea.Plan, sea.State, Before(sea, p), out bool port, out var fresh, out _)) return false;
            var f = sea.State.Frame; at = fresh is Vector2 c ? Ground(sea, c) : OnHer(sea, new Vector2((port ? -0.5f : 0.5f) * (f.Logs + 1) * RaftNow.LogWide, 0f)); return true;
        }
        static Vector3 Ground(LegSea sea, Vector2 chart) { var l = sea.Plan.Island.ToLocal(chart); return sea.Plan.World(chart, sea.Plan.Shape.Height(l.x, l.y) + 0.2f); }
        static Vector3 OnHer(LegSea sea, Vector2 p) { var raft = Raft.Current; return raft != null ? raft.transform.TransformPoint(new Vector3(p.x, 0.02f, p.y)) : sea.Plan.World(sea.State.At); }

        internal static bool CanLay(LegSea sea, IPlayer p) => Place(sea, p, out _);
        internal static Vector3 LayAt(LegSea sea, IPlayer p) => Place(sea, p, out var at) ? at : p.Transform.position + p.Transform.forward * 0.6f;
        internal static bool Lay(LegSea sea, int who)
        {
            var p = LegMaking.Who(who); if (!Here(sea, p) || !sea.Leg.Voyage.LayLog(Before(sea, p), out var shed)) return false;
            if (shed is Vector2 old) sea.Shed(1, old); sea.Fire?.DriftIn(LogDrifts); return true;
        }
        /// Seconds until the next piece of driftwood comes in for one that has gone into a raft.
        const float LogDrifts = 110f;

        // ---- knots

        static bool Knot(LegSea sea, IPlayer p, out int joint, out int end)
        {
            joint = end = -1; var raft = Raft.Current; if (!Here(sea, p) || raft == null || !sea.State.Aground) return false;
            var l = raft.transform.InverseTransformPoint(p.Transform.position); var f = raft.transform.InverseTransformDirection(p.Transform.forward); if (Mathf.Abs(l.y) > 1.2f) return false;
            return sea.State.Frame.Find(new Vector2(l.x, l.z), new Vector2(f.x, f.z).normalized, out joint, out end, ReferenceEquals(p, Links.Player) ? 0f : 0.5f);
        }
        internal static bool CanTie(LegSea sea, IPlayer p) => Knot(sea, p, out _, out _);
        internal static Vector3 TieAt(LegSea sea, IPlayer p) => Knot(sea, p, out int j, out int e) ? OnHer(sea, sea.State.Frame.KnotAt(j, e)) : p.Transform.position + p.Transform.forward * 0.5f;
        internal static bool Tie(LegSea sea, int who)
        {
            if (!Knot(sea, LegMaking.Who(who), out int j, out int e) || !sea.Leg.Voyage.TieLog(j, e)) return false; foreach (int n in sea.Making.Using) Patch.Used(sea, n); return true;
        }

        /// Oda is there, on her feet or kneeling at it, with nothing else to do.
        static bool OdaBy(LegSea sea)
        {
            ref var m = ref sea.State.Crew[1]; return (m.Phase == AshorePhase.Mending || m.Phase == AshorePhase.Standing) && m.With == 0 && Chart2.Dist(m.At, sea.State.At) < 5f;
        }
        internal static float Takes(LegSea sea, float seconds) => OdaBy(sea) ? seconds * 0.5f : seconds;

        // ---- an old log out, a fresh one in

        internal const float RenewSeconds = 5f;
        static bool Old(LegSea sea, IPlayer p, out int log, out Vector2 on)
        {
            log = -1; on = default; var raft = Raft.Current; if (!Here(sea, p) || raft == null || !sea.State.Aground) return false; bool own = ReferenceEquals(p, Links.Player);
            var l = raft.transform.InverseTransformPoint(p.Transform.position); var f = raft.transform.InverseTransformDirection(p.Transform.forward); var from = new Vector2(l.x, l.z);
            if (!sea.State.Frame.FindOld(sea.State.Raft, from, new Vector2(f.x, f.z).normalized, out log, own ? 0f : 0.5f)) return false; on = sea.State.Frame.OnLog(log, from + new Vector2(f.x, f.z) * 0.4f); return true;
        }
        internal static bool CanRenew(LegSea sea, IPlayer p) => Old(sea, p, out _, out _);
        internal static Vector3 RenewAt(LegSea sea, IPlayer p) => Old(sea, p, out _, out var on) ? OnHer(sea, on) : p.Transform.position + p.Transform.forward * 0.5f;
        internal static bool Renew(LegSea sea, int who)
        {
            if (!Old(sea, LegMaking.Who(who), out int log, out _) || !sea.Leg.Voyage.Renew(sea.State.Frame.Key(log))) return false; sea.State.Raft = sea.Leg.Voyage.Timbers.State; sea.State.Wear = sea.Leg.Voyage.Timbers.Wear; sea.Fire?.DriftIn(LogDrifts); return true;
        }

        // ---- bailing

        internal static bool CanBail(LegSea sea, IPlayer p) => Here(sea, p) && Raft.Current != null && sea.State.Raft.Water > Puddle;
        /// Down at the water that stands on the boards: before them, but on her.
        internal static Vector3 BailAt(LegSea sea, IPlayer p)
        {
            var raft = Raft.Current; if (raft == null) return p.Transform.position; var l = raft.transform.InverseTransformPoint(p.Transform.position + p.Transform.forward * 0.5f); var h = RaftNow.Deck * 0.5f;
            return raft.transform.TransformPoint(new Vector3(Mathf.Clamp(l.x, 0.2f - h.x, h.x - 0.2f), 0.02f, Mathf.Clamp(l.z, 0.2f - h.y, h.y - 0.2f)));
        }
        /// Over the side it goes, behind whoever throws it. The captain sees their own at once; whoever leads sees the friend's too.
        internal static void Over(LegSea sea, IPlayer p, float big)
        {
            var raft = Raft.Current; if (raft == null || p == null || p.Transform == null) return; var l = raft.transform.InverseTransformPoint(p.Transform.position); var h = RaftNow.Deck * 0.5f; bool side = h.x - Mathf.Abs(l.x) < h.y - Mathf.Abs(l.z);
            var at = raft.transform.TransformPoint(side ? new Vector3(Mathf.Sign(l.x) * (h.x + 0.45f), 0f, l.z) : new Vector3(l.x, 0f, Mathf.Sign(l.z) * (h.y + 0.45f))); at.y = sea.SeaAt(at); Fx.Splash(at, big); Sfx.PlayAt("splash_small", at, 0.3f + big * 0.4f);
        }
        internal static bool Bail(LegSea sea, int who, float much) { if (who == 1 && Bail(sea, much)) { Over(sea, LegMaking.Who(who), much / PotTakes); return true; } return who != 1 && Bail(sea, much); }
        static bool Bail(LegSea sea, float much) { if (!sea.Leg.Voyage.Bail(much)) return false; sea.State.Raft = sea.Leg.Voyage.Timbers.State; return true; }
    }

    /// <summary>What the sea gives back of what went down with the raft: a few things, by and by, along the shore. Only on the PC that leads.</summary>
    sealed class Flotsam
    {
        /// How many of them at the least and at the most, seconds to the first and between two.
        internal const int Fewest = 3, Most = 5; const float First = 45f, Every = 80f, Around = 26f;
        readonly LegSea sea; readonly List<(int Number, float In)> comes = new List<(int, float)>(); Vector2 by;
        internal Flotsam(LegSea s) { sea = s; }
        internal int Coming => comes.Count;
        /// At another island: what still drifts out there comes in where they land.
        internal void Further() => by = sea.Plan.Island.ToLocal(sea.State.At);

        internal void Lost(List<int> numbers)
        {
            by = sea.Plan.Island.ToLocal(sea.State.At); int bell = ItemCatalog.All.FindIndex(d => d.Id == "bell"); numbers.Remove(bell); int many = Mathf.Min(numbers.Count, Random.Range(Fewest, Most + 1)); float at = First;
            for (int k = 0; k < many; k++) { int i = Random.Range(k, numbers.Count); (numbers[k], numbers[i]) = (numbers[i], numbers[k]); comes.Add((numbers[k], at)); at += Every * Random.Range(0.7f, 1.3f); }
            // Two of her own logs, so that there is something to begin with.
            sea.Fire?.DriftIn(12f); sea.Fire?.DriftIn(35f);
        }
        internal void Think(float dt)
        {
            if (sea.Leg.Shore == null || !sea.Leg.Shore.Ready) return;
            for (int i = comes.Count - 1; i >= 0; i--)
            {
                var (n, left) = comes[i]; if ((left -= dt) > 0f) { comes[i] = (n, left); continue; } comes.RemoveAt(i); if (LegMaking.Find(n) != null) continue;
                var o = Random.insideUnitCircle * Around; var b = sea.Leg.Shore.BeachBy(by + o, sea.Plan.Island.ToLocal(sea.State.At)); sea.Lay(n, new Vector3(b.x, sea.Plan.Shape.Height(b.x, b.y), b.y), Random.value * 360f);
            }
        }
    }
}
