// Every island has enough of what a raft of logs is made of. Only the ground is worked out, so it is quick.
using System;
using System.Linq;
using Ahoy;
using Ahoy.AtSea;

static partial class Program
{
    static void Enough(int seeds, int from)
    {
        int logs = 99, vines = 99;
        for (int s = from; s < from + seeds; s++)
        {
            var plan = new LegPlan((uint)(s * 7919 + 17)); var shore = new LegShore(plan, ItemCatalog.All.Select((_, i) => i).Where(i => (i + s) % 3 != 0).ToList()); shore.Work(System.Diagnostics.Stopwatch.StartNew(), 1e9); var beach = LegFire.Beach(plan, shore); var v = LegMaking.Places(plan, shore); string at = $"seed {s} ({plan.Shape.Kind})";
            Check(beach.Count >= 5, $"{at}: {beach.Count} places for logs"); Check(v.Count >= ItemCatalog.Vines + 1, $"{at}: {v.Count} for vines"); logs = Math.Min(logs, beach.Count); vines = Math.Min(vines, v.Count);
            for (int i = 0; i < v.Count; i++) for (int k = 0; k < i; k++) Check((v[i] - v[k]).magnitude > 1.4f, $"{at}: two vines in one place");
        }
        Console.WriteLine($"{seeds} islands: at least {logs} places for logs, {vines} for vines");
    }
}
