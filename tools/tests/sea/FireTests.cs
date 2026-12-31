using System;
using System.Collections.Generic;
using Ahoy;
using Ahoy.AtSea;
using UnityEngine;

/// What the fire does with wood and food, and where one can be laid. "fire N": N islands.
static class FireTests
{
    static int run, wrong; static void Is(bool ok, string what) { run++; if (!ok) { wrong++; if (wrong < 30) Console.WriteLine("FIRE: " + what); } }
    const int Silver = 0, Snapper = 3, Tunny = 5;
    static int Fish(int slot) => ItemCatalog.FirstFish + slot;
    static int Shell(ShellKind k, int i = 0) => ItemCatalog.FirstShell + (int)k * 2 + i;
    static LegState Look(Voyage v) { var s = LegState.New(); v.Tell(ref s); return s; }
    static void Wait(Voyage v, float t) { for (; t > 0f; t -= 0.05f) v.StepLeg(0.05f, default, default); }
    static Voyage New(uint seed, LegMore more = LegMore.Fire) => Voyage.ForLeg(new LegPlan(seed), new[] { "water" }, new string[0], null, more);
    static Voyage Lit(uint seed, int wood = 5) { var v = New(seed); var l = new LegPlan(seed).Shape.Landing; Is(v.LayFire(new Vector3(l.x, 0f, l.y)), "laid"); for (int i = 1; i < wood; i++) Is(v.AddWood(), "more wood"); Is(v.Kindle(), "lit"); return v; }
    static int Pot => ItemCatalog.All.FindIndex(d => d.Id == "pot");
    static bool Use(Voyage v, int n) => v.Do(new LegAsk { Deed = LegDeed.UseHeld, Which = (byte)n }, 0);
    /// Everything there is to eat in it, and how much good it did.
    static float Eaten(Voyage v, int n, int most = 9) { float sum = 0f; for (int k = 0; k < most; k++) { v.Body.Food = 0.2f; if (!Use(v, n)) break; v.StepLeg(1.2f, default, default); sum += v.Body.Food - 0.2f; } return sum; }

