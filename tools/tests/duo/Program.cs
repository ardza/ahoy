using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;

/// One PC: its own copy of the game's code, and so its own statics.
sealed class Pc
{
    sealed class Room : AssemblyLoadContext { public Room() : base(true) { } protected override Assembly Load(AssemblyName n) => null; }
    readonly Type _peer; readonly Action<double> _frame; readonly Func<string, string> _get; readonly Action<string> _do; readonly Func<string> _errors; public readonly string Name; public double Next, Step; public readonly List<string> Bad = new List<string>();
    public Pc(string name, string plan, int seed, double clock, double step, Func<bool> there, Func<byte[], int> read, Action<byte[], int, bool> write)
    {
        Name = name; Step = step; _peer = new Room().LoadFromAssemblyPath(typeof(Program).Assembly.Location).GetType("Peer"); T Of<T>(string m) where T : Delegate => (T)Delegate.CreateDelegate(typeof(T), _peer.GetMethod(m));
        _frame = Of<Action<double>>("Frame"); _get = Of<Func<string, string>>("Get"); _do = Of<Action<string>>("Do"); _errors = Of<Func<string>>("Errors");
        _peer.GetMethod("Boot").Invoke(null, new object[] { plan, seed, clock, there, read, write });
    }
    public string this[string what] => _get(what); public float Num(string what) => float.Parse(_get(what), CultureInfo.CurrentCulture); public float[] Nums(string what) => _get(what).Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(x => float.Parse(x)).ToArray();
    public void Do(string what) => _do(what); public void Frame(double dt) { _frame(dt); var e = _errors(); if (e != "" && Bad.Count < 5) Bad.Add(e); }
}

/// The two of them and the line between.
sealed class Pair
{
    readonly List<(double at, byte[] data)>[] _in = { new List<(double, byte[])>(), new List<(double, byte[])>() }; readonly double[] _last = new double[2]; readonly Random _rng; readonly double _delay, _jitter, _loss; public double Now; public bool Up = true; public readonly Pc A, B; public Action Each = () => { }, Always = () => { };
    bool _joined;
    public Pair(int seed, string planA, string planB, double delay, double jitter, double loss)
    {
        Program.Luck = int.TryParse(Environment.GetEnvironmentVariable("REPLAY") ?? "", out int l) ? l : Random.Shared.Next(1, int.MaxValue); Environment.SetEnvironmentVariable("LUCK", Program.Luck + ""); _rng = new Random(seed); _delay = delay; _jitter = jitter; _loss = loss;
        A = new Pc("host", planA, seed * 2 + 1, 12.3, 1 / 60d, () => _joined && Up, b => Read(0, b), (d, n, r) => Write(1, d, n, r)); B = new Pc("guest", planB, seed * 2 + 2, 871.9, 1 / 47d, () => _joined && Up, b => Read(1, b), (d, n, r) => Write(0, d, n, r));
    }
    int Read(int me, byte[] into) { var q = _in[me]; int k = -1; for (int i = 0; i < q.Count; i++) if (q[i].at <= Now && (k < 0 || q[i].at < q[k].at)) k = i; if (k < 0) return 0; var d = q[k].data; q.RemoveAt(k); d.CopyTo(into, 0); return d.Length; }
    void Write(int to, byte[] d, int n, bool sure) { double at = Now + _delay + _rng.NextDouble() * _jitter; if (sure) { while (_rng.NextDouble() < _loss) at += 0.2; _last[to] = at = Math.Max(at, _last[to] + 1e-6); } else if (_rng.NextDouble() < _loss) return; _in[to].Add((at, d.AsSpan(0, n).ToArray())); }
    /// The line goes dead for good, and what was on it is lost. / The guest dials in again.
    public void Cut() { Up = false; } public void Rejoin() { _in[0].Clear(); _in[1].Clear(); Up = true; B.Do("join"); }
    public void Connect() { A.Do("host"); B.Do("join"); _joined = true; }
    /// Both PCs run, each at its own pace, until the time is up or it's true.
    public bool For(double seconds, Func<bool> until = null) { double end = Now + seconds; while (Now < end) { var p = A.Next <= B.Next ? A : B; Now = p.Next; double dt = p.Step * (0.8 + 0.4 * _rng.NextDouble()); if (_rng.Next(400) == 0) dt = 0.09; p.Next += dt; p.Frame(dt); Each(); Always(); if (until != null && until()) return true; } return until == null; }
}

