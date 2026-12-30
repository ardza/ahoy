using System;
using System.Collections.Generic;
using System.Linq;

// Emotes between two captains on every kind of line: seen on the other PC from the right moment, dances in step, claps heard once each, and every way they end.
static partial class Program
{
    static void Emoting(int seed, bool talk)
    {
        double delay = 0.01 + 0.03 * (seed % 4), jitter = 0.02 * (seed % 3), loss = 0.02 * (seed % 3); if (seed % 5 == 4) { delay = 0.12; jitter = 0.1; loss = 0.12; }
        var w = new Pair(seed + 900, "early", "early", delay, jitter, loss); string line = $"emotes {seed} ({delay * 1000:0}+{jitter * 1000:0} ms, {loss * 100:0}% lost)"; double slow = 0.4 + delay * 4 + jitter * 3 + loss * 12;
        w.For(1); foreach (var p in new[] { w.A, w.B }) { p.Do("sea"); p.Do("foot"); p.Do("emotes 1"); } w.Connect(); if (!Check(w.For(20, () => w.A["phase"] == "Together" && w.B["phase"] == "Together"), line + ": they meet")) return; w.For(1); w.A.Do("begin");
        if (!Check(w.For(110, () => w.A["state"] == "Haul" && w.B["state"] == "Haul"), line + ": to the haul")) return; w.For(1.5 + slow); w.A.Do("sail"); if (!Check(w.For(4 + slow * 2, () => w.A["state"] == "Sea" && w.B["state"] == "Sea"), line + ": out at sea")) return;
        var raft = w.A.Nums("raft"); float X = raft[0] - 200f, Z = raft[2]; string N(float f) => f.ToString("R"); void Both(string s) { w.A.Do(s); w.B.Do(s); }
        void Fresh() { foreach (var p in new[] { w.A, w.B }) { p.Do("grab 0"); p.Do("t 0"); p.Do("point 0 0"); p.Do("stick 0 0"); p.Do("menu 0"); } Both($"floor {N(Flat)}"); Both("roof 1000"); Both($"block {N(X + 40f)} -200 {N(Z)}"); w.For(0.2); w.A.Do($"put {N(X)} {N(Flat + 0.03f)} {N(Z)}"); w.B.Do($"put {N(X + 2.6f)} {N(Flat + 0.03f)} {N(Z)}"); w.For(1.2 + slow); w.A.Do("hush"); w.B.Do("hush"); }
        string Kind(string s) => s.Split(' ')[0]; float At(string s) => float.Parse(s.Split(' ')[1]);
        float Apart(float a, float b, float len) { float d = MathF.Abs(a - b) % len; return MathF.Min(d, len - d); }
        var way = new Dictionary<string, string> { ["wave"] = "0 1", ["jig"] = "1 0", ["clap"] = "0 -1", ["smooth"] = "-1 0" }; var length = new Dictionary<string, float> { ["wave"] = 2.4f, ["jig"] = 12f, ["clap"] = 5f, ["smooth"] = 9.6f };
        void Pick(Pc p, string id) { p.Do("t 1"); w.For(0.3); Check(p["wheel"] == "True", $"{line}: held, the wheel is open"); p.Do("point " + way[id]); w.For(0.1); Check(p["looks"] == "0", $"{line}: the camera stays put while choosing, {p["looks"]}"); p.Do("t 0"); p.Do("point 0 0"); }

        Fresh(); Both("emotes 0"); w.A.Do("t 1"); w.For(0.5); Check(w.A["wheel"] == "False", line + ": switched off, no wheel"); w.A.Do("t 0"); w.For(0.3 + slow); Check(Kind(w.A["emote"]) == "-" && Kind(w.B["friendemote"]) == "-", line + ": and no emote"); Both("emotes 1");
        foreach (var (me, him) in new[] { (w.A, w.B), (w.B, w.A) })
        {
            string at = $"{line}, the {me.Name}";
            foreach (var id in way.Keys)
            {
                Fresh(); Pick(me, id); bool on = w.For(0.3, () => Kind(me["emote"]) == id); double t = w.Now; Check(on, $"{at}: {id} begins, {me["emote"]}"); Check(w.For(slow + 0.5, () => Kind(him["friendemote"]) == id), $"{at}: {id} is seen by the friend, {him["friendemote"]}"); double late = w.Now - t; Check(late < slow, $"{at}: {id} is seen {late * 1000:0} ms later");
                float worst = 0; int n = 0; bool dance = id == "jig" || id == "smooth";
                w.For(id == "wave" ? 2.1 - late : 11, () => { var a = me["emote"]; var b = him["friendemote"]; if (Kind(a) == id && Kind(b) == id && w.Now - t > late + 0.1) { n++; worst = Math.Max(worst, dance ? Apart(At(a), At(b), length[id]) : Math.Abs(Apart(At(a), At(b), length[id]) - (float)late)); } return false; });
                Check(n > 10 && worst < (dance ? 0.16f : 0.2f + (float)(jitter + loss)), $"{at}: {id} runs true on the friend's PC, {worst * 1000:0} ms out over {n}"); if (talk) Console.WriteLine($"{at}: {id} seen after {late * 1000:0} ms, {worst * 1000:0} ms out");
                if (id != "wave") Check(Kind(me["emote"]) == id && Kind(him["friendemote"]) == id, $"{at}: {id} goes on until something ends it");
                me.Do("stick 0.5 0"); w.For(0.11); Check(Kind(me["emote"]) == "-", $"{at}: a step ends {id} at once"); Check(w.For(slow, () => Kind(him["friendemote"]) == "-"), $"{at}: and on the friend's PC"); me.Do("stick 0 0");
            }
            // By itself, and again with a tap.
            Fresh(); Pick(me, "wave"); w.For(0.5); Check(w.For(3, () => Kind(me["emote"]) == "-"), $"{at}: a wave ends by itself"); w.For(slow); Check(Kind(him["friendemote"]) == "-", $"{at}: for the friend too"); me.Do("t 1"); w.For(0.06); me.Do("t 0"); w.For(0.1); Check(Kind(me["emote"]) == "wave", $"{at}: a tap does it again"); Check(w.For(slow, () => Kind(him["friendemote"]) == "wave"), $"{at}: and is seen again");
            // Each clap once, on both.
            Fresh(); Pick(me, "clap"); w.For(0.3, () => Kind(me["emote"]) == "clap"); w.For(14.5 + 0.2, null); int mine = int.Parse(me["claps"]), his = int.Parse(him["claps"]); me.Do("stick 1 0"); w.For(0.5 + slow); his = int.Parse(him["claps"]); Check(mine == 9 && his == 9, $"{at}: nine claps in three rounds, {mine} here and {his} there");
            // Every way it ends.
            var ends = new (string, Action)[] { ("jumping", () => me.Do("jump")), ("grabbing", () => me.Do("grab 1")), ("being knocked over", () => me.Do("stumble")), ("the menu", () => me.Do("menu 1")), ("falling in the sea", () => Both("floor -200")) };
            foreach (var (why, act) in ends) foreach (var id in new[] { "wave", "jig" }) { Fresh(); Pick(me, id); Check(w.For(0.3, () => Kind(me["emote"]) == id), $"{at}: {id}"); w.For(0.3); act(); double from = w.Now; Check(w.For(why.StartsWith("falling") ? 0.4 : 0.11, () => Kind(me["emote"]) == "-"), $"{at}: {why} ends {id} at once"); if (why == "jumping") { float up = 0; w.For(0.4, () => { up = Math.Max(up, me.Nums("me")[1] - Flat); return false; }); Check(up > 0.5f, $"{at}: and the jump is a whole jump, {up:0.0} m"); } Check(w.For(slow, () => Kind(him["friendemote"]) == "-"), $"{at}: and {why} is seen to end it"); }
            // On the move: walking goes on with the wheel open, and it waits for them to stop.
            Fresh(); me.Do("stick 0 1"); w.For(0.5); var z = me.Nums("me")[2]; Pick(me, "jig"); w.For(0.1); Check(me.Nums("me")[2] - z > 1.2f, $"{at}: still walking with the wheel open, {me.Nums("me")[2] - z:0.0} m"); Check(Kind(me["emote"]) == "-", $"{at}: no emote on the move"); me.Do("stick 0 0"); w.For(0.1); Check(Kind(me["emote"]) == "jig", $"{at}: then it begins");
            // The menu shuts the wheel without choosing.
            Fresh(); me.Do("t 1"); w.For(0.3); me.Do("point 1 0"); w.For(0.05); me.Do("menu 1"); w.For(0.1); me.Do("t 0"); me.Do("menu 0"); w.For(0.3); Check(Kind(me["emote"]) == "-" && me["wheel"] == "False", $"{at}: the menu shuts the wheel for nothing");
        }
        // Both dancing: in step on each screen, whoever began when.
        foreach (var id in new[] { "jig", "smooth" })
        {
            Fresh(); Pick(w.A, id); w.For(1.7); Pick(w.B, id); w.For(0.5 + slow); float worst = 0; int n = 0; bool all = true;
            w.For(14, () => { foreach (var p in new[] { w.A, w.B }) { if (Kind(p["emote"]) != id || Kind(p["friendemote"]) != id) { all = false; continue; } n++; worst = Math.Max(worst, Apart(At(p["emote"]), At(p["friendemote"]), length[id])); } return false; });
            Check(all && n > 100, $"{line}: both keep doing the {id}"); Check(worst < 0.001f, $"{line}: in step to a millisecond on each screen, {worst * 1000:0.0} ms"); float across = Apart(At(w.A["emote"]), At(w.B["emote"]), length[id]); Check(across < 0.12f, $"{line}: and from one PC to the other, {across * 1000:0} ms"); if (talk) Console.WriteLine($"{line}: {id} in step to {worst * 1000:0.0} ms on a screen, {across * 1000:0} ms between them");
        }
        // Being lifted, and lifting.
        Fresh(); w.B.Do($"put {N(X + 0.9f)} {N(Flat + 0.03f)} {N(Z)}"); w.For(0.6 + slow); Pick(w.B, "jig"); w.For(0.3 + slow); Check(Kind(w.B["emote"]) == "jig", line + ": dancing next to the friend"); w.A.Do("grab 1"); w.For(1 + slow); Check(w.A["lift"] == "-", line + ": a dancer isn't there to be lifted"); w.A.Do("grab 0"); w.B.Do("stick 0.4 0"); w.For(0.05); w.B.Do("stick 0 0"); w.For(0.5 + slow); w.A.Do("grab 1"); if (Check(w.For(1 + slow, () => w.B["up"] == "True"), line + ": then up they go"))
        { foreach (var p in new[] { w.A, w.B }) { p.Do("t 1"); w.For(0.06); p.Do("t 0"); w.For(0.3); Check(Kind(p["emote"]) == "-", $"{line}: no emote for the {p.Name} while lifting"); } }
        Clean(w.A, line); Clean(w.B, line);
    }
}
