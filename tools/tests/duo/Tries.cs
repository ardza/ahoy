// Two PCs that try out different things don't get together, and are told why. "DuoTests try".
static partial class Program
{
    static void Tries()
    {
        // The pretend line never hangs up, so the host may still be greeting; NetTests sees him go back to waiting.
        foreach (var (a, b) in new[] { (0, 0), (2, 0), (0, 4), (1, 3), (2, 2), (7, 7), (16, 0), (16, 16), (32, 0), (32, 32), (512, 0), (512, 512) })
        {
            var w = new Pair(41 + a * 8 + b, "early", "early", 0.03, 0.01, 0.01); w.For(1); w.A.Do("try " + a); w.B.Do("try " + b); w.Connect(); bool met = w.For(12, () => w.A["phase"] == "Together" && w.B["phase"] == "Together"); string at = $"host tries {a}, guest {b}";
            Check(met == (a == b), $"{at}: {(met ? "they meet" : "they don't meet")}"); if (a != b) Check(w.B["ended"] == "Trying" && (w.A["phase"] == "Waiting" || w.A["phase"] == "Greeting"), $"{at}: {w.B["ended"]}, the host is {w.A["phase"]}"); Clean(w.A, at); Clean(w.B, at);
        }
    }
}
