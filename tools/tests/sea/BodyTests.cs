// The captains' bodies by the rules alone (BodyMind): what hurts, who goes down and gets up, and an hour of play by three kinds of player.
using System;
using Ahoy.AtSea;
static class BodyTests
{
    static bool ok; static int said; static void Is(bool t, string what) { if (t) return; ok = false; if (said++ < 20) Console.WriteLine("  FAILED " + what); }
    const float Dt = 0.05f;
    sealed class Two
    {
        public readonly SeaBody A = new SeaBody(), B = new SeaBody(); public readonly BodyMind M; public bool Both; public BodyWorld One = new BodyWorld { Hunger = 1f }, Other = new BodyWorld { Hunger = 1f };
        public Two(bool both) { Both = both; M = new BodyMind(A, B); } public void For(float s) { for (float t = 0f; t < s; t += Dt) M.Step(Dt, Both, One, Other); } public void Full() { A.Food = A.Water = B.Food = B.Water = 0.9f; }
        /// The other captain holds until this one is up; seconds it took, or -1.
        public float Help(float most = 12f) { float t = 0f; Other.Helps = true; while (t < most && M.Phase(0) == DownPhase.Down) { For(Dt); t += Dt; } Other.Helps = false; return M.Phase(0) == DownPhase.Rising ? t : -1f; }
    }

    public static bool Run(int runs) { ok = true; said = 0; Falls(); Blows(); Friends(); Alone(); Needs(); Wire(); Hours(runs); Console.WriteLine(ok ? "  body: good" : "  body: PROBLEMS"); return ok; }

    static void Falls()
    {
        Is(BodyRules.Fall(3f, false, -1f) == Blow.None && BodyRules.Fall(4f, false, -1f) == Blow.Stagger && BodyRules.Fall(6f, false, -1f) == Blow.Limp && BodyRules.Fall(8.1f, false, -1f) == Blow.Down, "how far on rock");
        Is(BodyRules.Fall(5.5f, true, -1f) == Blow.Stagger && BodyRules.Fall(8.5f, true, -1f) == Blow.Limp, "sand is softer"); Is(BodyRules.Fall(6f, false, 0.5f) == Blow.Stagger && BodyRules.Fall(20f, false, 1.2f) == Blow.None, "water");
        Is(BodyRules.Height(6.7f) < 1.4f, "a jump on level ground is no fall"); for (int b = 1; b < 5; b++) for (int h = 0; h <= (int)HurtBy.Cold; h++) { byte w = (byte)BodyRules.Say((Blow)b, (HurtBy)h); Is(BodyRules.What(w) == BodyRules.Says.Hurt && BodyRules.BlowOf(w) == (Blow)b && BodyRules.ByOf(w) == (HurtBy)h, "said and heard: " + (Blow)b + " " + (HurtBy)h); }
    }

    static void Blows()
    {
        var g = new Two(false); g.For(1f); Is(g.M.Hurt(0, Blow.Stagger, HurtBy.Fall) == Blow.Stagger && !g.M.Now(0).Limps, "a stagger passes"); Is(g.M.Hurt(0, Blow.Limp, HurtBy.Fall) == Blow.Limp && g.M.Now(0).Limps && BodyRules.HoldsArm(g.M.Now(0)), "a limp");
        Is(g.M.Hurt(0, Blow.Limp, HurtBy.Shark) == Blow.Down && g.M.Phase(0) == DownPhase.Down, "hurt again is down"); Is(g.M.Hurt(0, Blow.Down, HurtBy.Fall) == Blow.None, "nothing more to be hurt lying there");
        g = new Two(false); int n = 0; while (g.M.Hurt(0, Blow.Nick, HurtBy.Crab) == Blow.Nick && n < 9) n++; Is(n == 2 && g.M.Now(0).Limps, "three pinches in a row make a limp: " + (n + 1)); g = new Two(false); for (int i = 0; i < 6; i++) { g.M.Hurt(0, Blow.Nick, HurtBy.Crab); g.Full(); g.For(65f); } Is(!g.M.Now(0).Limps, "one a minute doesn't");
        g = new Two(false); g.Full(); g.M.Hurt(0, Blow.Limp, HurtBy.Fall); float t = 0f; while (g.M.Now(0).Limps) { g.For(1f); t++; g.Full(); } var h = new Two(false); h.Full(); h.M.Hurt(0, Blow.Limp, HurtBy.Fall); h.M.Treat(0, BodyRules.Bandage); float u = 0f; while (h.M.Now(0).Limps) { h.For(1f); u++; h.Full(); }
        var r = new Two(false); r.Full(); r.M.Hurt(0, Blow.Limp, HurtBy.Fall); r.M.Treat(0, BodyRules.Rum); float v = 0f; while (r.M.Now(0).Limps) { r.For(1f); v++; r.Full(); }
        Console.WriteLine($"  a limp, fed: {t:0} s; with rum {v:0}, bandaged {u:0}"); Is(t > 100f && t < 140f && v < t && u < v, "how long a limp lasts");
    }