static partial class Program
{
    static int _checks, _failed;
    static bool Check(bool ok, string what) { _checks++; if (!ok && ++_failed <= 40) Console.WriteLine("FAILED (LUCK=" + Luck + "): " + what); return ok; }
    /// What the dice of this run start from: another each time, so that every run is another voyage. REPLAY=n in the environment plays one again.
    internal static int Luck;
    static float Far(float[] a, float[] b) => a.Length < 3 || b.Length < 3 ? 0 : MathF.Sqrt((a[0] - b[0]) * (a[0] - b[0]) + (a[1] - b[1]) * (a[1] - b[1]) + (a[2] - b[2]) * (a[2] - b[2]));

    static void Main(string[] args)
    {
        int runs = args.Length > 0 && args[0] != "sea" && args[0] != "biting" && args[0] != "onward" && args[0] != "try" && args[0] != "starts" && args[0] != "whole" && args[0] != "crews" && args[0] != "ashore" && args[0] != "dances" && args[0] != "lift" && args[0] != "finds" && args[0] != "digs" && args[0] != "growth" && args[0] != "takes" && args[0] != "hand" && args[0] != "gaps" && args[0] != "body" && args[0] != "fish" && args[0] != "shark" && args[0] != "crabs" && args[0] != "use" && args[0] != "fire" && args[0] != "make" && args[0] != "build" && args[0] != "pip" && args[0] != "mend" && args[0] != "map" && args[0] != "emote" ? int.Parse(args[0]) : 6; bool talk = args.Length > 1;
        if (args.Length > 0 && args[0] == "crews") { Crews(); Console.WriteLine($"{_checks - _failed} of {_checks} checks passed"); Environment.Exit(_failed == 0 ? 0 : 1); }
        if (args.Length > 0 && args[0] == "starts") { Starts(args.Length > 1 ? args[1] : ""); Console.WriteLine($"{_checks - _failed} of {_checks} checks passed"); Environment.Exit(_failed == 0 ? 0 : 1); }
        if (args.Length > 0 && args[0] == "try") { Tries(); Console.WriteLine($"{_checks - _failed} of {_checks} checks passed"); Environment.Exit(_failed == 0 ? 0 : 1); }
        if (args.Length > 0 && args[0] == "sea") { int from = int.Parse(args[1]), to = int.Parse(args[2]); if (from == 0) SailAlone(args.Length > 3); for (int i = from; i < to; i++) Voyage(i, args.Length > 3); Console.WriteLine($"{_checks - _failed} of {_checks} checks passed"); Environment.Exit(_failed == 0 ? 0 : 1); }
        if (args.Length > 0 && args[0] == "dances") { for (int i = int.Parse(args[1]); i < int.Parse(args[2]); i++) Dances(i); Console.WriteLine($"{_checks - _failed} of {_checks} checks passed"); Environment.Exit(_failed == 0 ? 0 : 1); }
        if (args.Length > 0 && args[0] == "ashore") { for (int i = int.Parse(args[1]); i < int.Parse(args[2]); i++) Ashore(i, args.Length > 3); Console.WriteLine($"{_checks - _failed} of {_checks} checks passed"); Environment.Exit(_failed == 0 ? 0 : 1); }
        if (args.Length > 0 && args[0] == "lift") { for (int i = int.Parse(args[1]); i < int.Parse(args[2]); i++) Lifts(i, args.Length > 3); Console.WriteLine($"{_checks - _failed} of {_checks} checks passed"); Environment.Exit(_failed == 0 ? 0 : 1); }
        if (args.Length > 0 && args[0] == "emote") { for (int i = int.Parse(args[1]); i < int.Parse(args[2]); i++) Emoting(i, args.Length > 3); Console.WriteLine($"{_checks - _failed} of {_checks} checks passed"); Environment.Exit(_failed == 0 ? 0 : 1); }
        if (args.Length > 0 && args[0] == "growth") { for (int i = int.Parse(args[1]); i < int.Parse(args[2]); i++) Growths(i); Console.WriteLine($"{_checks - _failed} of {_checks} checks passed"); Environment.Exit(_failed == 0 ? 0 : 1); }
        if (args.Length > 0 && args[0] == "digs") { for (int i = int.Parse(args[1]); i < int.Parse(args[2]); i++) Digs(i, args.Length > 3); Console.WriteLine($"{_checks - _failed} of {_checks} checks passed"); Environment.Exit(_failed == 0 ? 0 : 1); }
        if (args.Length > 0 && args[0] == "shark") { for (int i = int.Parse(args[1]); i < int.Parse(args[2]); i++) Sharks(i, args.Length > 3); Console.WriteLine($"{_checks - _failed} of {_checks} checks passed"); Environment.Exit(_failed == 0 ? 0 : 1); }
        if (args.Length > 0 && args[0] == "takes") { for (int i = int.Parse(args[1]); i < int.Parse(args[2]); i++) Takes(i, args.Length > 3); Console.WriteLine($"{_checks - _failed} of {_checks} checks passed"); Environment.Exit(_failed == 0 ? 0 : 1); }
        if (args.Length > 0 && args[0] == "body") { for (int i = int.Parse(args[1]); i < int.Parse(args[2]); i++) Bodies(i, args.Length > 3); Console.WriteLine($"{_checks - _failed} of {_checks} checks passed"); Environment.Exit(_failed == 0 ? 0 : 1); }
        if (args.Length > 0 && args[0] == "hand") { for (int i = int.Parse(args[1]); i < int.Parse(args[2]); i++) Handing(i, args.Length > 3); Console.WriteLine($"{_checks - _failed} of {_checks} checks passed"); Environment.Exit(_failed == 0 ? 0 : 1); }
        if (args.Length > 0 && args[0] == "fish") { for (int i = int.Parse(args[1]); i < int.Parse(args[2]); i++) Fishes(i, args.Length > 3); Console.WriteLine($"{_checks - _failed} of {_checks} checks passed"); Environment.Exit(_failed == 0 ? 0 : 1); }
        if (args.Length > 0 && args[0] == "crabs") { for (int i = int.Parse(args[1]); i < int.Parse(args[2]); i++) Crabbing(i, args.Length > 3); Console.WriteLine($"{_checks - _failed} of {_checks} checks passed"); Environment.Exit(_failed == 0 ? 0 : 1); }
        if (args.Length > 0 && args[0] == "gaps") { for (int i = int.Parse(args[1]); i < int.Parse(args[2]); i++) Gaps(i, args.Length > 3); Console.WriteLine($"{_checks - _failed} of {_checks} checks passed"); Environment.Exit(_failed == 0 ? 0 : 1); }
        if (args.Length > 0 && args[0] == "make") { for (int i = int.Parse(args[1]); i < int.Parse(args[2]); i++) Makes(i, args.Length > 3); Console.WriteLine($"{_checks - _failed} of {_checks} checks passed"); Environment.Exit(_failed == 0 ? 0 : 1); }
        if (args.Length > 0 && args[0] == "fire") { for (int i = int.Parse(args[1]); i < int.Parse(args[2]); i++) Fires(i, args.Length > 3); Console.WriteLine($"{_checks - _failed} of {_checks} checks passed"); Environment.Exit(_failed == 0 ? 0 : 1); }
        if (args.Length > 0 && args[0] == "map") { for (int i = int.Parse(args[1]); i < int.Parse(args[2]); i++) Maps(i, args.Length > 3); Console.WriteLine($"{_checks - _failed} of {_checks} checks passed"); Environment.Exit(_failed == 0 ? 0 : 1); }
        if (args.Length > 0 && args[0] == "whole") { for (int i = args.Length > 2 ? int.Parse(args[2]) : 0; i < (args.Length > 3 ? int.Parse(args[3]) : 1); i++) foreach (bool two in new[] { false, true }) if (args.Length < 2 || args[1] == (two ? "two" : "alone")) Whole(i, two, true); Console.WriteLine($"{_checks - _failed} of {_checks} checks passed"); Environment.Exit(_failed == 0 ? 0 : 1); }
        if (args.Length > 0 && args[0] == "pip") { for (int i = int.Parse(args[1]); i < int.Parse(args[2]); i++) PipIsSad(i, args.Length > 3); Check(_pips > 0, "he was along at least once"); Console.WriteLine($"{_checks - _failed} of {_checks} checks passed"); Environment.Exit(_failed == 0 ? 0 : 1); }
        if (args.Length > 0 && args[0] == "build") { _four = args.Length > 3 && args[3] == "four"; BuildingAll(int.Parse(args[1]), int.Parse(args[2]), args.Length > 3); Console.WriteLine($"{_checks - _failed} of {_checks} checks passed"); Environment.Exit(_failed == 0 ? 0 : 1); }
        if (args.Length > 0 && args[0] == "mend") { for (int i = int.Parse(args[1]); i < int.Parse(args[2]); i++) Mends(i, args.Length > 3); Console.WriteLine($"{_checks - _failed} of {_checks} checks passed"); Environment.Exit(_failed == 0 ? 0 : 1); }
        if (args.Length > 0 && args[0] == "use") { for (int i = int.Parse(args[1]); i < int.Parse(args[2]); i++) Uses(i, args.Length > 3); Console.WriteLine($"{_checks - _failed} of {_checks} checks passed"); Environment.Exit(_failed == 0 ? 0 : 1); }
        if (args.Length > 0 && args[0] == "onward") { for (int i = int.Parse(args[1]); i < int.Parse(args[2]); i++) { if (i == 0) OnwardAlone(args.Length > 3); Onward(i, args.Length > 3); } Console.WriteLine($"{_checks - _failed} of {_checks} checks passed"); Environment.Exit(_failed == 0 ? 0 : 1); }
        if (args.Length > 0 && args[0] == "biting") { for (int i = int.Parse(args[1]); i < int.Parse(args[2]); i++) Biting(i, args.Length > 3); Console.WriteLine($"{_checks - _failed} of {_checks} checks passed"); Environment.Exit(_failed == 0 ? 0 : 1); }
        if (args.Length > 0 && args[0] == "finds") { for (int i = int.Parse(args[1]); i < int.Parse(args[2]); i++) Finds(i, args.Length > 3); Console.WriteLine($"{_checks - _failed} of {_checks} checks passed"); Environment.Exit(_failed == 0 ? 0 : 1); }
        Solo();
        var plans = new[] { "early", "early", "early", "leap", "leap", "drown", "drown", "early", "leap", "early", "drown", "drown" };
        for (int i = 0; i < runs; i++) Two(i, plans[i * 2 % 12], plans[(i * 2 + 1) % 12], talk);
        Parting(talk); HostGoes(talk);
        Console.WriteLine($"{_checks - _failed} of {_checks} checks passed"); Environment.Exit(_failed == 0 ? 0 : 1);
    }
    static void Clean(Pc p, string where) { Check(p.Bad.Count == 0, $"{where}: errors on the {p.Name}'s PC\n   " + string.Join("\n   ", p.Bad.Select(b => b.Length > 700 ? b.Substring(0, 700) : b))); p.Bad.Clear(); }