    public static bool Run(int islands)
    {
        // The switch off: none of it is there, and the state stays empty.
        var off = New(3, LegMore.None); Wait(off, 5f); var o = Look(off); Is(!off.LayFire(Vector3.zero) && !off.Gather(0) && o.Fire.Equals(default(FireState)), "nothing of it with the switch off");
        Is(ItemCatalog.Numbers <= 63, "room for the numbers: " + ItemCatalog.Numbers); for (int n = 0; n < ItemCatalog.Numbers; n++) Is(ItemCatalog.Numbered(n) != null && ItemCatalog.Get(ItemCatalog.Numbered(n).Id) != null || ItemCatalog.Numbered(n).Id == "driftwood", "number " + n);

        // Wood: each piece its time, never more than fit, out when it is gone, and lit again with more.
        { var v = New(1); Is(!v.Kindle() && !v.AddWood(), "no fire, nothing to light"); v = Lit(1); Is(!v.AddWood() && !v.Kindle(), "full, and lit once"); Wait(v, FireRules.LogBurns * 5f - 3f); Is(v.FireLit && v.FireWood == 1, "burns to the last piece"); Wait(v, 6f); Is(!v.FireLit && v.FireWood == 0 && v.Ashes() == 5 && v.Ashes() == 0, "and is out"); Is(!v.Kindle() && v.AddWood() && v.Kindle(), "until there is more wood"); Is(!v.LayFire(Vector3.zero), "one at a time"); }

        // Every fish and shellfish: raw, cooked and burnt.
        for (int k = 0; k < 6; k++)
        {
            FishKind fish = k == 0 ? FishKind.Silver : k == 1 ? FishKind.Snapper : FishKind.Tunny; var shell = (ShellKind)Mathf.Max(0, k - 3); int n = k < 3 ? Fish(k == 0 ? Silver : k == 1 ? Snapper : Tunny) : Shell(shell); string name = ItemCatalog.Numbered(n).Id;
            void Fresh(Voyage w) { if (k < 3) w.Caught(n, fish); else w.Fresh(n); }
            var a = New(2); Fresh(a); float raw = Eaten(a, n); var b = Lit(2); Fresh(b); Is(b.PutOn(0, n), name + " goes on"); Is(!b.PutOn(0, n) && !b.PutOn(1, -1 + 1 == 0 ? Pot : n), "one thing on a stone, and only food");
            float cooks = FireRules.Cooks(name); Wait(b, cooks - 0.5f); Is(b.IsRaw(n), name + " isn't done early"); Wait(b, 1f); Is(!b.IsRaw(n) && Look(b).Fire.FarOn(0) >= 100, name + " is done in time"); Wait(b, FireRules.Grace - 3f); Is(!Look(b).Fire.IsBlack(n), name + " stays good a while"); b.TakeOff(0); Is(!b.PutOn(1, n), "what is cooked isn't cooked again"); float good = Eaten(b, n);
            var c = Lit(2); Fresh(c); c.PutOn(2, n); Wait(c, cooks + FireRules.Grace + 1f); Is(Look(c).Fire.IsBlack(n), name + " burns"); c.TakeOff(2); Is(!c.PutOn(1, n), "burnt isn't cooked again"); float black = Eaten(c, n);
            Console.WriteLine($"{name,-13} raw {raw:0.00}  cooked {good:0.00}  burnt {black:0.00}"); Is(good > raw * 1.9f && good > 0.5f, name + " is worth the cooking"); Is(k > 3 ? black < 0.35f : Mathf.Abs(black - raw) < 0.03f, $"{name}: burnt is as raw, {black} {raw}"); Fresh(c); Is(!Look(c).Fire.IsBlack(n) && c.IsRaw(n), "the next one is fresh");
            // Half eaten, then cooked, then burnt: never worth more for it.
            if (k < 3 || k == 3) { var d = Lit(2); Fresh(d); float had = Eaten(d, n, 1); if (d.IsRaw(n)) { d.PutOn(0, n); Wait(d, cooks + FireRules.Grace + 1f); d.TakeOff(0); had += Eaten(d, n); Is(had < raw + 0.03f, $"{name} half eaten and burnt: {had} of {raw}"); } }
        }
        // Without a fire under it nothing cooks.
        { var v = New(4); v.LayFire(Vector3.zero); v.Caught(Fish(0), FishKind.Silver); v.PutOn(0, Fish(0)); Wait(v, 60f); Is(v.IsRaw(Fish(0)), "cold stones cook nothing"); v.Kindle(); Wait(v, 9f); Is(!v.IsRaw(Fish(0)), "until it is lit"); }

        // The stew.
        float Stewed(out int helpings, out float held, params int[] what)
        {
            var v = Lit(5); Is(v.PutPot(Pot) && !v.PutPot(Pot), "one pot"); float each = 0f;
            foreach (int n in what) { if (ItemCatalog.FishSlot(n) >= 0) v.Caught(n, ItemCatalog.Numbered(n).Id == "fish_tunny" ? FishKind.Tunny : ItemCatalog.Numbered(n).Id == "fish_snapper" ? FishKind.Snapper : FishKind.Silver); else v.Fresh(n); Is(v.IntoPot(n), "into the pot"); Is(v.Worth(n) == 0f, "and gone"); }
            Is(!v.Serve(0), "not before it is done"); Wait(v, FireRules.StewSeconds + 1f); var s = Look(v); helpings = s.Fire.Stew; Is(s.Fire.Ready(Pot) && s.Left(Pot, "pot") == helpings, "done"); Wait(v, 60f); Is(Look(v).Fire.Stew == helpings, "a stew doesn't burn"); v.TakePot(); Is(Look(v).Fire.Ready(Pot) && !v.PotTakes, "it goes with the pot");
            int had = 0; for (int k = 0; k < 12; k++) { v.Body.Food = 0.2f; if (!Use(v, Pot)) break; had++; v.StepLeg(1.2f, default, default); each += v.Body.Food - 0.2f; } Is(had == helpings, "as many as it said"); Is(Look(v).Fire.StewIn == 0, "and then it is empty");
            v.Body.Food = 0.9f; Wait(v, 100f); held = 0.9f - v.Body.Food; return each;
        }
        { float one = Stewed(out int h1, out float d1, Fish(1)), two = Stewed(out int h2, out float d2, Fish(3), Shell(ShellKind.Mussels)), all = Stewed(out int h3, out float d3, Fish(5), Shell(ShellKind.Crab), Shell(ShellKind.Mussels), Fish(3)); Console.WriteLine($"stew: one silver fish {h1} ({one:0.0}), snapper and mussels {h2} ({two:0.0}), a feast {h3} ({all:0.0}); hunger in 100 s after: {d1:0.000}, {d2:0.000}"); Is(h1 >= 1 && h2 >= 3 && h3 <= FireRules.MostStew && h3 > h2, "helpings"); Is(d2 < d1 * 0.5f, "of several things it holds longer"); }
        { var v = Lit(6); v.PutPot(Pot); v.Fresh(Shell(ShellKind.Crab)); v.IntoPot(Shell(ShellKind.Crab)); Wait(v, 30f); int h = Look(v).Fire.Stew; v.Fresh(Shell(ShellKind.Crab, 1)); Is(v.IntoPot(Shell(ShellKind.Crab, 1)), "more into a stew that is done"); Wait(v, 30f); Is(Look(v).Fire.Stew > h && Look(v).Fire.Rich, "makes more of it"); int other = -1; for (int n = Pot + 1; n < ItemCatalog.Numbers; n++) if (ItemCatalog.Numbered(n).Id == "pot") other = n; v.TakePot(); v.PutPot(other); Is(!v.PotTakes && !v.IntoPot(Shell(ShellKind.Crab, 1)), "one stew at a time"); }

        // The beds.
        IslandShape.Bigger = true; int spots = 0, fits = 0, tried = 0, bad = 0; float least = 1f;
        for (uint seed = 1; seed <= islands; seed++)
        {
            var plan = new LegPlan(seed); var v = New(seed); var s = Look(v); int beds = 0; for (int b = 0; b < FireState.Beds; b++) if (s.Fire.GrowsOn(b) > 0) { beds++; int full = s.Fire.GrowsOn(b); for (int k = 0; k < full; k++) Is(v.Gather(b), "a handful"); Is(!v.Gather(b), "and then none"); }
            Is(beds == 4, $"island {seed} has {beds} beds"); spots += beds; if (seed <= 3) { Wait(v, FireRules.Regrows + 1f); Is(Look(v).Fire.GrowsOn(0) == 1, "one grows again"); Wait(v, FireRules.Regrows * 5f); Is(Look(v).Fire.GrowsOn(0) == FireRules.Full(ShellKind.Mussels) || Look(v).Fire.GrowsOn(0) == FireRules.Full(ShellKind.Oysters), "and all in the end"); }
            // Where one can be laid: nearly anywhere along the beach, never in the water, on a rock or on a cliff.
            var shape = plan.Shape; var r = new System.Random((int)seed); int here = 0, ok = 0; for (int k = 0; k < 4000; k++) { float x = (float)(r.NextDouble() * 2 - 1) * shape.Extent, z = (float)(r.NextDouble() * 2 - 1) * shape.Extent, h = shape.Height(x, z); bool fit = FireRules.Fits(shape, new Vector3(x, h, z)); if (fit && (h < 0.5f || shape.Slope(x, z) > 17.5f) && !(shape.Under != null && shape.Under.Holds(new Vector3(x, h, z), 0.6f))) bad++; /* in the mouth of the cave its own floor counts, not the hill's */ if (h > 0.7f && h < 2f) { here++; if (fit) ok++; } } tried += here; fits += ok; least = Mathf.Min(least, ok / (float)Mathf.Max(1, here));
        }
        IslandShape.Bigger = false; Is(bad == 0, bad + " where none should be"); Is(least > 0.45f, "room along the beach: " + least); Console.WriteLine($"on {islands} islands: {spots} beds; a fire can be laid on {100f * fits / tried:0}% of the beach, {100f * least:0}% at worst");
        Console.WriteLine($"fire: {run} checks, {wrong} wrong"); return wrong == 0;
    }
}