    static void Friends()
    {
        foreach (var how in new[] { HowUp.Wet, HowUp.Dry, HowUp.Salts })
        {
            var g = new Two(true); g.Full(); g.For(1f); g.M.Peed(1, 1f); /* nothing drunk for long, and still */ g.Other.Wet = how == HowUp.Wet; g.Other.Bag = how == HowUp.Salts; g.M.Hurt(0, Blow.Down, HurtBy.Fall); g.For(20f); Is(g.M.Phase(0) == DownPhase.Down && !g.M.Over, "stays down until rescued");
            g.Other.Helps = true; g.For(1.5f); g.Other.Helps = false; g.For(0.2f); Is(g.M.Now(0).Got == 0f && g.M.Phase(0) == DownPhase.Down, "letting go stops it"); float took = g.Help(); var b = g.M.Now(0);
            Is(b.How == how && Math.Abs(took - BodyRules.Seconds(how)) < 0.3f, how + " took " + took); Is(b.Weak == 0f && b.Limp > 0f, "a limp, not weak"); g.For(BodyRules.Rises(how) + 0.2f); Is(g.M.Phase(0) == DownPhase.Up, "up"); Is(g.M.Hurt(0, Blow.Down, HurtBy.Fall) == Blow.None, "spared at first");
        }
        { var p = new Two(true); p.Full(); p.B.Water = 0.1f; p.Other.Wet = true; p.M.Hurt(0, Blow.Down, HurtBy.Fall); p.For(1f); Is(p.Help() > 0f && p.M.Now(0).How == HowUp.Dry, "parched: only the slap"); }
        { var p = new Two(true); p.Full(); p.M.Hurt(0, Blow.Down, HurtBy.Fall); p.For(1f); p.Other.Helps = true; p.For(2f); p.Other.Wet = true; p.For(0.1f); Is(p.M.Now(0).How == HowUp.Wet && p.M.Now(0).Got < 0.1f, "the other button begins anew"); }
        Is(BodyRules.Seconds(HowUp.Wet) == BodyRules.Seconds(HowUp.Dry), "neither is quicker");
        var d = new Two(true); d.Full(); d.M.Hurt(0, Blow.Down, HurtBy.Fall); d.For(1f); d.M.Hurt(1, Blow.Down, HurtBy.Fall); Is(!d.M.Wake(0), "no waking by oneself with both down"); d.For(BodyRules.OverAfter + 0.3f); Is(d.M.Over, "both down is the end");
        d = new Two(true); d.Full(); d.One.Doc = true; d.M.Hurt(0, Blow.Down, HurtBy.Fall); d.For(0.5f); d.M.Hurt(1, Blow.Down, HurtBy.Fall); d.For(9f); Is(!d.M.Over && d.M.Phase(0) != DownPhase.Down && !d.M.Now(0).Limps, "unless Doc is there");
        d = new Two(true); d.Full(); d.M.Hurt(0, Blow.Down, HurtBy.Fall); d.For(1f); d.Both = false; d.For(5f); Is(!d.M.Over && d.M.Wake(0), "the friend has gone: as if alone");
    }