    static void Solo()
    {
        var p = new Pc("solo", "early", 3, 5, 1 / 60d, () => false, b => 0, (d, n, r) => { }); void For(double s) { for (double t = 0; t < s; t += p.Step) p.Frame(p.Step); }
        For(1); Check(p["state"] == "Title", "solo starts at the menu: " + p["state"]); for (int i = 0; i < 2; i++) { if (i == 0) p.Do("solo"); else p.Do("restart"); For(90); Check(p["away"] == "", "alone, all three are on the ship"); Check(p["state"] == "Haul", "solo run ends: " + p["state"]); Check(p["on"] == "False", "solo is solo"); Console.WriteLine($"solo: {p["result"]}, {p["did"]}, crew {p["crew"]}"); }
        Clean(p, "solo");
    }

    static void Same(Pair w, string what, string where) { var a = w.A[what]; var b = w.B[what]; Check(a == b, $"{where}: {what} differs\n   host  {a}\n   guest {b}"); }

    /// How far apart the two PCs have each loose thing.
    static void Strewn(Pair w, List<float> into)
    {
        var a = w.A["places"].Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(x => x.Split(':')).ToDictionary(x => x[0], x => x.Skip(1).Select(float.Parse).ToArray());
        foreach (var x in w.B["places"].Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(x => x.Split(':'))) if (a.TryGetValue(x[0], out var p)) into.Add(Far(p, x.Skip(1).Select(float.Parse).ToArray()));
    }

