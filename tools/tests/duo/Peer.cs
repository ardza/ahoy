// One copy of the game, driven from outside with nothing but numbers, strings and bytes, since the two copies share no types.
using System;
using System.Collections.Generic;
using System.Linq;
using Ahoy;
using Ahoy.Net;
using UnityEngine;

public static class Peer
{
    sealed class Pipe : ILink, ILinkMaker
    {
        public Func<bool> There; public Func<byte[], int> Read; public Action<byte[], int, bool> Write; public bool Host_, Shut; int _peer; bool _was;
        public bool Ready => true; public ILink Host() { Host_ = true; Shut = false; return this; } public ILink Join(string c) { Host_ = false; Shut = false; return this; }
        public bool IsHost => Host_; public LinkState State => Shut ? LinkState.Closed : There() ? LinkState.Joined : _was && !Host_ ? LinkState.Closed : Host_ ? LinkState.Waiting : LinkState.Opening; public Fault Why => Fault.LostTouch; public string Code => "TEST"; public int Peer => _peer; public int MaxMessage => 1100;
        public void Tick() { bool t = There(); if (t && !_was) _peer++; _was |= t; if (!t && Host_) _was = false; } public bool SendReliable(byte[] d, int n) { if (State != LinkState.Joined) return false; Write(d, n, true); return true; } public bool SendLatest(byte[] d, int n) { if (State != LinkState.Joined) return false; Write(d, n, false); return true; }
        public int Receive(byte[] into) => State == LinkState.Joined ? Read(into) : 0; public void Flush() { } public void DropPeer() { } public void Close() => Shut = true;
    }
    static Pipe _pipe; static System.Collections.Generic.List<string> Heard; static int Claps = -1, Dead; static bool Claimed, Robbed;

