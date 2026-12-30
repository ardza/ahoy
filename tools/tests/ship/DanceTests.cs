using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ahoy.Tests
{
    /// The crew dancing on the raft: is there room, does everybody keep time, and can they be seen past the cargo and the page's own pictures.
    static class DanceTests
    {
        public static void Run(Action<bool, string> check)
        {
            var first = new int[2]; int same = 0, runs = 20000;
            for (int r = 0; r < runs; r++) { int a = DanceRules.Pick(77, r, 0), b = DanceRules.Pick(77, r, 1), c = DanceRules.Pick(77, r, 2); first[a]++; if (a == b && b == c) same++; check(a == DanceRules.Pick(77, r, 0) && a >= 0 && a < DanceRules.Dances, "a pick"); }
            check(Math.Abs(first[0] / (float)runs - 0.5f) < 0.02f && Math.Abs(same / (float)runs - 0.25f) < 0.02f, $"picks are even and apart: {first[0]} {same} of {runs}");
            check(Enumerable.Range(0, 40).Select(s => DanceRules.Pick(s * 15 + 1000, 1, 0)).Distinct().Count() == 2, "the first run of the day isn't always the same");
            // On a beat of the page both dances are on a beat of their own.
            float pace = DanceRules.Pace(true, true);
            for (int beat = 0; beat < 400; beat++) for (int d = 0; d < 2; d++) { double at = DanceRules.Round(d, beat * 60d / pace + 1e-6, pace) * DanceRules.Beats[d]; check(Math.Abs(at - Math.Round(at)) < 0.001, $"dance {d} off the beat at {beat}: {at}"); }

            var rng = new System.Random(5); var ms = new List<double>(); float lift = float.Parse(Environment.GetEnvironmentVariable("LIFT") ?? DanceRules.Raise.ToString(), System.Globalization.CultureInfo.InvariantCulture);
            foreach (var (few, many) in new[] { (0, 6), (7, 13), (14, 20), (21, 99) })
                for (int captains = 1; captains <= 2; captains++)
                {
                    int most = captains == 1 ? 3 : 2, asked = 0, danced = 0, none = 0, fullOut = 0, hidden = 0, looks = 0, covered = 0; const int Tries = 400;
                    for (int go = 0; go < Tries; go++)
                    {
                        var all = ItemCatalog.All.OrderBy(_ => rng.Next()).ToList(); int count = Math.Min(all.Count, rng.Next(few, Math.Min(many, all.Count) + 1));
                        var grid = new CargoGrid(); var cargo = new List<DanceRules.Thing>();
                        foreach (var d in all.Take(count)) { var s = grid.Add(d); cargo.Add(new DanceRules.Thing { At = new Vector2(s.X, s.Z), Size = s.Turned ? new Vector2(d.Bounds.z, d.Bounds.x) : new Vector2(d.Bounds.x, d.Bounds.z), Top = s.Y + d.Bounds.y }); }
                        int n = rng.Next(1, most + 1); var seats = Enumerable.Range(0, n).Select(i => Flat(RaftRules.CrewSeat(i))).ToList(); var caps = Enumerable.Range(0, captains).Select(c => Flat(RaftRules.CaptainSeat(c))).ToList();
                        var which = Enumerable.Range(0, n).Select(_ => rng.Next(2)).ToList(); var at = new Vector2[3]; var up = new bool[3]; float share = 1f; double took = 1e9; for (int again = 0; again < 3; again++) { var watch = System.Diagnostics.Stopwatch.StartNew(); share = DanceRules.Settle(seats, which, caps, cargo, at, up); took = Math.Min(took, watch.Elapsed.TotalMilliseconds); } ms.Add(took); float small = share < 1f ? DanceRules.Small : 1f; if (share == 1f) fullOut++;
                        asked += n; int here = 0;
                        for (int i = 0; i < n; i++)
                        {
                            if (!up[i]) { check((at[i] - seats[i]).magnitude < 1e-4f, "who doesn't dance stays put"); continue; }
                            here++;
                            check(Math.Abs(at[i].x) <= ShipLayout.RaftSize.x / 2 - DanceRules.FromEdge + 1e-3f && Math.Abs(at[i].y) <= ShipLayout.RaftSize.y / 2 - DanceRules.FromEdge + 1e-3f, "on the boards");
                            foreach (var t in cargo) check(DanceRules.Past(t, at[i], small) && DanceRules.Beside(t, at[i]) >= 0.2f, "not in the cargo");
                            foreach (var c in caps) check(DanceRules.PastStanding(at[i], c, small), "not in a captain");
                            for (int j = 0; j < n; j++) if (j != i) check(up[j] ? DanceRules.PastDancer(at[i], at[j], which[i] == 0 && which[j] == 0, small) : DanceRules.PastStanding(at[i], at[j], small), "not in one another");
                            // As StageCamera.Haul has it, from one end of its swing to the other.
                            for (int k = -2; k <= 2; k++)
                            {
                                double a = (-90 + 29 * k) * Math.PI / 180; var eye = new Vector3((float)Math.Sin(a) * 7.4f, 2.7f, (float)Math.Cos(a) * 7.4f); var ahead = (new Vector3(0, lift - 0.35f, 0) - eye).normalized; var right = Vector3.Cross(Vector3.up, ahead).normalized; var over = Vector3.Cross(ahead, right);
                                Vector2 Seen(float y) { var p = new Vector3(at[i].x, y, at[i].y) - eye; float z = Vector3.Dot(p, ahead); return new Vector2(Vector3.Dot(p, right), Vector3.Dot(p, over)) * (540f / (float)Math.Tan(21 * Math.PI / 180) / z); }
                                looks++; var head = Seen(1.55f); var waist = Seen(0.75f);
                                if (waist.y < -540 + 260 || head.y > 540 - 235 && Math.Abs(head.x) < 140) covered++; // under the shelf or the number
                                bool behind = false; for (float f = 0.02f; f < 0.95f && !behind; f += 0.02f) { var p = new Vector3(at[i].x, 0.75f, at[i].y) + (eye - new Vector3(at[i].x, 0.75f, at[i].y)) * f; foreach (var t in cargo) if (p.y < t.Top && DanceRules.Beside(t, new Vector2(p.x, p.z)) <= 0f) { behind = true; break; } }
                                if (behind) hidden++;
                            }
                        }
                        danced += here; if (here == 0) none++;
                    }
                    Console.WriteLine($"dancing, {few,2} to {Math.Min(many, ItemCatalog.All.Count),2} things, {captains} captain(s): {100f * danced / asked:0}% of the crew have room, nobody in {100f * none / Tries:0}% of hauls, full out in {100f * fullOut / Tries:0}%; hidden from the waist down {100f * hidden / Math.Max(1, looks):0}%, behind the page's pictures {100f * covered / Math.Max(1, looks):0}%");
                }
            ms.Sort(); Console.WriteLine($"dancing: finding places took {ms[ms.Count / 2]:0.0} ms, {ms[ms.Count - 1]:0.0} at most");
        }

        static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);
    }
}