    static void Two(int seed, string pa, string pb, bool talk)
    {
        var w = new Pair(seed, pa, pb, 0.01 + 0.03 * (seed % 4), 0.02 * (seed % 3), 0.02 * (seed % 3)); string where = $"run {seed} ({pa}/{pb})";
        w.For(1); w.Connect(); if (!Check(w.For(10, () => w.A["phase"] == "Together" && w.B["phase"] == "Together"), where + ": they meet, " + w.A["phase"] + " " + w.B["phase"])) { Clean(w.A, where); Clean(w.B, where); return; }
        // The haul screen stays up for one frame more. From the very first frame of every run, both have the same two of the crew aboard, and all three at the menu.
        int compared = 0; string odd = null; w.Always = () =>
        {
            string b = w.B["state"], n = w.B["attempt"]; if (n == "" || b == "Title" || n != w.A["attempt"] || b == "Haul" && w.A["state"] != "Haul") return; compared++; string x = w.A["away"], y = w.B["away"];
            if (x == "" || x != y || w.B["aboutship"].Contains(y) || (b == "Prelude" ? w.B["aboutship"].Split(' ').Length != 2 : false)) odd ??= $"{b} {w.B["clock"]}: away {x} / {y}, seen {w.B["aboutship"]}";
        };
        w.For(1); w.A.Do("begin");
        int objects = 0; string lastAway = "";
        for (int go = 0; go < 3; go++)
        {
            string at = where + " go " + go; float clock = 0, friend = 0, raft = 0, things = 0, sea = 0; var apart = new List<float>(); var strewn = new List<float>(); int seen = 0, held = 0; string lastA = "", lastB = ""; int holds = 0; double next = 0;
            Check(w.For(6, () => w.B["state"] == "Prelude"), at + ": the guest begins, " + w.B["state"]);
            w.Each = () =>
            {
                if (w.Now < next) return; next = w.Now + 0.1; if (w.A["state"] == "Haul" || w.B["state"] == "Haul" || w.A["state"] == "Prelude" || w.B["state"] == "Prelude" || w.A["state"] == "Title") return;
                clock = Math.Max(clock, Math.Abs(w.A.Num("clock") - w.B.Num("clock"))); if (w.A.Num("clock") > 1f) sea = Math.Max(sea, Math.Abs(w.A.Num("sea") - w.B.Num("sea"))); raft = Math.Max(raft, Far(w.A.Nums("raft"), w.B.Nums("raft")));
                if (w.A["friend"] != "" && w.B["friend"] != "") { seen++; apart.Add(Far(w.A.Nums("friend"), w.B.Nums("me"))); apart.Add(Far(w.B.Nums("friend"), w.A.Nums("me"))); } Strewn(w, strewn); string h = w.A["holds"]; if (h != "" && w.B["friendholds"] == h) held++; if (h != "") holds++;
            };
            bool ended = w.For(95, () => w.A["state"] == "Haul" && w.B["state"] == "Haul"); w.Each = () => { }; Check(ended, $"{at}: both reach the haul, {w.A["state"]} {w.B["state"]} clock {w.A["clock"]} fates {w.A["fates"]}"); w.For(1.5);
            apart.Sort(); strewn.Sort(); if (apart.Count > 0) friend = apart[apart.Count * 8 / 10]; if (strewn.Count > 0) things = strewn[strewn.Count * 9 / 10]; if (talk) Console.WriteLine($"{at}: {w.A["score"]}, crew {w.A["crew"]}, cargo {w.A["load"]}; host {w.A["did"]}, guest {w.B["did"]}; clock {clock * 1000:0} ms, sea {sea * 1000:0} ms, raft {raft:0.00} m, friend {friend:0.0} m, things {things:0.00} m, hands agree {held}/{holds}, {w.A["fates"]}, {w.A["crewstate"]}");
            string away = w.A["away"]; Check(away != "" && !away.Contains(' ') && w.B["away"] == away, $"{at}: one of the crew is away, the same on both: {away} / {w.B["away"]}"); Check(away != lastAway, at + ": somebody else than last time"); lastAway = away; Check(w.A["crewstate"].Contains(away + ":Gone") && w.B["crewstate"].Contains(away + ":Gone") && !w.A["crew"].Contains(away), at + ": and not seen: " + w.B["crewstate"]);
            foreach (var x in new[] { "variant", "cargo", "crew", "sunk", "survived", "score", "fates", "mates" }) Same(w, x, at);
            Check(clock < 0.25f, at + $": clocks {clock:0.00} s apart"); Check(sea < 0.3f, at + $": waves {sea:0.00} s apart"); Check(raft < 0.6f, at + $": raft {raft:0.00} m apart"); Check(friend < 1.8f, at + $": the friend is shown {friend:0.0} m from where they are"); Check(things < 0.8f, at + $": loose things lie {things:0.00} m apart"); Check(seen > 50, at + ": they see each other"); Check(holds < 20 || held > holds * 0.6, at + $": hands agree {held} of {holds}");
            Clean(w.A, at); Clean(w.B, at); int n = int.Parse(w.B["objects"]); if (go == 1) objects = n; else if (go == 2) Check(n < objects + 150, $"{at}: objects pile up, {objects} then {n}");
            w.B.Do("restart"); w.For(0.5); Check(w.B["state"] == "Haul", at + ": only the host starts again"); if (go < 2) { w.A.Do("restart"); w.For(0.3); }
        }
        Check(odd == null && compared > 1000, $"{where}: the crew on the ship, {compared} looks: {odd}"); w.A.Do("title"); w.For(1.5); Check(w.A["away"] == "" && w.B["away"] == "" && w.A["aboutship"] == "doc oda pip" && w.B["aboutship"] == "doc oda pip", where + ": all the crew at the menu"); Check(w.A["state"] == "Title" && w.B["state"] == "Title", $"{where}: both back at the menu, {w.A["state"]} {w.B["state"]}"); Check(w.A["phase"] == "Together" && w.B["phase"] == "Together", where + ": still connected at the menu"); Check(w.B["on"] == "False" && w.A["on"] == "False", where + ": the run is off");
        // Again from the menu, begun again in the middle, and then the guest goes.
        w.A.Do("begin"); w.For(12); Check(w.B["state"] == "Scramble", where + ": again from the menu, " + w.B["state"]); w.A.Do("restart"); w.For(1); Check(w.B["state"] == "Prelude", where + ": begun again half way, " + w.B["state"]); w.For(6); Check(w.A["variant"] == w.B["variant"], where + ": same ship"); w.B.Do("leave"); w.For(2); Check(w.B["state"] == "Title" && w.B["phase"] == "None" && w.B["unsaid"] == "None", $"{where}: the guest leaves, {w.B["state"]} {w.B["phase"]} {w.B["unsaid"]}"); Check(w.A["state"] == "Scramble" && w.A["live"] == "False", $"{where}: the host carries on, {w.A["state"]} live {w.A["live"]}");
        // The guest can go and play alone at once.
        w.B.Do("early"); w.B.Do("solo"); w.For(80, () => w.B["state"] == "Haul"); Check(w.B["state"] == "Haul", where + ": alone afterwards"); Check(w.For(30, () => w.A["state"] == "Haul"), where + ": the host finishes alone, " + w.A["state"]); Clean(w.A, where + " after"); Clean(w.B, where + " after");
    }

