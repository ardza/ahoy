using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;

/// One PC: its own copy of the game's code, and so its own statics.
sealed class Pc
{
    sealed class Room : AssemblyLoadContext { public Room() : base(true) { } protected override Assembly Load(AssemblyName n) => null; }
    readonly Action<double> _frame; readonly Func<string, string> _get; readonly Action<string> _do; readonly Func<string> _errors; public readonly string Name; public double Next, Step; public readonly List<string> Bad = new List<string>();
    public Pc(string name, int seed, double clock, double step, Func<bool> there, Func<byte[], int> read, Action<byte[], int, bool> write)
    {
        Name = name; Step = step; var side = new Room().LoadFromAssemblyPath(typeof(Program).Assembly.Location).GetType("Side"); T Of<T>(string m) where T : Delegate => (T)Delegate.CreateDelegate(typeof(T), side.GetMethod(m));
        _frame = Of<Action<double>>("Frame"); _get = Of<Func<string, string>>("Get"); _do = Of<Action<string>>("Do"); _errors = Of<Func<string>>("Errors"); side.GetMethod("Boot").Invoke(null, new object[] { seed, clock, there, read, write });
    }
    public string this[string what] => _get(what); public float Num(string what) => float.Parse(_get(what)); public float[] Nums(string what) => _get(what).Split(' ').Select(float.Parse).ToArray(); public void Do(params string[] what) { foreach (var w in what) _do(w); }
    public void Frame(double dt) { _frame(dt); var e = _errors(); if (e != "" && Bad.Count < 5) Bad.Add(e.Length > 900 ? e.Substring(0, 900) : e); }
}

/// The two of them and the line between.
sealed class Pair
{
    readonly List<(double at, byte[] data)>[] _in = { new List<(double, byte[])>(), new List<(double, byte[])>() }; readonly double[] _last = new double[2]; readonly Random _rng; public double Delay, Jitter, Loss, Now; bool _joined; public readonly Pc A, B; public Action Each = () => { };
    public Pair(int seed, double stepA, double stepB) { _rng = new Random(seed); A = new Pc("host", seed, 12.3, stepA, () => _joined, b => Read(0, b), (d, n, r) => Write(1, d, n, r)); B = new Pc("guest", seed + 1, 871.9, stepB, () => _joined, b => Read(1, b), (d, n, r) => Write(0, d, n, r)); }
    int Read(int me, byte[] into) { var q = _in[me]; int k = -1; for (int i = 0; i < q.Count; i++) if (q[i].at <= Now && (k < 0 || q[i].at < q[k].at)) k = i; if (k < 0) return 0; var d = q[k].data; q.RemoveAt(k); d.CopyTo(into, 0); return d.Length; }
    void Write(int to, byte[] d, int n, bool sure) { double at = Now + Delay + _rng.NextDouble() * Jitter; if (sure) { while (_rng.NextDouble() < Loss) at += 0.2; _last[to] = at = Math.Max(at, _last[to] + 1e-6); } else if (_rng.NextDouble() < Loss) return; _in[to].Add((at, d.AsSpan(0, n).ToArray())); }
    public void Connect() { A.Do("host"); B.Do("join"); _joined = true; }
    public bool For(double seconds, Func<bool> until = null) { double end = Now + seconds; while (Now < end) { var p = A.Next <= B.Next ? A : B; Now = p.Next; double dt = p.Step * (0.8 + 0.4 * _rng.NextDouble()); p.Next += dt; p.Frame(dt); Each(); if (until != null && until()) return true; } return until == null; }
}

static class Program
{
    static int _checks, _wrong; static bool Check(bool ok, string what) { _checks++; if (!ok && ++_wrong <= 60) Console.WriteLine("WRONG " + what); return ok; }
    static float Far(float[] a, float[] b) => MathF.Sqrt((a[0] - b[0]) * (a[0] - b[0]) + (a[2] - b[2]) * (a[2] - b[2]));
    static Pair w; static double Slow => 0.35 + w.Delay * 4 + w.Jitter * 3 + w.Loss * 10; static readonly Random Rng = new Random(4); static readonly List<double> Took = new List<double>(), Stood = new List<double>();
    static string How(Pc on, int who) => on["both"].Split(' ')[who]; static bool Is(int who, string s) => How(w.A, who).StartsWith(s) && How(w.B, who).StartsWith(s); static Pc P(int who) => who == 0 ? w.A : w.B;

