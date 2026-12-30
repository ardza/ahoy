using System;
using System.Collections.Generic;
using System.Linq;

// Two captains ashore lifting each other, on every kind of line, each of them as the one below, and every way it can end.
static partial class Program
{
    const float Up = 1.35f, Flat = 3f;
    static float Off(float[] a, float[] b, float up) => a.Length < 3 || b.Length < 3 ? 99 : MathF.Sqrt((a[0] - b[0]) * (a[0] - b[0]) + (a[1] - b[1] - up) * (a[1] - b[1] - up) + (a[2] - b[2]) * (a[2] - b[2]));

    static void Lifts(int seed, bool talk)
    {
        double delay = 0.01 + 0.03 * (seed % 4), jitter = 0.02 * (seed % 3), loss = 0.02 * (seed % 3); if (seed % 5 == 4) { delay = 0.12; jitter = 0.1; loss = 0.12; }
        var w = new Pair(seed + 700, "early", "early", delay, jitter, loss); string line = $"lift {seed} ({delay * 1000:0}+{jitter * 1000:0} ms, {loss * 100:0}% lost)"; double slow = 0.3 + delay * 4 + jitter * 3 + loss * 12;
        w.For(1); foreach (var p in new[] { w.A, w.B }) { p.Do("sea"); p.Do("foot"); } w.A.Do("name Ana"); if (seed % 2 == 0) w.B.Do("name <Bo>"); string bo = seed % 2 == 0 ? "Bo|Bo|True" : "|Your friend|False"; w.Connect(); if (!Check(w.For(20, () => w.A["phase"] == "Together" && w.B["phase"] == "Together"), line + ": they meet")) return; w.For(1); Check(w.A["called"] == bo && w.B["called"] == "Ana|Ana|True", $"{line}: they know each other's names, {w.A["called"]} {w.B["called"]}"); w.A.Do("begin");
        bool ToSea() { bool h = w.For(110, () => w.A["state"] == "Haul" && w.B["state"] == "Haul"); w.For(1.5 + slow); w.A.Do("sail"); return Check(h && w.For(4 + slow * 2, () => w.A["state"] == "Sea" && w.B["state"] == "Sea"), $"{line}: out at sea, {w.A["state"]} {w.B["state"]}"); }
        if (!ToSea()) return;
        // Level ground, well away from the island, with nothing on it but what is put there.
        var raft = w.A.Nums("raft"); float X = raft[0] - 200f, Z = raft[2]; string N(float f) => f.ToString("R"); void Both(string s) { w.A.Do(s); w.B.Do(s); }
        bool level = true, moving = false; string step = "", under = null; void Watch()
        {
            if (moving) return;
            foreach (var p in new[] { w.A, w.B })
            {
                if (p["state"] != "Sea") continue; var me = p.Nums("me"); float g = p.Num("ground"); if (me[1] < g - 0.12f && p["swims"] == "False") under ??= $"{p.Name} {me[1] - g:0.00} m under, {p["lift"]}, up {p["up"]}, hauling {p["hauling"]} at {me[0] - X:0.00} {me[2] - Z:0.00}, {step}";
                var f = p.Nums("friend"); if (f.Length == 3 && level && f[1] < p.Num("friendground") - 0.45f && f[1] > -50f) under ??= $"the friend {f[1] - p.Num("friendground"):0.00} m under on the {p.Name}'s PC, {p["lift"]}";
            }
        }
        void Stand(Pc p, float x, float z, float y = Flat) => p.Do($"put {N(X + x)} {N(y + 0.03f)} {N(Z + z)}");
        void Fresh(float apart = 0.9f) { moving = true; foreach (var p in new[] { w.A, w.B }) { p.Do("grab 0"); p.Do("stick 0 0"); } Both($"floor {N(Flat)}"); Both("roof 1000"); Both($"block {N(X + 40f)} -200 {N(Z)}"); w.For(0.3 + slow, null); Stand(w.A, 0f, 0f); Stand(w.B, apart, 0f); w.For(0.6 + slow); moving = false; }
        w.Each = Watch;

        // Switched off, there is no such thing.
        Fresh(); Both("nolift"); Both("grab 1"); w.For(1 + slow * 2); Check(w.A["lift"] == "-" && w.B["lift"] == "-" && w.A["up"] == "False" && w.B["up"] == "False", line + ": nothing happens with the switch off"); Both("grab 0"); Both("foot");

        foreach (bool host in new[] { true, false })
        {
            var low = host ? w.A : w.B; var high = host ? w.B : w.A; string at = $"{line}, the {low.Name} below"; int n = host ? 0 : 1;
            bool Lift(string why) { step = low.Name + " " + why; low.Do("grab 1"); bool ok = w.For(1 + slow * 2, () => high["up"] == "True" && low["lift"] == "Shoulders " + n); double t = w.Now; w.For(0.5 + slow); return Check(ok && high["up"] == "True", $"{at}: {why}: up, {low["lift"]} / {high["lift"]}, asked {low["asked"]}, up {high["up"]}"); }
            void Over(string why, double within = 0)
            {
                Check(w.For(1 + slow * 2 + within, () => low["lift"] == "-" && high["lift"] == "-" && high["up"] == "False" && low["up"] == "False"), $"{at}: {why} ends it on both, {low["lift"]} / {high["lift"]}, up {high["up"]}"); low.Do("grab 0"); high.Do("grab 0"); w.For(1.2 + slow);
                foreach (var (p, o) in new[] { (low, high), (high, low) }) { Check(p["swims"] == "True" || MathF.Abs(p.Nums("me")[1] - p.Num("ground")) < 0.12f, $"{at}: after {why} the {p.Name} stands on the ground, {p.Nums("me")[1] - p.Num("ground"):0.00}"); if (o["friend"] != "") Check(Off(o.Nums("friend"), p.Nums("me"), 0f) < (p["swims"] == "True" ? 0.45f : 0.25f), $"{at}: after {why} the {p.Name} is seen where they are, {Off(o.Nums("friend"), p.Nums("me"), 0f):0.00} m off"); }
            }

            // Up, and about.
            Fresh(); Check(low["reaches"] == "2.3", at + ": reaches " + low["reaches"] + " from the ground"); if (!Lift("standing together")) { low.Do("grab 0"); continue; } Check(high["reaches"] == "4.0", at + ": reaches " + high["reaches"] + " from up there");
            float worstLow = 0, worstHigh = 0, jerkLow = 0, jerkHigh = 0, fast = 0; float[] l0 = null, h0 = null, vl = null, vh = null; double tl = 0, th = 0; double turn = 0; var rng = new Random(seed); var from = low.Nums("me"); double nl = low.Next, nh = high.Next;
            w.Each = () =>
            {
                Watch(); if (high["up"] != "True") return; if (w.Now > turn) { turn = w.Now + 0.4 + rng.NextDouble(); double a = rng.NextDouble() * 6.283; low.Do($"stick {N((float)Math.Sin(a))} {N((float)Math.Cos(a))}"); high.Do($"stick {N((float)Math.Cos(a))} 0"); }
                void See(Pc p, string who, string on, ref float worst, ref float jerk, ref float[] was, ref float[] v, ref double then, ref double next, bool own)
                {
                    if (p.Next == next) return; float dt = (float)(own ? p.Next - next : w.Now - then); next = p.Next; var q = p.Nums(who); worst = Math.Max(worst, Off(q, p.Nums(on), Up));
                    if (was != null && dt > 0.008f && dt < 0.03f) { var u = new[] { (q[0] - was[0]) / dt, (q[1] - was[1]) / dt, (q[2] - was[2]) / dt }; fast = Math.Max(fast, MathF.Sqrt(u[0] * u[0] + u[2] * u[2])); if (v != null) jerk = Math.Max(jerk, Off(u, v, 0f)); v = u; } else v = null; was = q; then = w.Now;
                }
                See(low, "friend", "me", ref worstLow, ref jerkLow, ref l0, ref vl, ref tl, ref nl, true); See(high, "me", "friend", ref worstHigh, ref jerkHigh, ref h0, ref vh, ref th, ref nh, false);
            };
            w.For(12); w.Each = Watch; Both("stick 0 0"); Check(high["up"] == "True", at + ": still up there after a walk"); var now = low.Nums("me"); if (talk) Console.WriteLine($"{at}: walked about at up to {fast:0.0} m/s; on the shoulders to within {worstLow * 100:0.0} cm below and {worstHigh * 100:0.0} above; speed changes by at most {jerkLow:0.00} and {jerkHigh:0.00} m/s in a frame");
            Check(worstLow < 0.02f && worstHigh < 0.02f, $"{at}: they stay on the shoulders on both PCs, {worstLow:0.000} {worstHigh:0.000}"); Check(jerkLow < 1.5f && jerkHigh < (loss > 0.1 ? 2.5f : 1.5f), $"{at}: without jolts, {jerkLow:0.00} {jerkHigh:0.00}"); Check(fast > 1.5f && fast < 3.6f, $"{at}: at a slow walk, {fast:0.0}");
            low.Do("grab 0"); Over("letting go");

            // Every other way it ends.
            var ways = new (string, Action)[] { ("the one below jumping", () => low.Do("jump")), ("the lifted one jumping", () => high.Do("jump")), ("the one below stumbling", () => low.Do("stumble")), ("the lifted one stumbling", () => high.Do("stumble")), ("the one below opening the menu", () => low.Do("menu 1")), ("the lifted one opening the menu", () => high.Do("menu 1")), ("the one below being put elsewhere", () => Stand(low, 6f, 6f)), ("the lifted one being put elsewhere", () => Stand(high, -6f, 6f)) };
            foreach (var (why, act) in ways) { Fresh(); if (Lift(why)) { act(); Over(why); } Both("menu 0"); }
            // Letting go before it has properly begun, and at once after.
            foreach (double soon in new[] { 0.0, 0.05, 0.15, 0.3 }) { Fresh(); low.Do("grab 1"); w.For(soon); low.Do("grab 0"); w.For(slow); Over($"letting go after {soon} s"); }
            // Into the sea, and onto the raft.
            Fresh(); if (Lift("falling in")) { Both("floor -200");
                // Some voyages have the island's own shallows here: then they stand in them, and nothing ends.
                w.For(0.3); w.For(3, () => low["swims"] == "True" || low["grounded"] == "True"); if (low["swims"] == "True") Over("falling in"); else { w.For(1 + slow); Check(low["lift"] != "-" && high["up"] == "True", $"{at}: standing in the shallows ends nothing, {low["lift"]}"); low.Do("grab 0"); Over("the shallows"); }
                 moving = true; Both($"floor {N(Flat)}"); }
            Fresh(); if (Lift("boarding the raft")) { var r = low.Nums("raft"); Both("floor -200"); low.Do($"put {N(r[0])} {N(r[1] + 0.02f)} {N(r[2])}"); Check(w.For(1 + slow * 2, () => low["lift"] == "-" && high["lift"] == "-" && high["up"] == "False"), at + ": getting on the raft ends it"); Check(low["onraft"] == "True", at + ": and they are on it"); low.Do("grab 1"); w.For(1); Check(low["lift"] == "-", at + ": nobody is lifted from the raft"); }
            // Both at once.
            Fresh(); w.A.Do("grab 1"); w.B.Do("grab 1"); w.For(1 + slow * 2); Check(w.A["lift"] == w.B["lift"] && w.A["lift"].StartsWith("Shoulders") && (w.A["up"] == "True") != (w.B["up"] == "True"), $"{at}: both reaching out at once, one goes up: {w.A["lift"]} / {w.B["lift"]}, {w.A["up"]} {w.B["up"]}"); w.A.Do("grab 0"); w.B.Do("grab 0"); Over("both letting go");
            // Too far, and no room.
            Fresh(2.5f); low.Do("grab 1"); w.For(1 + slow); Check(low["lift"] == "-", at + ": not from two metres off"); Fresh(); Both($"block {N(X)} -200 {N(Z)}"); Both($"roof {N(Flat + 2.6f)}"); low.Do("grab 1"); w.For(1 + slow); Check(low["lift"] == "-", at + ": not under a low branch");
            Fresh(); Both($"block {N(X + 5f)} -200 {N(Z)}"); Both($"roof {N(Flat + 2.6f)}"); if (Lift("a branch ahead")) { low.Do("stick 1 0"); w.For(4); Check(low["lift"] == "Shoulders " + n && low.Nums("me")[0] < X + 3.6f && low.Nums("me")[0] > X + 2f, $"{at}: stops short of a low branch with somebody up there, {low["lift"]} at {low.Nums("me")[0] - X:0.0}"); low.Do("grab 0"); low.Do("stick 0 0"); Over("a branch"); }

            // The flat-topped rock: too high alone, not for two. Then the other after them.
            float rock = Flat + 2.9f; void Rock() { Fresh(); Both($"block {N(X + 3f)} {N(rock)} {N(Z)}"); }
            Rock(); Stand(high, 1.05f, 0f); w.For(0.3); high.Do("stick 1 0"); float most = 0; for (int i = 0; i < 5; i++) { high.Do("jump"); w.For(1.2, () => { most = Math.Max(most, high.Nums("me")[1] - Flat); return false; }); } Check(high.Nums("me")[1] < rock - 0.5f, $"{at}: nobody gets onto the rock alone, {most:0.0} m up"); high.Do("stick 0 0");
            Rock(); Stand(low, 1.0f, 0f); Stand(high, 0.2f, 0f); w.For(slow + 0.5);
            if (Lift("at the rock"))
            {
                high.Do("stick 1 0"); high.Do("jump"); w.For(1.5, () => high["grounded"] == "True"); high.Do("stick 0 0"); w.For(0.5); high.Do("stick 0 0"); low.Do("grab 0"); w.For(slow); var up = high.Nums("me"); Check(MathF.Abs(up[1] - rock) < 0.1f, $"{at}: from the shoulders onto the rock, {up[1] - Flat:0.0} m up"); Check(low["lift"] == "-", at + ": and that was that");
                Stand(high, 1.95f, 0f, rock); w.For(slow + 0.5); high.Do("grab 1"); bool drawn = w.For(1.5 + slow * 2, () => low["hauling"] == "True"); Check(drawn, $"{at}: takes hold from above, {high["lift"]} / {low["lift"]}, asked {high["asked"]}, {high["me"]} / {high["friend"]}"); w.For(0.3 + slow); Check(w.For(2 + slow, () => high["lift"] == "-" && low["lift"] == "-"), at + ": and that ends by itself"); w.For(slow);
                Check(MathF.Abs(low.Nums("me")[1] - rock) < 0.1f && MathF.Abs(high.Nums("friend")[1] - rock) < 0.15f, $"{at}: both on the rock, {low.Nums("me")[1] - Flat:0.0} m up"); high.Do("grab 0");
                // Let go of half way, by either.
                foreach (bool from_ in new[] { true, false }) { Stand(low, 1.0f, 0f); w.For(slow + 0.5); high.Do("grab 1"); w.For(2 + slow * 2, () => low["hauling"] == "True"); w.For(0.15); if (from_) high.Do("grab 0"); else low.Do("jump"); w.For(1.5 + slow * 2); float y = low.Nums("me")[1]; Check(MathF.Abs(y - Flat) < 0.12f || MathF.Abs(y - rock) < 0.1f, $"{at}: let go of on the way up they are down again, or up: {y - Flat:0.0}"); Check(low["lift"] == "-" && high["lift"] == "-", at + ": and nobody has hold of anybody"); high.Do("grab 0"); }
            }
            Clean(w.A, at); Clean(w.B, at);
        }
        // Uphill and down on the island itself.
        Fresh(); var hill = w.A["hill"].Split(' '); if (hill.Length == 3) { Both("floor -200"); level = false; float hx = float.Parse(hill[0]), hy = float.Parse(hill[1]), hz = float.Parse(hill[2]); w.A.Do($"put {N(hx)} {N(hy + 0.3f)} {N(hz)}"); w.B.Do($"put {N(hx + 0.6f)} {N(hy + 0.5f)} {N(hz)}"); w.For(1 + slow); w.A.Do("grab 1"); w.For(1.5 + slow * 2); bool on = Check(w.B["up"] == "True", $"{line}: lifted on a slope, {w.A["lift"]}, {w.A["me"]} / {w.A["friend"]}"); if (on) { w.A.Do("stick 1 0"); w.For(2); w.A.Do("stick 0 1"); w.For(2); Check(Off(w.B.Nums("me"), w.B.Nums("friend"), Up) < 0.02f || w.B["up"] == "False", line + ": over uneven ground"); } w.A.Do("grab 0"); w.For(2 + slow); foreach (var p in new[] { w.A, w.B }) Check(p["grounded"] == "True" && p.Nums("me")[1] > p.Num("ground") - 0.1f || p["swims"] == "True", $"{line}: the {p.Name} on the slope, {p.Nums("me")[1] - p.Num("ground"):0.00} m above it"); level = true; }

        // The run ends, the line goes, somebody leaves: with one of them up there each time.
        foreach (string end in new[] { "restart", "title", "cut", "leave" }) foreach (bool host in new[] { true, false })
        {
            var low = host ? w.A : w.B; var high = host ? w.B : w.A; string at = $"{line}, {end} with the {high.Name} up there"; Fresh(); low.Do("grab 1"); if (!Check(w.For(1 + slow * 2, () => high["up"] == "True"), at + ": up")) continue; w.For(0.5);
            if (end == "restart" || end == "title")
            {
                w.A.Do(end); w.For(0.5 + slow * 2); Check(w.A["lift"] == "-" && w.B["lift"] == "-" && w.A["up"] == "False" && w.B["up"] == "False", $"{at}: nobody is, afterwards: {w.A["up"]} {w.B["up"]}"); Both("grab 0"); Both("floor -200"); if (end == "title") { w.For(1); w.A.Do("begin"); w.For(slow * 2); } Clean(w.A, at); Clean(w.B, at); if (!ToSea()) return; raft = w.A.Nums("raft"); X = raft[0] - 200f; Z = raft[2];
                continue;
            }
            if (end == "cut") w.Cut(); else w.B.Do("leave"); var there = host ? w.A : w.A; bool freed = w.For(end == "cut" ? 1.6 : 0.6 + slow, () => w.A["lift"] == "-" && w.A["up"] == "False" && (end != "cut" || w.B["up"] == "False" && w.B["lift"] == "-")); Check(freed, $"{at}: the host is free of it, {w.A["lift"]} {w.A["up"]}"); if (end == "cut") Check(w.B["up"] == "False" && w.B["lift"] == "-", $"{at}: and so is the guest, {w.B["lift"]} {w.B["up"]}");
            w.For(2); Check(w.A["state"] == "Sea" && MathF.Abs(w.A.Nums("me")[1] - Flat) < 0.12f, $"{at}: the host stands on the ground, {w.A.Nums("me")[1] - Flat:0.00}"); w.For(end == "cut" ? 9 : 1); Check(w.B["state"] == "Title" && w.B["up"] == "False", $"{at}: the guest is at the menu, {w.B["state"]}"); Check(w.B["called"] == "Ana|Ana|True" && w.A["called"] == bo, $"{at}: whoever has gone still has a name, {w.A["called"]} {w.B["called"]}"); Both("grab 0"); w.B.Do("menu 0");
            moving = true; /* whoever comes back stands on the raft, under the level ground */ if (end == "cut") w.Rejoin(); else w.B.Do("join"); Check(w.For(15 + slow * 2, () => w.B["state"] == "Sea"), $"{at}: and comes back, {w.B["phase"]} {w.B["state"]}"); w.For(1); Clean(w.A, at); Clean(w.B, at);
        }
        Fresh(); w.A.Do("grab 1"); w.For(1 + slow * 2); Check(w.B["up"] == "True", line + ": and it still works at the end of all that"); w.A.Do("leave"); w.For(1 + slow); Check(w.B["state"] == "Title" && w.B["up"] == "False" && w.B["lift"] == "-", $"{line}: the host leaves with the guest up there, {w.B["state"]} {w.B["up"]}");
        Check(under == null, $"{line}: nobody is ever in the ground: {under}"); Clean(w.A, line); Clean(w.B, line);
    }
}
