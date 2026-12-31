// The map on the line: the guest ends up with the same drawing in all weathers, for few bytes, and broken messages leave nothing mad behind.
using System;
using Ahoy.AtSea;
using Ahoy.Net;

static partial class NetTests
{
    static void ChartOnTheLine()
    {
        foreach (var sky in Weather.All)
        {
            var c = new Crewed(17, sky, 60); double wait = 2 + sky.Delay * 6 + sky.Loss * 20; var rng = new System.Random(3); var own = new IslandChart(77, false); Check(c.B.Chart == null, "no map before there is one, " + sky.Name);
            for (int k = 0; k < 40; k++) { for (int n = rng.Next(12); n > 0; n--) own.Add(rng.Next(IslandChart.Bytes), (byte)(1 << rng.Next(8))); own.Marks((byte)(k / 8), (byte)rng.Next(64), (byte)rng.Next(64)); c.For(0.3, () => c.A.ShowChart(own)); }
            c.For(wait, () => c.A.ShowChart(own)); Check(Same(own, c.B.Chart), "the same drawing on both, " + sky.Name);
            var bark = new IslandChart(77, true); bark.Add(5, 9); c.For(wait, () => c.A.ShowChart(bark)); Check(Same(bark, c.B.Chart), "a new sheet is a new sheet, " + sky.Name);
            for (int i = 0; i < IslandChart.Bytes; i++) bark.Add(i, 255); c.For(wait, () => c.A.ShowChart(bark)); Check(Same(bark, c.B.Chart), "all of it at once, " + sky.Name);
        }
        for (int g = 0; g < 16; g++)
        {
            var c = new Crewed(g, Weather.All[1]); var rng = new System.Random(g); var own = new IslandChart(5, false); bool sane = true; c.Net.Meddle = d => { if (d.Length > 0 && rng.NextDouble() < 0.2) d[rng.Next(d.Length)] = (byte)rng.Next(256); return true; };
            c.For(12, () => { own.Add(rng.Next(IslandChart.Bytes), (byte)rng.Next(256)); own.Marks(3, 4, 5); c.A.ShowChart(own); if (rng.Next(8) == 0) { var d = new byte[rng.Next(1, 560)]; rng.NextBytes(d); d[0] = (byte)Msg.Chart; if (rng.Next(2) == 0) c.Net.Host.Inject(d); else c.End.Inject(d); } var b = c.B.Chart; if (b != null) sane &= b.RaftX <= IslandChart.NoRaft; sane &= c.A.Chart == null; });
            Check(sane && c.A.World.Stage == Stage.Sea, "a broken map does no harm"); Interlocked_Add(300);
        }
    }
    static bool Same(IslandChart a, IslandChart b)
    {
        if (b == null || a.Island != b.Island || a.Bark != b.Bark || a.Found != b.Found || a.RaftX != b.RaftX || a.RaftZ != b.RaftZ) return false; for (int i = 0; i < IslandChart.Bytes; i++) if (a[i] != b[i]) return false; return true;
    }
}