    static int Main(string[] args)
    {
        var steps = new[] { (1 / 60d, 1 / 47d), (1 / 144d, 1 / 30d), (1 / 30d, 1 / 120d) }; var lines = new[] { (0.01, 0.0, 0.0), (0.04, 0.02, 0.02), (0.12, 0.1, 0.12) };
        int from = args.Length > 0 ? int.Parse(args[0]) : 0, to = args.Length > 1 ? int.Parse(args[1]) : 3; bool talk = args.Length > 2;
        for (int run = from; run < to; run++)
        {
            w = new Pair(run * 7 + 3, steps[run % 3].Item1, steps[run % 3].Item2); (w.Delay, w.Jitter, w.Loss) = lines[run / 3 % 3]; if (run < 3) (w.Delay, w.Jitter, w.Loss) = lines[run]; string line = $"[{run}: {w.Delay * 1000:0}+{w.Jitter * 1000:0} ms, {w.Loss * 100:0}% lost]"; if (!Out(line)) continue;
            string only = Environment.GetEnvironmentVariable("ONLY") ?? "places hands interrupted moment"; if (only.Contains("places")) Places(line, talk); if (only.Contains("hands")) Hands_(line); if (only.Contains("interrupted")) Interrupted(line); if (only.Contains("moment")) SameMoment(line, talk); foreach (var p in new[] { w.A, w.B }) foreach (var e in p.Bad) Check(false, $"{line} {p.Name}: {e}");
        }
        Took.Sort(); Stood.Sort(); if (Took.Count > 0) Console.WriteLine($"got up {Took.Count} times: {Took[Took.Count / 2]:0.0} s from the press, {Took[0]:0.0}-{Took[^1]:0.0}; in place for it after {Stood[Stood.Count / 2]:0.0} s, {Stood[^1]:0.0} at most");
        Console.WriteLine($"friend: {_checks} checks, {_wrong} wrong"); return _wrong == 0 ? 0 : 1;
    }

    static bool Out(string line)
    {
        foreach (var p in new[] { w.A, w.B }) p.Do("rules"); w.For(1); w.Connect(); if (!Check(w.For(20, () => w.A["phase"] == "Together" && w.B["phase"] == "Together"), line + " they meet")) return false; w.For(1); w.A.Do("begin");
        if (!Check(w.For(30, () => w.A["state"] == "Scramble" && w.B["state"] == "Scramble"), line + " on the ship")) return false; w.For(1); w.A.Do("away"); w.B.Do("away"); w.For(1 + Slow); w.A.Do("finish"); if (!Check(w.For(20, () => w.A["state"] == "Haul" && w.B["state"] == "Haul"), $"{line} off the ship: {w.A["state"]} {w.B["state"]}")) return false; w.For(2);
        w.A.Do("sail"); if (!Check(w.For(12, () => w.A["state"] == "Sea" && w.B["state"] == "Sea"), $"{line} at sea: {w.A["state"]} {w.B["state"]}")) return false; w.A.Do("ashore"); w.B.Do("ashore"); w.For(1 + Slow); return Check(w.For(90, () => w.A["ready"] == "True"), $"{line} the island is there: {w.A["ready"]} {w.B["ready"]}") && Check(w.B["both"] == "Up/None Up/None", line + " and bodies");
    }

