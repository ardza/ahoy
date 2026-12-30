using System;
using Ahoy.AtSea;
using Ahoy.Net;
using UnityEngine;

// The shark over a line: its real mind on the host, and a guest who goes only by what their own PC shows.
static partial class NetTests
{
    static void SharkOnTheLine()
    {
        foreach (var sky in Weather.All)
        {
            string who = sky.Name; bool foul = sky.Loss > 0.1; int goes = 0, struck = 0, told = 0, came = 0, visits = 0, marks = 0; double late = 0, off = 0, hop = 0; string wrong = null; var had = new System.Collections.Generic.HashSet<int>();
            for (int run = 0; run < 12; run++)
            {
                var c = new Crewed(60 + run, sky); var mind = new LegShark((uint)(run * 77 + 5), new SharkLife { Crossings = 3, Without = 1 }); c.Truth.More = LegMore.Shark; c.One.Paddling = run % 2 == 0; c.One.Push = 1f; c.One.Side = 1; float was = c.Truth.Time, bite = 0; int go = -1, asked = -1;
                c.EachHost = () =>
                {
                    float dt = c.Truth.Time - was; was = c.Truth.Time; mind.Captain(0) = new SharkCaptain { Here = true, Aboard = true, At = c.Truth.At, OnRaft = Vector2.zero }; mind.Captain(1) = new SharkCaptain { Here = true, Aboard = c.A.FriendRow.Aboard, At = c.Truth.At, OnRaft = Vector2.zero };
                    mind.Step(c.Truth.Time, dt, c.Truth.At, c.Truth.Heading, false, 200f); mind.Did(out _); c.Truth.Shark = mind.State; c.Truth.Wear = mind.Wear; if (mind.State.Phase == SharkPhase.Bump && mind.State.Go != go) { go = mind.State.Go; bite = mind.State.BiteAt; goes++; }
                };
                c.Deed = a => { if (a.Deed != LegDeed.Strike) { wrong ??= "a deed that was never done: " + a.Deed; return; } came++; if (mind.Struck(SharkRules.BlowWith(a.Which), SharkRules.BlowGo(a.Which))) struck++; };
                Vector2 last = default; bool any = false; SharkPhase then = SharkPhase.None; double seenAt = 0;
                c.For(75, () =>
                {
                    ref var s = ref c.Seen.Shark; if (!c.Any) return;
                    if (s.Comes && s.Go != asked)
                    {
                        // A captain at that edge, who strikes a third of a second before the jaws close.
                        if (s.BiteAt - c.Seen.Time < 0.33f)
                        {
                            asked = s.Go; told++; late = Math.Max(late, Math.Abs(c.Seen.Time - c.Truth.Time - c.B.RoundTrip * 0.5)); var on = SharkRules.Spot(s.Edge, s.Along) - SharkRules.Out(s.Edge) * 0.4f;
                            if (!SharkRules.Lands(SharkHit.Cutlass, s, s.BiteAt - c.Seen.Time, on, SharkRules.Out(s.Edge))) wrong ??= $"a blow at the right moment misses, {s.Phase} {s.BiteAt - c.Seen.Time:0.00}"; c.Two.Deed = LegDeed.Strike; c.Two.Which = SharkRules.Blow(SharkHit.Cutlass, s.Go);
                        }
                    }
                    if (s.Comes && s.BiteAt - c.Seen.Time < 0.3f) { var on = SharkRules.Coming(s, s.BiteAt - c.Seen.Time); off = Math.Max(off, Math.Abs((s.At - c.Seen.At).magnitude - on.magnitude)); }
                    if (any && s.Phase != SharkPhase.None) hop = Math.Max(hop, (s.At - last).magnitude - SharkRules.CatchUp * (s.Phase == SharkPhase.Rush || s.Phase == SharkPhase.Hold ? SharkRules.Rushes : SharkRules.Swims) * (c.Net.Now - seenAt)); // beyond what it swims in that time, in whatever phase
                    any = s.Phase != SharkPhase.None; last = s.At; then = s.Phase; seenAt = c.Net.Now;
                });
                visits += mind.Visits; marks += mind.State.Wounds; c.For(2 + sky.Loss * 10); if (c.Seen.Shark.Wounds != c.Truth.Shark.Wounds || c.Seen.Shark.Phase != c.Truth.Shark.Phase || c.Seen.Wear.Bits != c.Truth.Wear.Bits || c.Seen.Shark.Along != c.Truth.Shark.Along) wrong ??= $"they part: {c.Seen.Shark.Phase} {c.Seen.Shark.Wounds}, {c.Truth.Shark.Phase} {c.Truth.Shark.Wounds}"; if (c.A.BadMessages + c.B.BadMessages > 0) wrong ??= "nonsense was said";
            }
            Note($"shark, {who}: {goes} goes in {visits} visits, the guest struck in {told}, {came} blows came through and {struck} counted; {off * 100:0} cm off the raft it comes at; {hop:0.00} m at most beyond its speed");
            Check(wrong == null, $"the shark is the same on both, {who}: {wrong}"); Check(goes >= 12 && told == goes, $"the guest sees every go in time, {who}: {told} of {goes}"); Check(came == told && struck >= told * (foul ? 0.6 : 1.0), $"and their blow counts, {who}: {struck} of {told}, {came} heard"); Check(off < 0.02, $"at the edge of the raft as it is shown there, {who}: {off:0.000} m"); Check(hop < (foul ? 1.0 : 0.25), $"and it swims without a jump, {who}: {hop:0.00} m");
        }
        Check(SharkRules.BlowWith(SharkRules.Blow(SharkHit.Harpoon, 39)) == SharkHit.Harpoon && SharkRules.BlowGo(SharkRules.Blow(SharkHit.Harpoon, 39)) == 7, "a blow and its go fit in a byte");
    }

    /// Hauled in out of the sea, wherever it had got to: sunk, afloat, or nobody's.
    static void HauledIn()
    {
        foreach (var sky in Weather.All)
        {
            string who = sky.Name; var c = new Crewed(31, sky); double wait = 1 + sky.Delay * 4 + sky.Loss * 10; var a = c.A; var b = c.B; int order = a.World.NextOrder;
            Check(!b.Haul(3) && a.Haul(3), "only the host hauls something in, " + who); c.For(wait); Check(b.World.Things[3].Place == Place.Aboard && b.World.Things[3].Order == order && a.World.Hash() == b.World.Hash(), "aboard on both, last of all, " + who); Check(!a.Haul(3) && !a.Haul(-1) && !a.Haul(99), "not twice, " + who);
            a.WashUp(4, new Vector3(9f, 0f, 2f), Quaternion.identity); c.For(wait); Check(b.Claim(4), "afloat, and taken up, " + who); c.For(wait); Check(!a.Haul(4), "not out of anyone's hands, " + who); b.PutDown(4, Vector3.zero, Quaternion.identity, Vector3.zero); c.For(wait); Check(a.Haul(4), "but once it is let go of, " + who); c.For(wait); Check(a.World.Hash() == b.World.Hash() && b.World.Things[4].Place == Place.Aboard, "both agree, " + who);
        }
    }
}
