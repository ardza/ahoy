using System;
static class Program
{
    static int Main(string[] a)
    {
        if (a.Length > 0 && a[^1] == "bigger") { Ahoy.AtSea.IslandShape.Bigger = true; a = a[..^1]; } // the first leg goes to the bigger island
        Ahoy.AtSea.IslandShape.Overgrown = Environment.GetEnvironmentVariable("OPEN") != "1"; // growth across the gaps, whatever the switch says
        string what = a.Length > 0 ? a[0] : "all"; bool ok = true;
        if (what == "export") { IslandTests.Export(a[1], a.Length > 2 ? uint.Parse(a[2]) : 5u); return 0; }
        if (what == "wild") { ok = WildTests.Check(a.Length > 1 ? int.Parse(a[1]) : 300); if (a.Length < 3 || a[2] != "0") WildTests.Times(a.Length > 2 ? int.Parse(a[2]) : 40); Console.WriteLine(ok ? "ALL GOOD" : "PROBLEMS"); return ok ? 0 : 1; }
        if (what == "springs") { ok = SpringTests.Run(a.Length > 1 ? int.Parse(a[1]) : 40); Console.WriteLine(ok ? "ALL GOOD" : "PROBLEMS"); return ok ? 0 : 1; }
        if (what == "greens") { WildTests.Greens(a.Length > 1 ? int.Parse(a[1]) : 12); return 0; }
        if (what == "cave") return CaveTests.Check(a.Length > 1 ? int.Parse(a[1]) : 20) ? 0 : 1; // the bigger island's, whatever the switch says
        if (what == "onward") { ok = OnwardTests.Run(a.Length > 1 ? int.Parse(a[1]) : 20); Console.WriteLine(ok ? "ALL GOOD" : "PROBLEMS"); return ok ? 0 : 1; }
        if (what == "crossing") { OnwardTests.Export(a[1], a.Length > 2 ? uint.Parse(a[2]) : 5000u); return 0; }
        if (what == "wildmap") { WildTests.Export(a[1], a.Length > 2 ? uint.Parse(a[2]) : 5000u); return 0; }
        if (what == "trace")
        {
            var (h, l) = VoyageTests.Haul(7, int.Parse(a[2])); Console.WriteLine("haul " + string.Join(" ", h)); string was = ""; float wt = 0;
            var res = VoyageTests.Sail(uint.Parse(a[2]) * 7919 + 13, Enum.Parse<Style>(a[1]), 0.6f, h, l, int.Parse(a[2]), a.Length > 3 ? float.Parse(a[3]) : 30, false, v =>
            {
                string at = v.Ashore ? $"ashore {v.Stay.Find.Kind}/{v.Stay.Find.Island}" : v.Site != null ? $"site {v.Site.Find.Kind}" : "sea";
                if (at != was || v.Time - wt > 120) { Console.WriteLine($"{v.Time,5:0} {at,-28} at {v.Nav.At} v {v.Nav.SpeedThroughWater:0.0} ride {v.Ride:0.0} water {v.Body.Water:0.0}/{v.Stores.Drinks:0} food {v.Body.Food:0.0}/{v.Stores.Meals} warm {v.Body.Warmth:0.0} hurt {v.Body.Injury:0.0} boards {v.Hull.Count}+{v.Stores.Boards} {v.Now.Sky} {(v.Nav.Aground ? "aground" : "")} {(v.Site != null ? v.Site.StateName : "")}"); was = at; wt = v.Time; }
            });
            Console.WriteLine($"{res.Cause} at {res.Lived:0}; sights: " + string.Join(" ", res.Sights.ConvertAll(q => $"{q.t:0}:{q.k}"))); Console.WriteLine(string.Join(", ", res.Gains)); return 0;
        }
        if (what == "map") { for (int i = 2; i < a.Length; i++) MapExport.Write(a[1], uint.Parse(a[i])); return 0; }
        if (what == "all" || what == "fire") ok &= FireTests.Run(what == "fire" && a.Length > 1 ? int.Parse(a[1]) : 12);
        if (what == "all" || what == "body") ok &= BodyTests.Run(what == "body" && a.Length > 1 ? int.Parse(a[1]) : 300);
        if (what == "all" || what == "islands") ok &= IslandTests.Run();
        if (what == "all" || what == "logic") ok &= LogicTests.Run();
        if (what == "all" || what == "washed") { bool was = Ahoy.AtSea.IslandShape.Bigger; ok &= WashedAshore.Run(what == "washed" && a.Length > 1 ? int.Parse(a[1]) : 12); Ahoy.AtSea.IslandShape.Bigger = was; }
        if (what == "all" || what == "leg") ok &= LegTests.Run(a.Length > 1 ? int.Parse(a[1]) : 60, a.Length > 2 ? int.Parse(a[2]) : 0);
        if (what == "all" || what == "finds") ok &= ShoreFinds.Run(a.Length > 1 ? int.Parse(a[1]) : 100, a.Length > 2 ? int.Parse(a[2]) : 0) == 0;
        if (what == "all" || what == "cairns") ok &= CairnTests.Run(a.Length > 1 ? int.Parse(a[1]) : 100, a.Length > 2 ? int.Parse(a[2]) : 0) == 0;
        int n = a.Length > 1 ? int.Parse(a[1]) : 30;
        if (what == "all" || what == "voyages") ok &= VoyageTests.Run(n);
        if (what == "all" || what == "winnable") { ok &= VoyageTests.Winnable(a.Length > 1 ? n : 100); ok &= VoyageTests.Garbage(); }
        Console.WriteLine(ok ? "ALL GOOD" : "PROBLEMS"); return ok ? 0 : 1;
    }
}