    /// One goes down at this place; the other is some way off, holding things, with this in front of them.
    static bool Lay(string at, string place, int k, int who, bool pad, double round, params string[] holds)
    {
        var me = P(who); var other = P(1 - who); foreach (var p in new[] { me, other }) p.Do("let", "stay", "look", "stick 0 0", "menu 0", "below " + (place == "cave" ? 1 : 0)); w.For(0.3); Pad(me, !pad); Pad(other, pad); w.A.Do("well"); foreach (var p in new[] { me, other }) p.Do("empty"); w.For(0.6 + Slow); if (!Check(Is(0, "Up") && Is(1, "Up") && !w.A["both"].Contains("limps"), $"{at}: sound before it: {w.A["both"]}")) return false;
        if (place == "raft") { me.Do($"board {(k % 2 == 0 ? 0.6 : -0.5)} {(k % 3 - 1) * 0.5} {k * 77 % 360}"); other.Do($"board {(k % 2 == 0 ? -1.4 : 1.4)} {(k % 3 - 1) * -0.8} 0"); }
        else
        {
            string spot = w.A["spot " + place + " " + k * 5]; if (spot == "") spot = w.A["spot " + place + " 0"]; if (!Check(spot != "", at + ": no such place")) return false; var s = spot.Split(' ').Select(float.Parse).ToArray(); float far = place == "cave" ? 1.9f : 4.2f; double a = round * Math.PI / 180;
            me.Do($"place {spot} {k * 77 % 360}"); w.For(0.8 + Slow); other.Do($"stand {spot} {far} {round}");
        }
        w.For(0.8); if (holds.Length > 0) { w.A.Do("bring " + string.Join(" ", holds)); w.For(0.6 + Slow); other.Do("take " + string.Join(" ", holds)); } w.For(1.2 + Slow); w.A.Do("well"); w.For(0.3 + Slow); string by = new[] { "Fall", "Shark", "Need" }[k % 3]; me.Do("fell Down " + by); foreach (var p in new[] { me, other }) p.Do("fresh"); if (!Check(w.For(2 + Slow * 2, () => Is(who, "Down")), $"{at}: down: {w.A["both"]} | {w.B["both"]}")) return false; w.For(0.5); return true;
    }
    static void Pad(Pc p, bool pad) { p.Do("pad " + (pad ? 1 : 0)); w.For(0.05); p.Do("rested"); if (!pad) { p.Do("hold grab"); w.For(0.05); p.Do("let"); } w.For(0.1); }
    static bool Walk(string at, int who, float near = 1.6f) { var other = P(1 - who); other.Do("go " + near); bool there = w.For(6, () => other["went"] == "False"); other.Do("stay"); w.For(0.4); return Check(there && other["beside"] == "True", $"{at}: gets there, {Far(other.Nums("me"), other.Nums("friend")):0.0} m off, {other["act"]}, {there} {other["beside"]} {w.A["both"]} | {w.B["both"]}, {string.Join(" ", other.Nums("me").Concat(other.Nums("friend")).Concat(P(who).Nums("me")).Select(x => x.ToString("0.0")))}, {other["acts"]}, {P(who)["acts"]}, wet {other["wet"]}"); }

    /// Holds the button until the friend is on the way up, and goes on holding for a while, as people do.
    static bool Hold(string at, int who, bool wet, bool salts, string saw, float turned = 0f)
    {
        var me = P(who); var other = P(1 - who); string button = wet ? "pee" : "use", had = other["holds"], left = w.A["left"]; other.Do("fresh"); other.Do("look " + turned); w.For(0.5); string words = other["words"], focus = other["focus"];
        Check(words == (salts ? "Smelling salts" : "Slap awake"), $"{at}: what Use would do: {words}"); if (turned == 0f) Check(focus == "Pee on them" && other["can"] == "True", $"{at}: the prompt over them: {focus}");
        other.Do("hold " + button); double from = w.Now, stood = -1; float ring = 0f; string bad = null; bool up = w.For(9 + Slow * 3, () => { float r = other.Num("ring"); if (r < ring - 0.13f && ring < 0.96f && !Is(who, "Rising")) bad ??= $"the ring fell from {ring:0.00} to {r:0.00}"; ring = r; float off = other.Num("off"); if (stood < 0 && off >= 0f && off < 0.45f) stood = w.Now - from; return Is(who, "Rising"); }); double took = w.Now - from;
        if (!Check(up, $"{at}: up by holding {button}: {w.A["both"]} | {w.B["both"]}, {other["acts"]}, {Far(other.Nums("me"), other.Nums("friend")):0.0} m, grounded {other["grounded"]}, words {other["words"]}, {other["why"]}")) { other.Do("let"); return false; }
        Check(How(w.A, who).StartsWith("Rising/" + (wet ? "Wet" : salts ? "Salts" : "Dry")), $"{at}: the way they chose: {w.A["both"]}"); double must = wet || !salts ? 4.8 : 2.6; Check(took > must - 0.3 && took < must + 0.4 + Slow * 2, $"{at}: took {took:0.0} s"); Check(bad == null, $"{at}: {bad}"); Check(other.Num("most") > 0.85f, $"{at}: the ring goes round, {other["most"]}"); Check(stood >= 0 && stood < 1.6 + Slow, $"{at}: stands where it is done after {stood:0.0} s"); if (must > 3) Took.Add(took); if (stood >= 0) Stood.Add(stood);
        w.For(0.9); string both = me["friendact"]; other.Do("let"); Check(w.For(4 + Slow * 2, () => Is(who, "Up")), $"{at}: and on their feet: {w.A["both"]} | {w.B["both"]}"); w.For(0.5 + Slow); string acts = other["acts"], theirs = me["acts"]; Check(acts.Contains(wet ? "Pee" : "ShakeSlap") && acts.Contains("PullUp"), $"{at}: the one who helps is seen to: {acts}"); Check(theirs.Contains(wet || salts ? "WakeWet" : "WakeDry") && theirs.Contains("PulledUp"), $"{at}: the other too: {theirs}"); Check(both == "PullUp", $"{at}: and on the other PC: {both}");
        Check(w.A.Num("limp " + who) > (salts ? 5 : 80) && w.A.Num("limp " + who) < 125, $"{at}: a limp of {w.A["limp " + who]}"); Check(other["holds"] == had, $"{at}: still holds {had}: {other["holds"]}"); Check(w.A["left"] == left && !acts.Contains("Eat") && !acts.Contains("Drink") && !acts.Contains("Strike") && !acts.Contains("Spy"), $"{at}: and nothing else was done by it: {left} {w.A["left"]} {acts}");
        foreach (var p in new[] { me, other }) { var a = p.Nums("me"); p.Do("look 180"); p.Do("stick 0 1"); w.For(0.7); p.Do("stick 0 0"); p.Do("look"); if (saw != "raft") Check(Far(a, p.Nums("me")) > 0.5f, $"{at}: the {p.Name} walks on: {Far(a, p.Nums("me")):0.0} m, {p["act"]}"); }
        return true;
    }