    /// The line goes dead in the middle: the host plays on, keeps what the friend had held, and can start again alone.
    static void Parting(bool talk)
    {
        var w = new Pair(50, "early", "early", 0.03, 0.01, 0.01); w.For(1); w.Connect(); w.For(3); w.A.Do("begin"); w.For(20); w.Up = false; w.For(12); Check(w.A["live"] == "False" && w.A["state"] == "Scramble", $"cut: host plays on, {w.A["state"]} {w.A["live"]}"); Check(w.B["state"] == "Title" && w.B["unsaid"] != "None", $"cut: guest is told, {w.B["state"]} {w.B["unsaid"]}");
        Check(w.For(80, () => w.A["state"] == "Haul"), "cut: the host's run ends, " + w.A["state"] + " " + w.A["fates"]); w.A.Do("restart"); w.For(20); Check(w.A["state"] == "Scramble", "cut: the host starts again, " + w.A["state"]); Check(w.A["away"] == "", "cut: alone again, all three of the crew are there, but not " + w.A["away"]); w.A.Do("title"); w.For(1); Check(w.A["state"] == "Title" && w.A["on"] == "False", "cut: the host goes to the menu"); w.A.Do("solo"); w.For(5); Check(w.A["state"] == "Scramble", "cut: and plays alone, " + w.A["state"]); Clean(w.A, "cut"); Clean(w.B, "cut");
    }
    static void HostGoes(bool talk)
    {
        var w = new Pair(51, "early", "early", 0.03, 0.01, 0.01); w.For(1); w.Connect(); w.For(3); w.A.Do("begin"); w.For(20); w.A.Do("leave"); w.For(2); Check(w.B["state"] == "Title" && w.B["unsaid"] == "HostLeft", $"host leaves: guest is told, {w.B["state"]} {w.B["unsaid"]}"); Clean(w.A, "host leaves"); Clean(w.B, "host leaves");
    }
}