    static void Alone()
    {
        var g = new Two(false); g.Full(); g.For(1f); g.M.Hurt(0, Blow.Down, HurtBy.Fall); Is(!g.M.Wake(0), "not at once"); g.For(60f); Is(g.M.Phase(0) == DownPhase.Down && !g.M.Over, "may lie there"); Is(g.M.Wake(0), "gets up alone"); g.For(9f); Is(g.M.Phase(0) == DownPhase.Up && g.M.Now(0).Weak > 100f, "weak");
        g.M.Hurt(0, Blow.Limp, HurtBy.Shark); Is(g.M.Now(0).Last && !g.M.Wake(0), "the last time"); g.For(4f); Is(g.M.Over, "over");
        g = new Two(false); g.Full(); g.M.Hurt(0, Blow.Down, HurtBy.Fall); g.For(5f); g.M.Wake(0); float t = 0f; while (g.M.Now(0).Weak > 0f && t < 999f) { g.For(1f); g.Full(); t++; } Console.WriteLine($"  over a time alone, fed: {t:0} s"); g.M.Hurt(0, Blow.Down, HurtBy.Fall); g.For(6f); Is(!g.M.Over && g.M.Wake(0), "once over it, there is another time");
        g = new Two(false); g.Full(); g.For(2f); g.M.Washed(0); Is(g.M.Phase(0) == DownPhase.Rising && g.M.Now(0).Weak > 0f, "washed up"); g = new Two(true); g.Full(); g.For(2f); g.M.Washed(0); g.M.Washed(1); g.For(9f); Is(!g.M.Over && g.M.Phase(1) == DownPhase.Up, "both washed up");
    }

    static void Needs()
    {
        var g = new Two(false); float t = 0f; float worn = 0f, bad = 0f; while (g.M.Phase(0) == DownPhase.Up && t < 2000f) { g.For(1f); t++; if (worn == 0f && g.M.Now(0).Need > 0) worn = t; if (bad == 0f && !BodyRules.Sprints(g.M.Now(0))) bad = t; }
        Console.WriteLine($"  nothing to eat or drink from the start: first weaker at {worn:0} s, no more sprinting at {bad:0}, down at {t:0}"); Is(worn > 240f && worn < 305f && t > 600f && t < 960f, "how soon"); g.For(5f); g.M.Wake(0); g.For(8f); float again = 0f; while (g.M.Phase(0) == DownPhase.Up && again < 400f) { g.For(1f); again++; }
        Is(again > 120f && again < 200f, "and again after " + again); g = new Two(false); g.A.Water = 0f; g.A.Food = 0.9f; g.For(120f); Is(g.M.Phase(0) == DownPhase.Up, "one of them alone brings nobody down");
        g = new Two(true); g.A.Water = 0.3f; g.M.Fed(0, 0f, 0.8f); Is(g.A.Water > 0.6f && Math.Abs(g.B.Water - 0.85f) < 0.01f, "each their own"); Is(g.M.Now(0).Full > g.M.Now(1).Full, "it goes through them"); Is(BodyRules.Runs(1f) > 2f * BodyRules.Runs(0.3f), "longer after much drinking");
    }

    static void Wire() { var b = BodiesNow.New; Is(!b.Over && b.One.Up && b.Of(1).Food == 1f, "a new one is sound"); }

    // ------------------------------------------------------------ an hour of play