    static void Places(string line, bool talk)
    {
        int n = 0; foreach (var place in (Environment.GetEnvironmentVariable("PLACES") ?? "sand level slope steep raft cave").Split(' ')) for (int k = 0; k < 8; k++)
            {
                int who = k & 1; bool wet = (k >> 1 & 1) == 0, pad = (k >> 2 & 1) == 1; string at = $"{line} {place} {k}, the {(who == 0 ? "host" : "guest")} down, {(wet ? "wet" : "slap")}, {(pad ? "pad" : "keys")}"; n++;
                if (!Lay(at, place, k, who, pad, k * 100) || !Walk(at, who, k % 3 == 2 ? 2.4f : 1.4f)) continue; Check(P(1 - who)["glyph"] == (pad ? "Y Left" : "R P"), $"{at}: names the button: {P(1 - who)["glyph"]}"); Hold(at, who, wet, false, place, k == 5 ? 180f : k == 6 ? 90f : 0f); if (talk) Console.WriteLine($"{at}: {P(1 - who)["acts"]}");
            }
    }

    static void Hands_(string line)
    {
        int k = 0; foreach (var holds in new[] { new[] { "hammer" }, new[] { "cutlass" }, new[] { "water" }, new[] { "hardtack" }, new[] { "lantern", "spyglass" }, new[] { "docbag" }, new[] { "sailcloth" }, new[] { "keg" }, new[] { "cutlass", "hammer" } }) foreach (bool wet in new[] { false, true })
            {
                int who = k & 1; bool pad = (k >> 1 & 1) == 1, bag = holds.Contains("docbag"); string at = $"{line} holding {string.Join(" and ", holds)}, {(wet ? "wet" : "Use")}, {(pad ? "pad" : "keys")}, the {(who == 0 ? "host" : "guest")} down"; k++; if (!Lay(at, k % 3 == 0 ? "sand" : "level", k, who, pad, k * 40, holds)) continue;
                Check(P(1 - who)["holds"] == string.Join(" ", holds.OrderBy(x => x)), $"{at}: has it: {P(1 - who)["holds"]}, of {P(1 - who)["about"]}"); if (Walk(at, who)) HoldBag(at, who, wet, bag);
            }
    }
    static void HoldBag(string at, int who, bool wet, bool bag)
    {
        // The words are for Use, and the bag makes them other words; on the face the bag stays shut.
        var other = P(1 - who); if (!(wet && bag)) { Hold(at, who, wet, bag, "level"); return; } string had = other["holds"]; other.Do("fresh", "hold pee"); Check(w.For(8 + Slow * 3, () => Is(who, "Rising/Wet")), $"{at}: {w.A["both"]}"); other.Do("let"); Check(w.For(5 + Slow, () => Is(who, "Up")), at + ": up"); w.For(0.5); Check(other["holds"] == had, at + ": the bag is still there");
    }

