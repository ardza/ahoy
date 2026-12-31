// Two PCs that try out different things don't get together, and are told why. "DuoTests try".
static partial class Program
{
    static uint No(uint t) => t << 16;
    static void Tries()
    {
        // The pretend line never hangs up, so the host may still be greeting; NetTests sees him go back to waiting.
        foreach (var (a, b) in new (uint, uint)[] { (0u, 0u), (2, 0), (0, 64), (1, 3), (2, 2), (7, 2), (16, 0), (512, 1024), (0, No(512)), (No(1024), No(1024)), (No(2), 2), (No(256), No(512)), (No(16), 16), (No(2048), 0), (2048, 0), (No(2048), No(2048)), (No(2048), 2) })
        {
            // What is in the game anyway makes no difference to ask for; the shark every time, a quicker start, and whatever is left out do.
            const uint Counts = 2 | 64 | 128 | 0xFFFF0000u; bool same = (a & Counts) == (b & Counts);
            var w = new Pair(41 + (int)(a % 97) * 8 + (int)(b % 89), "early", "early", 0.03, 0.01, 0.01); w.For(1); w.A.Do("try " + a); w.B.Do("try " + b); w.Connect(); bool met = w.For(12, () => w.A["phase"] == "Together" && w.B["phase"] == "Together"); string at = $"host tries {a}, guest {b}";
            Check(met == same, $"{at}: {(met ? "they meet" : "they don't meet")}"); if (!same) Check(w.B["ended"] == "Trying" && (w.A["phase"] == "Waiting" || w.A["phase"] == "Greeting"), $"{at}: {w.B["ended"]}, the host is {w.A["phase"]}"); Clean(w.A, at); Clean(w.B, at);
        }
    }
}