    public static void Boot(string plan, int seed, double clock, Func<bool> there, Func<byte[], int> read, Action<byte[], int, bool> write)
    {
        Engine.Floor = p => ShipMotion.AtSea ? Ground.At(p.x, p.z, out _) : ShipSolids.OverHull(p) ? ShipSolids.FloorBelow(p.x, p.z, p.y) : -1000f; Time.Exact = clock; Time.Real = clock * 3 + 100; Captain.Plan = plan; Captain.Seed = seed; _pipe = new Pipe { There = there, Read = read, Write = write };
        Engine.Load(); PlayerPrefs.SetInt((string)typeof(Practice).GetField("SeenKey", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetRawConstantValue(), 1); new GameObject("captain").AddComponent<Captain>();
    }
    public static void Frame(double dt) { BuildBot.Tick(dt); Engine.Frame(dt); }
    public static string Errors() { var s = string.Join("\n", Engine.Errors); Engine.Errors.Clear(); return s; }
    public static void Do(string what)
    {
        var a = what.Split(' '); float N(int i) => float.Parse(a[i]);
        switch (a[0])
        {
            case "cairns": Ahoy.AtSea.OpenSea.ForTwo = Ahoy.AtSea.LegMore.WashedUp | Ahoy.AtSea.LegMore.Cairns; return; case "dig": Captain.DigAt = (int)N(1); return;
            // Oda ashore; something heavy lying about n metres from the raft, for whoever leads; and pushing off the way the prompt does it.
            case "pipseat": foreach (var f in Raft.Current.GetComponentsInChildren<CrewFigure>(true)) if (f.Mind.Id == "pip") f.Mind.Now.Seat = (sbyte)N(1); return;
            case "dances": CrewDance.Enabled = CrewBody.Dances = true; return;
            case "crewashore": Ahoy.AtSea.OpenSea.ForTwo |= Ahoy.AtSea.LegMore.Crew; return; case "pushoff": Captain.Instance.ClimbAboard(); Ahoy.AtSea.LegSea.Current.Ask(Ahoy.AtSea.LegDeed.PushOff); return;
            case "heavy": { var g = Ahoy.AtSea.LegSea.Current; int n = ItemCatalog.All.FindIndex(d => d.Id == "keg"); var r = Raft.Current.transform.position; var best = Vector3.zero; float off = 1e9f; for (int x = -38; x <= 38; x++) for (int z = -38; z <= 38; z++) if (g.Leg.Shore.Reached(x, z) && g.Plan.Shape.Slope(x, z) < 12f) { var q = g.Island.transform.TransformPoint(new Vector3(x, g.Plan.Shape.Height(x, z), z)); float d = Mathf.Abs((q - r).magnitude - N(1)); if (d < off && g.Plan.Shape.Height(x, z) > 0.5f) { off = d; best = q; } }
                ItemSpawner.Lie(ItemCatalog.All[n], best, Vector3.up, 0f, out var pos, out var rot); if (ItemSpawner.Bring(n, pos, rot, g.transform) != null) Duo.WashUp(n, pos, rot); return; }
            // Host: a crab reaches for it in the very frame in which word comes that the friend has it off the raft.
            case "crabtoo": { var f = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic; object s = typeof(Duo).GetProperty("S", f).GetValue(null), truth = s.GetType().GetField("_truth", f).GetValue(s); var dirty = s.GetType().GetField("_dirty", f); int n = (int)N(1); dirty.SetValue(s, (ulong)dirty.GetValue(s) | 1UL << n);
                Claimed = (bool)truth.GetType().GetMethod("Apply", f | System.Reflection.BindingFlags.Public).Invoke(truth, new object[] { (byte)1, new Ahoy.Net.Op { Kind = Ahoy.Net.OpKind.Claim, Index = (byte)n }, 0UL }); Robbed = (bool)typeof(Ahoy.AtSea.LegSea).Assembly.GetType("Ahoy.AtSea.CrabRig").GetMethod("Take", f).Invoke(null, new object[] { n }); return; }
            // Host: the shovel, washed up beside the first thing that is.
            case "spade": { int n = ItemCatalog.All.FindIndex(d => d.Id == "shovel"); var near = ItemSpawner.Live.First(i => i != null && i.Number >= 0 && !i.Aboard && !i.Held && i.gameObject.activeInHierarchy).transform.position + new Vector3(1.5f, 0f, 0f); near.y = Ground.At(near.x, near.z, out _) + 0.2f; if (ItemSpawner.Bring(n, near, Quaternion.identity, Ahoy.AtSea.LegSea.Current.transform) != null) Duo.WashUp(n, near, Quaternion.identity); return; }
            case "eat": Ahoy.AtSea.LegSea.Current.Ask(Ahoy.AtSea.LegDeed.UseHeld, (int)N(1)); return; case "need": { var b = Ahoy.AtSea.LegSea.Current.Leg.Voyage.Body; b.Food = b.Water = N(1); if (Ahoy.AtSea.LegSea.Current.Leg.Voyage.Bodies is Ahoy.AtSea.BodyMind m2) m2.Self(1).Food = m2.Self(1).Water = N(1); return; }
            case "lamp": foreach (var i in ItemSpawner.Live) if (i != null && i.Def.Id == "lantern") i.Lit = a[1] == "1"; return;
            case "shark": Ahoy.AtSea.OpenSea.ForTwo |= Ahoy.AtSea.LegMore.Shark; Ahoy.AtSea.SharkMemory.Always = true; return; case "hurt": Ahoy.AtSea.LegSea.Current.Hurt.Hurt(); return; case "knock": Captain.Instance.KnockIn(Raft.Current.transform.right * 4.6f); return; case "plan": Captain.SharkPlan = a[1]; return; case "weapon": Captain.Weapon = a[1]; return;
            // Host: as if they had been ashore long enough and pushed off again.
            case "sharkagain": { object Of(object o, string n) => o.GetType().GetField(n, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(o); var m = Of(Of(Ahoy.AtSea.LegSea.Current, "shark"), "mind"); m.GetType().GetField("since", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(m, -999f); ((Ahoy.AtSea.LegShark)m).PushedOff(); return; }
            case "using": Using.Enabled = a[1] == "1"; return; case "try": Trying.Turn((Trial)uint.Parse(a[1])); return; case "swings": Swing.Enabled = true; return; case "swingat": Captain.SwingAt = (float)N(1); return; case "take": Captain.Instance.TakeOff((int)N(1)); return; case "stow": Captain.Instance.StowAll(); return; case "kneel": Captain.Instance.Kneel(); return; case "getup": Captain.Instance.GetUp(); return;
            // A stroke of the cutlass at growth n, from one side or the other, or facing away from it.
            case "cut": { var g = Ahoy.AtSea.LegSea.Current; var s = g.Plan.Shape; int n = (int)N(1); float side = a.Length > 2 ? N(2) : 1f, away = a.Length > 3 ? -1f : 1f; for (int i = 0; i < s.Spots.Count; i++) if (s.Spots[i].Kind == Ahoy.AtSea.SpotKind.Curtain && n-- == 0) { var way = Quaternion.Euler(0f, s.Through(i), 0f) * Vector3.forward * side; Hit = Swing.Cuts != null && Swing.Cuts(g.Island.transform.TransformPoint(s.Spots[i].At - way * 1.3f), g.Island.transform.TransformDirection(way * away)); } return; }
            case "snatch": Captain.Instance.Snatch((int)N(1)); return; case "empty": Captain.Instance.Empty(a[1] == "1"); return; case "astray": Captain.Astray = a[1] == "1"; return;
            // Host: driftwood beside what is washed up already, laid out the way the island does it.
            case "driftwood": { var near = ItemSpawner.Live.First(i => i != null && i.Number >= 0 && !i.Aboard && !i.Held && i.gameObject.activeInHierarchy).transform.position; for (int k = 0; k < (int)N(1); k++) { int n = ItemCatalog.All.Count + k; var at = near + new Vector3(1f + k, 0f, 0f); at.y = Ground.At(at.x, at.z, out _) + 0.2f; if (ItemSpawner.Bring(n, at, Quaternion.identity, Ahoy.AtSea.LegSea.Current.transform) != null) Duo.WashUp(n, at, Quaternion.identity); } return; }
            // Hold what has this number, wherever it lies; a pole of the branch and the hooks; the float out, and in again.
            case "hand": HandBot.Do(a); return; case "body": BodyBot.Do(a); return;
            case "crab": CrabBot.Do(a); return; case "crabs": Ahoy.AtSea.IslandShape.Bigger = true; Ahoy.AtSea.OpenSea.ForTwo |= Ahoy.AtSea.LegMore.Fire | Ahoy.AtSea.LegMore.Crabs; return;
            case "chart": ChartBot.Do(a); return; case "mend": MendBot.Do(a); return; case "build": if (a[1] == "want") BuildBot.Want = (int)N(2); else BuildBot.Do(a); return; case "making": Ahoy.AtSea.OpenSea.ForTwo |= Ahoy.AtSea.LegMore.Making; return;
            case "alone": Ahoy.AtSea.OpenSea.Alone = Ahoy.AtSea.OpenSea.ForTwo; return; case "sharks": Ahoy.AtSea.SharkMemory.Always = true; Ahoy.AtSea.OpenSea.ForTwo |= Ahoy.AtSea.LegMore.Shark; return; case "bright": foreach (var i in ItemSpawner.Live) if (i != null && i.Def.Id == "torch") i.Lit = true; return; case "dark": foreach (var i in ItemSpawner.Live) if (i != null && ItemCatalog.Burns(i.Def.Id)) i.Lit = false; return;
            case "make": MakeBot.Do(a); return; case "makes": Ahoy.AtSea.OpenSea.ForTwo |= Ahoy.AtSea.LegMore.Making | Ahoy.AtSea.LegMore.WashedUp; return;
            // Host: it comes in a few seconds, whatever the dice say.
            case "sharkcomes": { const System.Reflection.BindingFlags f = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic; var g = Ahoy.AtSea.LegSea.Current; object rig = g.GetType().GetField("shark", f).GetValue(g), m = rig.GetType().GetField("mind", f).GetValue(rig); void Set(string n, object v) => m.GetType().GetField(n, f).SetValue(m, v); Set("since", -999f); Set("fed", 0f); Set("pushed", true); Set("next", g.State.Time + 4f); return; }
            case "bites": Ahoy.AtSea.OpenSea.Alone |= Ahoy.AtSea.LegMore.Shark; Ahoy.AtSea.OpenSea.ForTwo |= Ahoy.AtSea.LegMore.Shark; Ahoy.AtSea.SharkMemory.Always = true; return;
            case "fire": FireBot.Do(a); return; case "fires": Ahoy.AtSea.OpenSea.ForTwo |= Ahoy.AtSea.LegMore.Fire; return; case "rowoff": Captain.Instance.RowOff(); return; case "rowback": Captain.Instance.RowBack(); return; case "nomore": Ahoy.AtSea.OpenSea.Alone = Ahoy.AtSea.OpenSea.ForTwo = Ahoy.AtSea.LegMore.WashedUp | Ahoy.AtSea.LegMore.Cairns | Ahoy.AtSea.LegMore.Crew | Ahoy.AtSea.LegMore.Fire | Ahoy.AtSea.LegMore.Crabs | Ahoy.AtSea.LegMore.Making; return;
            case "fetch": { int n = (int)N(1); var i = ItemSpawner.Live.FirstOrDefault(k => k != null && k.Number == n && !k.Aboard && !k.Held && k.gameObject.activeInHierarchy); if (i != null) Captain.Instance.Hands.Take(i); return; } case "pole": Ahoy.AtSea.LegSea.Current.Ask(Ahoy.AtSea.LegDeed.MakePole, (int)N(1)); return;
            case "respawn": UnityEngine.Object.FindObjectsByType<ItemSpawner>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)[0].Respawn(); return;
            case "cast": Captain.Instance.CastOut(N(1), a[2]); return; case "wind": Captain.Instance.WindIn(); return; case "drop": Captain.Instance.Hands.DropAll(Vector3.zero, Captain.Instance.OnRaft, 0f); return;
            case "gather": Captain.Gather = a[1] == "1"; return; case "still": Captain.Still = a[1] == "1"; return; case "fewer": Ahoy.AtSea.OpenSea.ForTwo = Ahoy.AtSea.LegMore.None; return;
            case "name": Together.MyName = a.Length > 1 ? a[1] : ""; return;
            case "foot": Captain.OnFoot = true; Lifting.Enabled = true; Ground.Land ??= new GameObject("land").AddComponent<MeshCollider>(); Ground.Boards ??= Raft.Current.GetComponentInChildren<BoxCollider>(); return; case "nolift": Lifting.Enabled = false; return;
            case "emotes": Emotes.Enabled = a[1] == "1"; if (Claps < 0) { Claps = 0; var play = Sfx.PlayAt; Sfx.PlayAt = (id, at, v) => { if (id == "clap") Claps++; play(id, at, v); }; } return; case "listen": if (Heard == null) { Heard = new System.Collections.Generic.List<string>(); var on = Sfx.PlayAt; Sfx.PlayAt = (id, at, v) => { Heard.Add(id); on(id, at, v); }; } Heard.Clear(); Ahoy.Audio.Rod.Told[1] = 0; return; case "hush": Claps = 0; return; case "t": Controls.EmoteHeld = a[1] == "1"; return; case "point": Controls.PointStick = new Vector2(N(1), N(2)); return;
            case "stick": Captain.Stick = new Vector2(N(1), N(2)); return; case "grab": Controls.GrabHeld = Controls.GrabDown = a[1] == "1"; return; case "jump": Controls.JumpDown = true; return; case "stumble": Captain.Instance.Feet.Stumble(new Vector3(2f, 2f, 0f), 0.6f); return;
            case "getaway": { /* off the ship at once, without the ones whose bit is set */ int k = 0; foreach (var f in RunDirector.Current.GetComponentsInChildren<CrewFigure>(true).OrderBy(f => f.Mind.Id).ToList()) if (((int)N(1) >> k++ & 1) != 0) f.Mind.Lose(); else f.Mind.PutAboard(CrewRig.Current.World); Captain.Instance.transform.position = Raft.Current.transform.TransformPoint(new Vector3(0.2f, 0.05f, 0.35f)); typeof(RunDirector).GetMethod("Finish", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(RunDirector.Current, new object[] { Ending.Aboard }); return; }
            case "put": Captain.Instance.Put(new Vector3(N(1), N(2), N(3))); return; case "floor": Ground.Floor = N(1); return; case "block": Ground.Block = new Vector3(N(1), N(2), N(3)); return; case "roof": Ground.Roof = N(1); return; case "menu": Run.MenuOpen = a[1] == "1"; return;
        }
        switch (what)
        {
            case "host": Together.Host(_pipe); break; case "join": Together.Join(_pipe, "TEST"); break; case "leave": Together.Leave(); break;
            case "sea": Ahoy.AtSea.OpenSea.Enabled = true; Ahoy.AtSea.IslandShape.Bigger = System.Environment.GetEnvironmentVariable("BIGGER") == "1"; Ahoy.AtSea.IslandShape.Caves = System.Environment.GetEnvironmentVariable("CAVES") == "1"; break; case "nosea": Ahoy.AtSea.OpenSea.Enabled = false; break; case "sail": Run.RequestSail(); break; case "idle": Captain.Idle = true; break; case "busy": Captain.Idle = false; break; case "again": Captain.Instance.AtSeaAgain(); break;
            case "begin": Lucky(); Together.Begin(); break; case "solo": Run.RequestStart(); break; case "restart": Run.RequestRestart(); break; case "title": Run.RequestTitle(); break;
            default: Captain.Plan = what; break;
        }
    }
    /// The dice that the game throws unseen, from a number that can be given again.
    static void Lucky() => typeof(RunDirector).GetField("_rng", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(RunDirector.Current, new System.Random(int.Parse(System.Environment.GetEnvironmentVariable("LUCK"))));
    static bool Hit;
    /// No banks close by: a slope to walk on, not to climb.
    static bool Even(Ahoy.AtSea.LegSea g, Vector3 l) { for (float x = -5f; x <= 5f; x += 0.5f) for (float z = -5f; z <= 5f; z += 0.5f) if (g.Plan.Shape.Normal(l.x + x, l.z + z).y < 0.88f) return false; return true; }
    static string V(Vector3 v) => $"{v.x:0.0},{v.y:0.0},{v.z:0.0}";
    public static string Get(string what)
    {
        var c = Captain.Instance; var s = Together.Session;
        if (what.StartsWith("body ")) return BodyBot.Ask(what.Substring(5));
        if (what.StartsWith("hand ")) return HandBot.Ask(what.Substring(5));
        if (what.StartsWith("number ")) return ItemCatalog.All.FindIndex(d => d.Id == what.Substring(7)) + "";
        switch (what)
        {
            case "state": return Run.State.ToString(); case "clock": return Run.Elapsed.ToString("R"); case "phase": return s == null ? "None" : s.Phase.ToString(); case "on": return Duo.On + ""; case "live": return Duo.Live + ""; case "unsaid": return Together.Unsaid + "";
            case "variant": return RunDirector.Current.Variant.Trim + ""; case "sea": return ShipMotion.SeaTime.ToString("R"); case "raft": { var p = Raft.Current.transform.position; return $"{p.x:R} {p.y:R} {p.z:R}"; }
            case "cargo": return string.Join(" ", (Raft.Current?.Cargo.Select(d => d.Id)) ?? new string[0]); case "load": return Raft.Current?.Load + ""; case "crew": return string.Join(" ", Raft.Current.Crew.OrderBy(x => x)); case "sunk": return string.Join(" ", HaulResult.Lost.Select(d => d.Id).OrderBy(x => x));
            case "items": return string.Join(" ", ItemSpawner.Live.Where(i => i != null).OrderBy(i => i.Number).Select(i => i.Number + (i.Aboard ? "A" : i.Held ? "H" : "L"))); case "places": return string.Join(" ", ItemSpawner.Live.Where(i => i != null && !i.Aboard && !i.Held && i.gameObject.activeInHierarchy).Select(i => $"{i.Number}:{i.transform.position.x:R}:{i.transform.position.y:R}:{i.transform.position.z:R}"));
            case "me": { var p = c.transform.position; return $"{p.x:R} {p.y:R} {p.z:R}"; } case "friend": { var f = Duo.Friend; if (f == null) return ""; var p = f.transform.position; return $"{p.x:R} {p.y:R} {p.z:R}"; } case "friendholds": return Duo.Friend == null ? "-" : string.Join(" ", Duo.Friend.Held.Select(d => d.Id).OrderBy(x => x)); case "holds": return string.Join(" ", c.Hands.Held.Select(d => d.Id).OrderBy(x => x));
            case "survived": return HaulResult.Survived + ""; case "result": return HaulResult.Survived + " " + HaulResult.Score + " " + HaulResult.LeftBehind; case "ending": return HaulResult.Ending + ""; case "score": return HaulResult.Score + "";
            case "fates": return Duo.On ? string.Join(",", Duo.World.Fates) : ""; case "did": return $"took {c.Took} missed {c.Lost} threw {c.Threw}"; case "objects": return Resources_Count() + ""; case "mates": return Duo.On ? string.Join(",", Duo.World.Mates.Select(m => m.Phase)) : ""; case "spot": return V(c.transform.position);
            case "away": return string.Join(" ", RunDirector.Current.GetComponentsInChildren<CrewFigure>(true).Where(f => f.Mind.Away).Select(f => f.Mind.Id));
            // Every numbered thing there is to see here, how often, and what has it: A aboard, M in these hands, F in the friend's, L lying about.
            // What ought to lie about on the island, by number, from the lists the game works through.
            case "meant":
            {
                var g = Ahoy.AtSea.LegSea.Current; if (g?.Leg.Shore == null) return ""; const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic; object Of(object o, string f) => o?.GetType().GetField(f, F).GetValue(o); int Many(object l) => (l as System.Collections.ICollection)?.Count ?? 0;
                var n = new SortedSet<int>(g.Leg.Shore.Washed.Select(x => x.Number)); int log = ItemCatalog.All.Count;
                for (int i = 0; i < Math.Min(ItemCatalog.Driftwood, Many(Of(g.Fire, "beach"))); i++) n.Add(log + i); int spots = Many(Of(g.Angling, "places")); for (int i = 0; i < Math.Min(spots, ItemCatalog.Branches); i++) n.Add(ItemCatalog.FirstBranch + i); if (spots > ItemCatalog.Branches) n.Add(ItemCatalog.HooksNumber); if (g.Making != null) for (int i = 0; i < Math.Min(ItemCatalog.Vines, Many(Of(g.Making, "places"))); i++) n.Add(ItemCatalog.FirstVine + i);
                foreach (var h in Of(Of(g, "hut"), "finds") as List<Ahoy.AtSea.HutFinds.Find> ?? new List<Ahoy.AtSea.HutFinds.Find>()) n.Add(h.Number); foreach (var part in new[] { "cave", "nooks" }) foreach (var k in Of(Of(g, part), "things") as List<int> ?? new List<int>()) if (k >= 0) n.Add(k); return string.Join(" ", n);
            }
            case "build": return BuildBot.Say();
            case "about": return string.Join(" ", ItemSpawner.Live.Where(i => i != null && i.Number >= 0 && i.gameObject.activeInHierarchy).OrderBy(i => i.Number).Select(i => i.Number + (i.Aboard ? "A" : c.Hands.Has(i) ? "M" : i.Held ? "F" : "L")));
            // Every growth: strokes left, and whether one still runs into it.
            case "growth": { var g = Ahoy.AtSea.LegSea.Current; if (g == null) return ""; const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic; var l = (System.Collections.IList)typeof(Ahoy.AtSea.LegSea).GetField("growths", F).GetValue(g); return string.Join(" ", l.Cast<object>().Select(o => { var w = (Collider)o.GetType().GetField("wall", F).GetValue(o); return g.State.Spots[(int)o.GetType().GetField("spot", F).GetValue(o)] + (w == null ? "?" : w.enabled ? "S" : "O"); })); }
            case "whereabouts": { var g = Ahoy.AtSea.LegSea.Current; if (g == null) return ""; var l = g.Plan.Island.ToLocal(g.State.At); return $"{g.State.Time:0} s, island's {l.x:0.0},{l.y:0.0}, {g.Plan.Island.Off(g.State.At):0} m off, aground {g.State.Aground}, ground {g.Plan.Shape.Height(l.x, l.y):0.0}, heading {g.State.Heading:0} to {Ahoy.AtSea.Chart2.Heading(g.Plan.Island.At - g.State.At):0}, load {Raft.Current?.Load}"; }
            case "burning": return string.Join(" ", ItemSpawner.Live.Where(i => i != null && i.Lit && i.gameObject.activeInHierarchy).Select(i => i.Def.Id).OrderBy(x => x)); case "flame": return (Ahoy.AtSea.LegSea.Current?.Making?.Flame(c) ?? false) + ""; case "time": return (Ahoy.AtSea.LegSea.Current?.State.Time ?? 0f) + ""; case "rich": return (Ahoy.AtSea.LegSea.Current?.State.Fire.Rich ?? false) + "";
            case "crowd": { var g = Ahoy.AtSea.LegSea.Current; const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic; return g == null ? "" : $"{g.State.Frame.Room} for {typeof(Ahoy.AtSea.LegSea).GetMethod("People", F).Invoke(g, new object[] { true })}, held {g.Leg.Voyage?.HoldFast}, {string.Join(",", g.State.Crew.Select(m => m.Phase))}"; }
            case "hit": return Hit + "";
            case "right": return Ahoy.AtSea.LegSea.Current.Leg.Plan.Cairns.Ready ? Ahoy.AtSea.LegSea.Current.Leg.Plan.Cairns.Right + "" : "";
            case "dug": return Ahoy.AtSea.LegSea.Current == null ? "" : string.Join(" ", Ahoy.AtSea.LegSea.Current.State.Cairns);
            case "crabtoo": return Claimed + " " + Robbed;
            case "agreed": return !Duo.On ? "" : string.Join(" ", Duo.World.Things.Select((t, i) => (t, i)).Where(x => x.t.Place != Place.Sunk).Select(x => x.i + (x.t.Place == Place.Aboard ? "A" : x.t.Place == Place.Held ? x.t.Who == Duo.Me ? "M" : "F" : x.t.Place == Place.Lashed ? "T" : "L")));
            case "order": { var l = (System.Collections.IList)typeof(Raft).GetField("_stowed", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(Raft.Current); return string.Join(" ", l.Cast<object>().Select(o => (ItemObject)o.GetType().GetField("Item").GetValue(o)).Select(i => i == null ? "none" : $"{i.Def.Id}:{i.Number}:{(Duo.On && i.Number >= 0 ? Duo.World.Things[i.Number].Order : -1)}")); }
            case "packed": return string.Join(" ", ItemSpawner.Live.Where(i => i != null && i.Aboard && i.Number >= 0).OrderBy(i => i.Number).Select(i => $"{i.Number}@{i.transform.localPosition.x:0.000},{i.transform.localPosition.y:0.000},{i.transform.localPosition.z:0.000}"));
            case "low": { string bad = ""; foreach (var i in ItemSpawner.Live) if (i != null && i.Number >= 0 && !i.Aboard && !i.Held && i.gameObject.activeInHierarchy) { var p = i.transform.position; float g = Ground.At(p.x, p.z, out _); var l = Ahoy.AtSea.LegSea.Current; /* the ground here knows no cave: what lies in one is right */ if (p.y < g - 0.6f && !(l != null && l.Plan.Shape.Under != null && l.Plan.Shape.Under.Holds(l.Island.transform.InverseTransformPoint(p), 0.5f))) bad += $"{i.Number} {p.y - g:0.0} "; } return bad; }
            case "gathered": return $"picked {c.Picked} beaten {c.Beaten} flung {c.Flung} laid {c.Laid}";
            case "netinfo": return s == null ? "" : LineMeter.Say(s);
            case "called": return Together.FriendName + "|" + Duo.FriendName + "|" + Duo.FriendNamed;
            case "lift": { var l = Duo.Lift; return l.On ? l.Kind + " " + l.By : "-"; } case "up": return c.Lifted + ""; case "hauling": return c.Feet.Hauling + ""; case "grounded": return c.Feet.Grounded + ""; case "swims": return c.InWater + ""; case "asked": { bool p = Captain.Press; Captain.Press = false; return p + ""; }
            case "ground": { var p = c.transform.position; return Ground.At(p.x, p.z, out _).ToString("R"); } case "friendground": { var f = Duo.Friend; if (f == null) return "-100"; var p = f.transform.position; return Ground.At(p.x, p.z, out _).ToString("R"); }
            case "hill": { var g = Ahoy.AtSea.LegSea.Current; for (float r = 4f; r < 30f; r += 1f) for (int i = 0; i < 24; i++) { var l = new Vector3(r * Mathf.Sin(i * 0.2618f), 0f, r * Mathf.Cos(i * 0.2618f)); float h = g.Plan.Shape.Height(l.x, l.z); if (h > 1.2f && g.Plan.Shape.Normal(l.x, l.z).y is var up && up > 0.93f && up < 0.985f && Even(g, l)) { l.y = h; var w = g.Island.transform.TransformPoint(l); return $"{w.x:R} {w.y:R} {w.z:R}"; } } return ""; }
            case "reaches": { var p = c.transform.position; string o = ""; for (float y = 2f; y < 4.5f; y += 0.1f) if (Lifting.Reaches(c, new Vector3(p.x, p.y - (c.Lifted ? Lifting.Shoulder : 0f) + y, p.z))) o = y.ToString("0.0"); return o; }
            // Host: whether she could stand at the far end of what a captain carries, by the ground she walks on herself.
            case "room": { object Of(object o, string n) => o.GetType().GetField(n, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public).GetValue(o); var sc = (Ahoy.AtSea.ShoreCrew)Of(Of(Ahoy.AtSea.LegSea.Current, "crew"), "crew"); if (sc == null) return "none"; string all = "";
                foreach (var q in sc.Scene.Captains) { var e = q.At + Ahoy.AtSea.Chart2.Dir(q.Heading) * q.Reach; float up = sc.Scene.Ground.Height(e) - sc.Scene.Ground.Height(q.At); all += $"[{(sc.Scene.Ground.Stand(e) && Math.Abs(up) < 0.95f ? "room" : "shut")} up {up:0.00}]"; } return all; }
            // What Pip is seen to do in his seat, which seat, and the leak with his pillow in it.
            case "pip": { var f = Raft.Current?.GetComponentsInChildren<CrewFigure>(true).FirstOrDefault(k => k.Mind.Id == "pip" && k.Mind.Now.Phase == CrewPhase.Seated); return f == null ? "-" : $"{((CrewBody)typeof(CrewFigure).GetProperty("Body", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(f)).Now} {f.Mind.Now.Seat} {Ahoy.AtSea.LegSea.Current?.State.Raft.Pillow}"; }
            case "dance": { string o = ""; foreach (var f in Raft.Current.GetComponentsInChildren<CrewFigure>(true).OrderBy(k => k.Mind.Id)) o += f.Dancing.On ? $"{f.Mind.Id}:{f.Dancing.Act}:{f.Dancing.At.x:0.0},{f.Dancing.At.y:0.0} " : f.Mind.Id + ":still "; return o.Trim(); }
            case "round": { string o = ""; foreach (var f in Raft.Current.GetComponentsInChildren<CrewFigure>(true).OrderBy(k => k.Mind.Id)) if (f.Dancing.On) o += f.Dancing.Round.ToString("R") + " "; return o.Trim(); }
            case "seated": { foreach (var f in Raft.Current.GetComponentsInChildren<CrewFigure>(true)) if ((f.transform.localPosition - RaftRules.CrewSeat(f.Mind.Now.Seat)).magnitude > 0.01f || f.Dancing.On) return "no"; return "yes"; }
            case "keg": { int n = ItemCatalog.All.FindIndex(d => d.Id == "keg"); var i = ItemSpawner.Live.FirstOrDefault(k => k != null && k.Number == n && k.gameObject.activeInHierarchy); return n + (i == null ? " gone" : i.Aboard ? " aboard" : i.Held ? " held" : " lies"); }
            case "oda": { var g = Ahoy.AtSea.LegSea.Current; if (g == null) return "None 0"; var m = g.State.Crew[1]; return $"{m.Phase} {m.With}"; } case "help": return CaptainHands.Help.ToString("R");
            case "odaat": { var f = RunDirector.Current.GetComponentsInChildren<CrewFigure>(true).Concat(Raft.Current.GetComponentsInChildren<CrewFigure>(true)).First(k => k.Mind.Id == "oda"); var p = f.transform.position; return $"{p.x:R} {p.y:R} {p.z:R}"; } case "odaseat": { var f = Raft.Current.GetComponentsInChildren<CrewFigure>(true).FirstOrDefault(k => k.Mind.Id == "oda"); return f == null ? "no" : (f.transform.localPosition - RaftRules.CrewSeat(f.Mind.Now.Seat)).magnitude < 0.01f ? "yes" : "off"; }
            case "emote": { var e = c.Emote; return e.Now == null ? "- 0" : $"{e.Now.Id} {Captain.EmoteShown:R}"; } case "friendemote": { var p = CaptainStandIn.Friend; return Duo.Friend == null || p.Act != BodyAct.Emote ? "- 0" : $"{p.Emote.Id} {p.ActTime:R}"; }
            case "heard": return (Heard == null ? "" : string.Join(" ", Heard)) + " told" + Ahoy.Audio.Rod.Told[1];
            case "claps": return Claps + ""; case "wheel": return c.EmoteWheelOpen + ""; case "looks": return Captain.Looked.magnitude.ToString("0.##");
            case "cansail": return Run.CanSail() + ""; case "atsea": return ShipMotion.AtSea + "";
            case "ship": return string.Join(" ", RunDirector.Current.transform.Cast<Transform>().Select(t => t.name + (t.gameObject.activeSelf ? "" : ":off")).OrderBy(x => x));
            case "tidy": return $"{ShipMotion.AtSea} {Look.SunOverride == null && Look.StormOverride == null && Look.RainOverride == null} {Ahoy.AtSea.LegSea.Current == null} {Raft.Current.Cargo.Count} {Raft.Current.GetComponentsInChildren<ItemObject>(true).Count(i => !i.gameObject.Dead)}";
            case "legat": { var l = Ahoy.AtSea.LegSea.Current; return l == null ? "" : $"{l.State.At.x:R} {l.State.At.y:R} {l.State.Heading:R}"; }
            case "leg": { var l = Ahoy.AtSea.LegSea.Current; if (l == null) return ""; var g = l.State; return string.Join("", g.Pieces.Take(g.PieceCount).Select(x => x.Kind + (x.Bit == 0 ? "-" : "+" + x.By) + " ")) + "/ " + string.Join(" ", g.Spots.Take(g.SpotCount)) + " / " + g.Drinks + " " + g.Meals + " " + g.Planks + " " + g.Wood; }
            // Phase, go, wounds, scrapes; and knocks heard, blows heard, times knocked in, limping, killed, meals.
            case "shark": { var g = Ahoy.AtSea.LegSea.Current; if (g == null) return "None 0 0 0 0"; var k = g.State.Shark; if (k.Phase == Ahoy.AtSea.SharkPhase.Dead) Dead = 1; return $"{k.Phase} {k.Go} {k.Wounds} {k.Scrapes} {g.State.Wear.Bits}"; }
            case "ended": return Together.Last.ToString(); case "friendact": if (Duo.Friend == null) return ""; return ((int)(typeof(FriendCaptain).GetField("_act", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(Duo.Friend) is BodyAct b ? b : BodyAct.Move)) + "";
            case "downs": return $"{c.Downs} {Captain.SharkPlan} {c.OnRaft}"; case "sharkdid": return $"{Ahoy.Audio.Shark.Knocks} {Ahoy.Audio.Shark.Hits} {c.Knocked} {Ahoy.AtSea.LegSea.Current?.Hurt.Limping} {Dead} {Ahoy.AtSea.LegSea.Current?.State.Meals} {c.Landed}/{c.Swung}";
            case "seed": return Ahoy.AtSea.LegSea.Current?.State.Seed + ""; case "aground": return Ahoy.AtSea.LegSea.Current?.State.Aground + ""; case "part": return c.Leg + ""; case "onraft": return c.OnRaft + ""; case "did_": return $"used {c.Used} rowed {c.Rowed:0}s";
            case "legtime": return (Ahoy.AtSea.LegSea.Current?.State.Time ?? 0f).ToString("R"); case "speed": return (Ahoy.AtSea.LegSea.Current?.State.Velocity.magnitude ?? 0f).ToString("R");
            case "isle": { var l = Ahoy.AtSea.LegSea.Current; return l == null ? "0" : Ahoy.AtSea.Chart2.Dist(l.State.At, l.Plan.Island.At).ToString("R"); }
            case "minds": { var g = Ahoy.AtSea.LegSea.Current; return string.Join(" | ", g.State.Crew.Select(m => $"{m.Phase} {(Ahoy.AtSea.Chart2.Dist(m.At, g.State.At)):0.0} m")) + $" used {c.Used} said {string.Join(",", g.GetComponentsInChildren<Ahoy.AtSea.LegThing>().Where(t => t.CanUse(c)).Select(t => t.Prompt + (t.PromptPoint - c.transform.position).magnitude.ToString("0.0")))}"; }
            case "onher": { var r = CrewRig.Current; return string.Join(" ", Enumerable.Range(0, r.Count).Where(i => r.Seat(i, out _)).Select(i => r.Id(i))); }
            case "meon": { var p = c.OnRaft ? Raft.Current.transform.InverseTransformPoint(c.transform.position) : c.transform.position; return $"{(c.OnRaft ? 1 : 0)} {p.x:R} {p.y:R} {p.z:R} {(c.OnRaft ? c.transform.eulerAngles.y - Raft.Current.transform.eulerAngles.y : c.transform.eulerAngles.y):R}"; }
            case "friendon": { var f = Duo.Friend; if (f == null) return ""; var p = f.Aboard ? Raft.Current.transform.InverseTransformPoint(f.transform.position) : f.transform.position; return $"{(f.Aboard ? 1 : 0)} {p.x:R} {p.y:R} {p.z:R} {(f.Aboard ? f.transform.eulerAngles.y - Raft.Current.transform.eulerAngles.y : f.transform.eulerAngles.y):R}"; }
            case "left": { var g = Ahoy.AtSea.LegSea.Current; return g == null ? "" : $"{g.State.Left("hardtack")} {g.State.Left("limes")} {g.State.Left("water")} {g.State.Left("rum")} {g.State.Drinks}"; }
            case "tackle": return $"{ItemCatalog.HooksNumber} {ItemCatalog.FirstBranch} {ItemCatalog.PoleNumber} {ItemCatalog.FirstFish}"; case "rod": return c.Fishy; case "bit": return $"{c.Bit.Any} {c.Bit.Cast} {c.Bit.Kind} {c.Bit.Seed}"; case "fished": return $"{c.Cast_} {c.Landed_} {c.Lost_}";
            // The friend's fishing as it is drawn here: how it stands, how far the float is from the place it's at there, and whether the pole is to be seen.
            case "friendrod": { var f = Duo.Friend; if (f == null) return "- - -"; object Of(object o, string n) => o.GetType().GetField(n, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(o); var s_ = ((CaptainState)Of(f, "_s")).Fish; var show = (FishShow)Of(f, "_fish"); return $"{(Captain.RodState)s_.Rod} {(Ahoy.AtSea.FishPhase)s_.Phase} {(Ahoy.AtSea.FishKind)s_.Kind} {(show != null && show.Out)} {s_.Near(f.transform.position).x:R} {s_.Near(f.transform.position).z:R}"; }
            case "float": return $"{c.Float.x:R} {c.Float.z:R}"; case "fishleft": { var g = Ahoy.AtSea.LegSea.Current; return string.Join(" ", Enumerable.Range(0, ItemCatalog.Fishes).Select(i => g.State.Helpings(i))); } case "food": return Ahoy.AtSea.LegSea.Current.State.Food.ToString("R");
            case "crab": return CrabBot.Say(); case "crabgap": return CrabBot.Gap(); case "crabmind": return CrabBot.Mind(); case "crabat": return CrabBot.At(); case "crabloot": return CrabBot.Loot(); case "crabdid": return CrabBot.Grabbed;
            case "chart": return ChartBot.Say(); case "offers": return ChartBot.Offers(); case "seen": return ChartBot.Sees(); case "made": return MakeBot.Say(); case "fits": return MakeBot.Fit(); case "book": return MakeBot.Book();
            case "fire": return FireBot.Say(); case "hull": return MendBot.Say(); case "craft": return MendBot.Craft(); case "rigs": { var g = Ahoy.AtSea.LegSea.Current; return g == null ? "" : $"{g.State.Rigs.First:x} {g.State.Rigs.Second:x} {g.State.Made:x}"; } case "job": return FireBot.Job();
            case "lit": return ItemSpawner.Live.First(i => i != null && i.Def.Id == "lantern").Lit + "";
            case "arms": { var g = Ahoy.AtSea.LegSea.Current; if (g == null) return ""; string o = ""; foreach (var m in g.State.Crew) for (int k = 0; k < m.Arms; k++) o += m.Arm(k) + "@" + m.Phase + " "; return o + "held " + string.Join(" ", ItemSpawner.Live.Where(i => i != null && i.Held && i.gameObject.activeInHierarchy).Select(i => i.Number + ":" + (i.transform.parent != null ? i.transform.parent.name : "-"))); }
            case "second": { var g = Ahoy.AtSea.LegSea.Current; return g == null ? "" : g.Plan.AtSecond + ""; } case "wayoff": { var g = Ahoy.AtSea.LegSea.Current; return g?.Plan.Other == null ? "999" : g.Plan.Other.Off(g.State.At).ToString("R"); }
            // Everything that lies loose: on which of the two islands, or in the water.
            case "lies": { var g = Ahoy.AtSea.LegSea.Current; if (g == null) return ""; string On(Vector3 v) { var q = g.Plan.OnChart(v); return g.Plan.Island.Off(q) < 0f ? g.Plan.AtSecond ? "2" : "1" : g.Plan.OnOther(q) ? g.Plan.AtSecond ? "1" : "2" : "w"; } return string.Join(" ", ItemSpawner.Live.Where(i => i != null && i.Number >= 0 && !i.Aboard && !i.Held && i.gameObject.activeInHierarchy).OrderBy(i => i.Number).Select(i => i.Number + ":" + On(i.transform.position) + (i.Number < ItemCatalog.All.Count ? "s" : "w"))); }
            case "prompts": return string.Join("|", Ahoy.AtSea.LegSea.Current.GetComponentsInChildren<Ahoy.AtSea.LegThing>().Where(t => t.gameObject.activeInHierarchy).Select(t => t.Prompt).OrderBy(x => x));
            case "needs": { var g = Ahoy.AtSea.LegSea.Current; var k = g.State; return $"{k.Food:R} {k.Water:R} {k.Cask} {k.Tin} {k.Net} {k.Jug} {k.Drinks} {k.Meals} {k.Planks}"; }
            case "attempt": return Duo.On ? Duo.World.Attempt + "" : "";
            case "aboutship": return string.Join(" ", RunDirector.Current.GetComponentsInChildren<CrewFigure>(true).Where(f => f.transform.localScale.x > 0f).Select(f => f.Mind.Id).OrderBy(x => x));
            case "crewstate": return string.Join(" ", RunDirector.Current.GetComponentsInChildren<CrewFigure>(true).Select(f => f.Mind.Id + ":" + f.Mind.Now.Phase).OrderBy(x => x));
        }
        return "?";
    }
    static int Resources_Count() => RunDirector.Current.GetComponentsInChildren<Transform>(true).Length;
}