    static void Interrupted(string line)
    {
        int k = 0; foreach (var what in (Environment.GetEnvironmentVariable("WHAT") ?? "early push shift menu change walks jump dry twice runs map").Split(' ')) foreach (bool wet in what == "dry" ? new[] { true } : what == "map" ? new[] { false } : new[] { true, false }) foreach (int who in new[] { 0, 1 })
                {
                    bool pad = (k + (wet ? 1 : 0)) % 2 == 0; string at = $"{line} {what}, {(wet ? "wet" : "slap")}, {(pad ? "pad" : "keys")}, the {(who == 0 ? "host" : "guest")} down"; k++; if (!Lay(at, k % 3 == 0 ? "slope" : "level", k, who, pad, k * 50) || what != "runs" && !Walk(at, who)) continue; var other = P(1 - who); string b = wet ? "pee" : "use", one = wet ? "Wet" : "Dry"; other.Do("look 0");
                    if (what == "runs") { other.Do("go 1.4"); w.For(0.25); other.Do("hold " + b); bool up = w.For(9 + Slow * 3, () => Is(who, "Rising/" + one)); Check(up, $"{at}: pressed on the way there and held: {w.A["both"]} | {w.B["both"]}, {other["acts"]}, {other["why"]}"); other.Do("let", "stay"); w.For(5 + Slow, () => Is(who, "Up")); continue; }
                    if (what == "map") { other.Do("book"); w.For(0.4); Check(other["reads"] == "True", at + ": the notebook is open"); other.Do("hold use"); w.For(1.5 + Slow); Check(other["reads"] == "False" && Is(who, "Down/None"), $"{at}: the press that shuts the book does only that: {w.A["both"]}"); other.Do("let"); w.For(0.3); Hold(at, who, false, false, "level"); continue; }
                    if (what == "dry")
                    {
                        // Parched: the leak's button does nothing for them, the other still does.
                        w.A.Do($"water {1 - who} 0.05"); w.For(0.5 + Slow); other.Do("hold pee"); w.For(1.5 + Slow); Check(Is(who, "Down/None") && !other["acts"].Contains("Pee"), $"{at}: nothing in them: {w.A["both"]} {other["acts"]}"); Check(other["focus"] != "Pee on them", $"{at}: nor is it offered: {other["focus"]}"); other.Do("let"); w.For(0.3); Hold(at, who, false, false, "level", 1f); continue;
                    }
                    other.Do("hold " + b); w.For(1.6 + Slow); if (!Check(Is(who, "Down/" + one), $"{at}: under way: {w.A["both"]} | {w.B["both"]}, {other["acts"]}")) { other.Do("let"); continue; }
                    if (what == "early" || what == "twice") { other.Do("let"); w.For(0.6 + Slow); Check(Is(who, "Down/None"), $"{at}: letting go stops it: {w.A["both"]} | {w.B["both"]}"); Check(other.Num("ring") == 0f, at + ": the ring is empty"); Check(other["act"] == "Move", $"{at}: stands again: {other["act"]}"); if (what == "twice") { other.Do("hold " + b); w.For(3 + Slow); other.Do("let"); w.For(0.5 + Slow); Check(Is(who, "Down/None"), at + ": and again"); } }
                    else if (what == "push" || what == "shift")
                    {
                        // Thrown about, it stops; with the button still held it begins again by itself, from the beginning, as soon as they are beside them.
                        other.Do("fresh"); other.Do(what == "push" ? "push 4" : "shift"); bool stopped = w.For(1.2 + Slow, () => Is(who, "Down/None") || what == "shift" && Is(who, "Rising")); float far = Far(other.Nums("me"), other.Nums("friend")); if (what == "push") Check(stopped, $"{at}: thrown back stops it: {w.A["both"]} | {w.B["both"]} {far:0.0} m, {other["acts"]}");
                        w.For(0.5); if (other["beside"] == "False") { other.Do("go 1.6"); w.For(6, () => other["went"] == "False"); other.Do("stay", "look 0"); } bool again = w.For(9 + Slow * 3, () => Is(who, "Rising/" + one) || Is(who, "Up/" + one)); Check(again, $"{at}: and goes on by itself with the button held: {w.A["both"]} | {w.B["both"]}, {other["acts"]}, {other["why"]}"); other.Do("let"); w.For(5 + Slow, () => Is(who, "Up")); continue;
                    }
                    else if (what == "menu") { other.Do("menu 1"); w.For(0.8 + Slow); Check(Is(who, "Down/None"), $"{at}: the menu stops it: {w.A["both"]} | {w.B["both"]}"); w.For(5); Check(Is(who, "Down/None"), $"{at}: and it doesn't go on behind it: {w.A["both"]}"); other.Do("let"); w.For(0.2); other.Do("menu 0"); w.For(0.4 + Slow); }
                    else if (what == "change") { other.Do("let"); other.Do("hold " + (wet ? "use" : "pee")); w.For(1.2 + Slow); Check(Is(who, "Down/" + (wet ? "Dry" : "Wet")), $"{at}: the other button, the other way: {w.A["both"]} | {w.B["both"]}"); other.Do("let"); w.For(0.4 + Slow); }
                    else if (what == "walks") { other.Do("stick 0 -1"); w.For(0.8); Check(Is(who, "Down/" + one), $"{at}: pushing the stick changes nothing while the button is held: {w.A["both"]}"); other.Do("let"); w.For(1.2); other.Do("stick 0 0"); w.For(0.3 + Slow); Check(Is(who, "Down/None") && Far(other.Nums("me"), other.Nums("friend")) > 1.5f, $"{at}: free to go: {Far(other.Nums("me"), other.Nums("friend")):0.0} m"); Walk(at, who); }
                    else if (what == "jump") { other.Do("hold jump"); w.For(0.8); Check(Is(who, "Down/" + one), $"{at}: a jump does nothing meanwhile: {w.A["both"]} {other["acts"]}"); other.Do("let"); w.For(0.8 + Slow); }
                    Hold(at + ", then", who, wet, false, "level");
                }
    }