    enum Kind { Careful, Average, Careless }
    static void Hours(int runs)
    {
        // Guesses, not measurements: when they see to a need (the sign shows at 0.42) and how long it takes them to get to it; falls of more than 3.2 m, bites and pinches an hour; how far beyond 3.2 m they fall.
        foreach (Kind k in Enum.GetValues(typeof(Kind))) foreach (bool both in new[] { false, true })
        {
            float at = k == Kind.Careful ? 0.55f : k == Kind.Average ? 0.42f : 0.25f, slow = k == Kind.Careful ? 40f : k == Kind.Average ? 120f : 170f, falls = k == Kind.Careful ? 1f : k == Kind.Average ? 3f : 7f, bites = k == Kind.Careful ? 0.3f : k == Kind.Average ? 0.8f : 1.6f, nicks = k == Kind.Careful ? 1f : k == Kind.Average ? 3f : 6f, far = k == Kind.Careful ? 0.9f : k == Kind.Average ? 1.4f : 2f;
            var need = new double[5]; double all = 0, walks = 0, limps = 0, lies = 0; var went = new int[7]; var got = new int[6]; int over = 0; double lasted = 0; const float dt = 0.25f;
            for (int run = 0; run < runs; run++)
            {
                var rng = new Random(run * 31 + (int)k * 7 + (both ? 3 : 0)); double D() => rng.NextDouble(); var g = new Two(both); var drinks = new[] { -1f, -1f }; var eats = new[] { -1f, -1f }; float t = 0f, comes = -1f; var alone = -1f;
                for (; t < 3600f && !g.M.Over; t += dt)
                {
                    for (int w = 0; w < (both ? 2 : 1); w++)
                    {
                        var s = g.M.Self(w); var n = g.M.Now(w); all += dt; need[n.Need] += dt; if (n.Limps) limps += dt; else if (!BodyRules.Sprints(n)) walks += dt; if (n.Phase == DownPhase.Down) { lies += dt; continue; } if (!n.Up) continue;
                        if (s.Water < at && drinks[w] < 0f) drinks[w] = slow * (float)(0.3 + D()); if (s.Food < at && eats[w] < 0f) eats[w] = slow * (float)(0.5 + 1.5 * D());
                        if (drinks[w] >= 0f && (drinks[w] -= dt) < 0f) g.M.Fed(w, 0f, 0.8f); if (eats[w] >= 0f && (eats[w] -= dt) < 0f) g.M.Fed(w, 0.7f, 0f);
                        // Nobody who limps climbs as they did before.
                        float dares = n.Limps ? 0.35f : 1f; if (D() < falls * dares * dt / 3600f) g.M.Hurt(w, BodyRules.Fall(3.2f - far * (float)Math.Log(1 - D()), D() < 0.35, -1f), HurtBy.Fall); if (D() < bites * dares * dt / 3600f) g.M.Hurt(w, Blow.Limp, HurtBy.Shark); if (D() < nicks * dt / 3600f) { g.M.Hurt(w, Blow.Nick, HurtBy.Crab); if (D() < 0.3) g.M.Hurt(w, Blow.Nick, HurtBy.Crab); }
                    }
                    g.One.Rests = g.Other.Rests = D() < 0.3; bool a = g.M.Phase(0) == DownPhase.Down, b = both && g.M.Phase(1) == DownPhase.Down;
                    if (!both) { if (!a) alone = -1f; else if (alone < 0f) alone = (float)(5 + 10 * D()); else if ((alone -= dt) <= 0f) { g.M.Wake(0); alone = 1f; } }
                    else { if (!a && !b) { comes = -1f; g.One.Helps = g.Other.Helps = false; } else if (comes < 0f) comes = (float)(5 + 40 * D()); else if ((comes -= dt) <= 0f) { comes = 0f; g.Other.Helps = a; g.One.Helps = b; } }
                    g.M.Step(dt, both, g.One, g.Other);
                }
                lasted += t; if (g.M.Over) over++; for (int i = 0; i < 7; i++) went[i] += g.M.Went[i]; for (int i = 0; i < 6; i++) got[i] += g.M.Got[i];
            }
            double hours = all / 3600; string P(double x) => (100 * x / all).ToString("0.0"); Console.WriteLine($"  {k,-8} {(both ? "two  " : "alone")} fine {P(need[0])}% | stages together 1: {P(need[1])} | 2: {P(need[2])} | 3: {P(need[3])} | both desperate {P(need[4])} || can't sprint for it {P(walks)}% limps {P(limps)}% lies {P(lies)}% || down an hour each: need {went[0] / hours:0.00} fall {went[1] / hours:0.00} shark {went[2] / hours:0.00} crab {went[3] / hours:0.00} || up: wet {got[1]} dry {got[2]} alone {got[5]} || over within the hour {100.0 * over / runs:0}%");
        }
    }
}