    /// The one who lies there holds their own button too, so that it is up just when the friend begins, or is done.
    static void SameMoment(string line, bool talk)
    {
        var ways = new Dictionary<string, int>(); int k = 0; foreach (int who in new[] { 0, 1 }) foreach (bool wet in new[] { true, false }) for (double early = -0.5; early <= 0.51; early += 0.125)
                {
                    k++; string at = $"{line} both at once, the {(who == 0 ? "host" : "guest")} down, {(wet ? "wet" : "slap")}, {early:0.00} s"; if (!Lay(at, "level", k, who, k % 2 == 0, k * 45) || !Walk(at, who)) continue; var me = P(who); var other = P(1 - who); w.For(4); if (!Check(me["may"] == "True" && me["focus"] == "Get up", $"{at}: may get up alone: {me["focus"]}")) continue; other.Do("look 0"); w.For(0.3);
                    // 1.6 s of theirs end when the friend's press comes.
                    int turns = 0; string was = ""; w.Each = () => { string x = How(w.A, who).Split('/')[0]; if (x != was) { was = x; turns++; } }; me.Do("fresh"); me.Do("hold grab"); w.For(1.6 + early); other.Do("hold " + (wet ? "pee" : "use")); bool up = w.For(12 + Slow * 2, () => Is(who, "Up")); w.Each = () => { };
                    Check(up, $"{at}: up: {w.A["both"]} | {w.B["both"]}"); Check(turns == 3, $"{at}: down, rising, up, and no more: {turns}"); string how = How(w.A, who).Split('/')[1]; Check(how == How(w.B, who).Split('/')[1], $"{at}: the same way on both: {w.A["both"]} | {w.B["both"]}"); ways[how] = ways.GetValueOrDefault(how) + 1; me.Do("let"); other.Do("let"); w.For(1.5 + Slow);
                    foreach (var p in new[] { me, other }) { var a = p.Nums("me"); p.Do("look 180", "stick 0 1"); w.For(0.8); p.Do("stick 0 0", "look"); Check(Far(a, p.Nums("me")) > 0.5f, $"{at}: the {p.Name} is free again: {Far(a, p.Nums("me")):0.0} m, {p["act"]} {p["both"]}"); Check(p["act"] == "Move" || p["act"] == "Fall", $"{at}: and nothing hangs on: {p["act"]}"); }
                }
        Console.WriteLine($"{line} both at once: {string.Join(", ", ways.Select(x => x.Key + " " + x.Value))}");
    }
}
