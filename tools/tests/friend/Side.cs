// One PC with a person at it: the game's own captain and input, and a hand that presses keys or a pad. Driven from outside with nothing but strings and bytes.
using System;
using System.Linq;
using System.Reflection;
using Ahoy;
using Ahoy.AtSea;
using Ahoy.Net;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

public static class Side
{
    sealed class Pipe : ILink, ILinkMaker
    {
        public Func<bool> There; public Func<byte[], int> Read; public Action<byte[], int, bool> Write; bool _host, _shut, _was; int _peer;
        public bool Ready => true; public ILink Host() { _host = true; _shut = false; return this; } public ILink Join(string c) { _host = false; _shut = false; return this; }
        public bool IsHost => _host; public LinkState State => _shut ? LinkState.Closed : There() ? LinkState.Joined : _was && !_host ? LinkState.Closed : _host ? LinkState.Waiting : LinkState.Opening; public Fault Why => Fault.LostTouch; public string Code => "TEST"; public int Peer => _peer; public int MaxMessage => 1100;
        public void Tick() { bool t = There(); if (t && !_was) _peer++; _was |= t; } public bool SendReliable(byte[] d, int n) { if (State != LinkState.Joined) return false; Write(d, n, true); return true; } public bool SendLatest(byte[] d, int n) { if (State != LinkState.Joined) return false; Write(d, n, false); return true; }
        public int Receive(byte[] into) => State == LinkState.Joined ? Read(into) : 0; public void Flush() { } public void DropPeer() { } public void Close() => _shut = true;
    }
    const BindingFlags Own = BindingFlags.Instance | BindingFlags.NonPublic; static Pipe _pipe; static Captain Me; static LegSea Sea => LegSea.Current; static LegBody Flesh => Sea?.Body; static CaptainHands Hands => CaptainHands.Own; static readonly System.Collections.Generic.List<string> Heard = new System.Collections.Generic.List<string>();
    static Keyboard K; static Mouse M; static Gamepad P; static bool _pad, _goes; static float _ring, _most; static string _acts = "", _why = ""; static Vector2 _stick; static float _look = float.NaN;

    public static void Boot(int seed, double clock, Func<bool> there, Func<byte[], int> read, Action<byte[], int, bool> write)
    {
        Engine.Floor = p => ShipMotion.AtSea ? Ground.At(p.x, p.z, out _) : ShipSolids.OverHull(p) ? ShipSolids.FloorBelow(p.x, p.z, p.y) : -1000f; Ground.Open = true; Ground.Floor = 0f; Time.Exact = clock; Time.Real = clock * 3 + 100; _pipe = new Pipe { There = there, Read = read, Write = write };
        K = Keyboard.current = new Keyboard(); M = Mouse.current = new Mouse(); P = Gamepad.current = new Gamepad(); Gamepad.all.Add(P);
        Engine.Load(); PlayerPrefs.SetInt((string)typeof(Practice).GetField("SeenKey", BindingFlags.Static | BindingFlags.NonPublic).GetRawConstantValue(), 1); Ground.Land = new GameObject("land").AddComponent<MeshCollider>(); new GameObject("input").AddComponent<InputReader>();
        var g = new GameObject("captain"); g.transform.SetParent(new GameObject("player").transform, false); g.AddComponent<CharacterController>(); Me = g.AddComponent<Captain>(); var on = Sfx.PlayAt; Sfx.PlayAt = (id, at, v) => { if (Heard.Count < 500) Heard.Add(id); on(id, at, v); };
    }

    public static void Frame(double dt)
    {
        Person((float)dt); Engine.Frame(dt); foreach (var b in K.All.Concat(P.All)) b.Was = b.Down; M.leftButton.Was = M.leftButton.Down; M.rightButton.Was = M.rightButton.Down;
        if (Me == null || Flesh == null) return; if (_ring > 0f && Captain.HoldProgress <= 0f) _why = $"let go of at {_ring:0.00}, {Get("both")}, beside {Flesh.Beside}, grounded {Get("grounded")}, {Me.Act}, held {Controls.UseHeld} {Controls.PeeHeld}, {(Me.transform.position - (Duo.Friend != null ? Duo.Friend.transform.position : default)).ToString()}"; _ring = Captain.HoldProgress; _most = Mathf.Max(_most, _ring); string a = Me.Act.ToString(); if (!_acts.EndsWith(" " + a)) _acts += " " + a;
    }

    /// Eyes on the friend or some way round from them, and the feet towards them, by mouse and keys or by the two sticks.
    static void Person(float dt)
    {
        if (_tap > 0 && --_tap == 0) Button("book").Down = false; var move = _stick; var look = Vector2.zero; var f = Duo.Friend; if (Me != null && f != null && f.Shown && !float.IsNaN(_look))
        {
            var to = f.transform.position - Me.transform.position; to.y = 0f; float want = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg + _look, off = Mathf.DeltaAngle(Me.Rig.Yaw, want); look.x = Mathf.Clamp(off * 8f, -300f, 300f);
            if (_goes) { if (Flesh != null && Flesh.Beside && to.magnitude < Stop) _goes = false; else { float turn = Mathf.DeltaAngle(Me.Rig.Yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg) * Mathf.Deg2Rad; move = new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)); } }
        }
        M.delta.Now = _pad ? Vector2.zero : new Vector2(look.x * dt / 0.075f, 0f); P.rightStick.Now = _pad ? new Vector2(Mathf.Clamp(look.x / 120f, -0.9f, 0.9f), 0f) : Vector2.zero; P.leftStick.Now = _pad ? move : Vector2.zero;
        K.wKey.Down = !_pad && move.y > 0.38f; K.sKey.Down = !_pad && move.y < -0.38f; K.dKey.Down = !_pad && move.x > 0.38f; K.aKey.Down = !_pad && move.x < -0.38f;
    }
    static float Stop = 1.6f; static int _tap;
    static ButtonControl Button(string b) => b switch { "use" => _pad ? P.buttonNorth : K.rKey, "pee" => _pad ? P.dpad.left : K.pKey, "grab" => _pad ? P.buttonWest : K.eKey, "jump" => _pad ? P.buttonSouth : K.spaceKey, "book" => _pad ? P.dpad.right : K.bKey, "drop" => _pad ? P.buttonEast : K.qKey, _ => throw new Exception("no button " + b) };

    public static string Errors() { var s = string.Join("\n", Engine.Errors); Engine.Errors.Clear(); return s; }
    static object Of(object o, string f) => o.GetType().GetField(f, Own).GetValue(o);
    public static void Do(string what)
    {
        var a = what.Split(' '); float N(int i) => float.Parse(a[i]);
        switch (a[0])
        {
            case "host": Together.Host(_pipe); return; case "join": Together.Join(_pipe, "TEST"); return; case "begin": Together.Begin(); return; case "sail": Run.RequestSail(); return;
            case "rules": OpenSea.Enabled = IslandShape.Bigger = IslandShape.Caves = true; OpenSea.Alone = OpenSea.ForTwo = LegMore.Body | LegMore.Fire | LegMore.WashedUp | LegMore.Making; Using.Enabled = Swing.Enabled = Fishing.Enabled = true; return;
            // Host: off the ship at once, by themselves.
            case "away": foreach (var c in RunDirector.Current.GetComponentsInChildren<CrewFigure>(true)) c.Mind.Lose(); Me.Teleport(Raft.Current.transform.TransformPoint(new Vector3(0.2f, 0.05f, 0.35f)), 0f); return;
            case "finish": typeof(RunDirector).GetMethod("Finish", Own).Invoke(RunDirector.Current, new object[] { Ending.Aboard }); return;
            case "ashore": Ground.Floor = -200f; Ground.Boards = Raft.Current.GetComponentInChildren<BoxCollider>(); ShipMotion.Gale = 0f; Sea.Leg.Shore?.Finish(); return;
            case "pad": foreach (var b in K.All.Concat(P.All)) b.Down = false; _pad = a[1] == "1"; if (_pad) P.rightStickButton.Down = true; return;
            case "rested": P.rightStickButton.Down = false; return;
            case "hold": Button(a[1]).Down = true; return; case "book": Button("book").Down = true; _tap = 2; return; case "let": foreach (var b in K.All.Concat(P.All)) b.Down = false; return;
            case "stick": _stick = new Vector2(N(1), N(2)); return; case "look": _look = a.Length > 1 ? N(1) : float.NaN; return; case "go": _look = 0f; _goes = true; Stop = a.Length > 1 ? N(1) : 1.6f; return; case "stay": _goes = false; return;
            case "below": Ground.Below = a[1] == "1"; return;
            case "place": Me.ControlEnabled(true); Me.Teleport(new Vector3(N(1), N(2) + 50f, N(3)), N(4)); Me.Teleport(new Vector3(N(1), N(2) + 0.02f, N(3)), N(4)); return;
            case "stand": { /* round the place N1, N2, N3: this far off, this way or the next where no trunk or bank is between */ var m = new Vector3(N(1), N(2), N(3)); var g = m; for (int i = 0; i < 24; i++) { float w = (N(5) + i * 15f) * Mathf.Deg2Rad; bool open = true; float last = m.y; for (float d = 0.4f; d <= N(4) + 0.4f; d += 0.2f) { g = m + new Vector3(Mathf.Sin(w), 0f, Mathf.Cos(w)) * d; g.y = Ground.At(g.x, g.z, out _); open &= Mathf.Abs(g.y - last) < 0.35f; last = g.y; } g = m + new Vector3(Mathf.Sin(w), 0f, Mathf.Cos(w)) * N(4); g.y = Ground.At(g.x, g.z, out _) + 0.05f; if (open) break; } Me.ControlEnabled(true); Me.Teleport(g + Vector3.up * 50f, 0f); Me.Teleport(g, 0f); return; }
            case "board": { var t = Raft.Current.transform; var p = t.TransformPoint(new Vector3(N(1), 0.03f, N(2))); Me.Teleport(p + Vector3.up * 50f, 0f); Me.Teleport(p, t.eulerAngles.y + N(3)); return; }
            // Host: this lies on the island, if it isn't somewhere already. / From wherever it lies into these hands.
            case "bring": foreach (var id in a.Skip(1)) { int n = ItemCatalog.All.FindIndex(d => d.Id == id); if (ItemSpawner.Live.Any(i => i != null && i.Number == n && i.gameObject.activeInHierarchy)) continue; var at = Raft.Current.transform.position + Vector3.up; if (ItemSpawner.Bring(n, at, Quaternion.identity, Sea.transform) != null) Duo.WashUp(n, at, Quaternion.identity); } return;
            case "take": foreach (var id in a.Skip(1)) { var i = ItemSpawner.Live.FirstOrDefault(x => x != null && x.Def.Id == id && x.Number >= 0 && !x.Held && x.gameObject.activeInHierarchy); if (i != null) Hands.Take(i); } return;
            case "empty": Hands.DropAll(Vector3.zero, Me.OnRaft, 0f); return;
            case "fell": Flesh.Hurt((Blow)Enum.Parse(typeof(Blow), a[1]), (HurtBy)Enum.Parse(typeof(HurtBy), a[2])); return;
            // Something runs into them and throws them back from the friend. / They are set down two steps off.
            case "push": { var d = Me.transform.position - Duo.Friend.transform.position; d.y = 0f; Me.Stumble(d.normalized * N(1) + Vector3.up * 2f, 0.5f); return; } case "shift": { var d = Me.transform.position - Duo.Friend.transform.position; d.y = 0f; Me.Teleport(Me.transform.position + d.normalized * 1.9f, 0f); return; }
            // Host: both as good as new, or this much water in one of them.
            case "well": { var m = Sea.Leg.Voyage.Bodies; foreach (var o in (Array)Of(m, "c")) { foreach (var f in new[] { "Limp", "Weak", "Nicks", "Faint" }) o.GetType().GetField(f).SetValue(o, 0f); o.GetType().GetField("Time").SetValue(o, 99f); if (o.GetType().GetField("Phase").GetValue(o) is DownPhase.Down) o.GetType().GetMethod("Go").Invoke(o, new object[] { DownPhase.Up }); } for (int i = 0; i < 2; i++) { m.Self(i).Food = m.Self(i).Water = 0.8f; } return; }
            case "water": Sea.Leg.Voyage.Bodies.Self((int)N(1)).Water = N(2); return;
            case "menu": Run.MenuOpen = a[1] == "1"; return; case "fresh": _acts = ""; _most = 0f; Heard.Clear(); return;
        }
        throw new Exception("no such thing: " + what);
    }

    public static string Get(string what)
    {
        var a = what.Split(' ');
        switch (a[0])
        {
            case "state": return Run.State.ToString(); case "phase": return Together.Session == null ? "None" : Together.Session.Phase.ToString(); case "ready": return (Sea?.Leg.Shore != null && Sea.Leg.Shore.Ready) + "";
            case "both": { if (Flesh == null) return "- -"; string One(int w) { var n = Flesh.Now(w); return $"{n.Phase}/{n.How}{(n.Limps ? "/limps" : "")}{(n.Weak > 0f ? "/weak" : "")}{(n.Last ? "/last" : "")}"; } return One(0) + " " + One(1); }
            case "why": { object C(string f) => typeof(Captain).GetProperty(f, Own | BindingFlags.Static | BindingFlags.Public)?.GetValue(Me); return string.Join(" ", new[] { "Threatened", "Carrying", "Eating", "Striking", "Making", "Paddling", "Reads" }.Where(f => C(f) is true)) + " / " + _why; } case "about": return string.Join(" ", ItemSpawner.Live.Where(i => i != null && i.Number >= 0 && i.gameObject.activeInHierarchy).Select(i => i.Def.Id + (i.Held ? "/held" : i.Aboard ? "/raft" : "")));
            case "limp": return Flesh.Now((int)float.Parse(a[1])).Limp.ToString("0"); case "words": return Me.UseWords; case "focus": return Me.Focus?.Prompt ?? "-"; case "can": return Me.Focus == null ? "-" : Me.Focus.CanUse(Me) + ""; case "act": return Me.Act.ToString(); case "acts": return _acts.Trim(); case "ring": return _ring.ToString("R"); case "most": return _most.ToString("R"); case "heard": return string.Join(" ", Heard);
            case "beside": return Flesh.Beside + ""; case "reads": return typeof(Captain).GetProperty("Reads", Own | BindingFlags.Public | BindingFlags.Static).GetValue(Me) + ""; case "wet": return Me.InWater + ""; case "may": return Flesh.MayWake + ""; case "went": return _goes + ""; case "grounded": return ((CaptainMotor)typeof(Captain).GetField("_motor", Own).GetValue(Me)).Grounded + ""; case "onraft": return Me.OnRaft + ""; case "yaw": return Me.transform.eulerAngles.y.ToString("R"); case "view": return Me.Rig.Yaw.ToString("R");
            case "me": { var p = Me.transform.position; return $"{p.x:R} {p.y:R} {p.z:R}"; } case "friend": { var p = Duo.Friend.transform.position; return $"{p.x:R} {p.y:R} {p.z:R}"; } case "friendact": return ((CaptainPose)typeof(FriendCaptain).GetField("_pose", Own).GetValue(Duo.Friend)).Act + "";
            // How far from where the clips want them: before the friend's feet, by so much.
            case "off": { if (!Flesh.Helping(Duo.Me, out _, out _, out float before)) return "-1"; var l = Duo.Friend.transform; var d = l.position + l.forward * before - Me.transform.position; d.y = 0f; return d.magnitude.ToString("R"); }
            case "holds": return string.Join(" ", Hands.Held.Select(d => d.Id).OrderBy(x => x)); case "left": return string.Join(" ", new[] { "hardtack", "limes", "water", "rum" }.Select(i => Sea.State.Left(i))); case "loose": return string.Join(" ", ItemSpawner.Live.Where(i => i != null && i.gameObject.activeInHierarchy && !i.Held && !i.Aboard && i.Number >= 0 && (i.transform.position - Me.transform.position).sqrMagnitude < 9f).Select(i => i.Def.Id)); case "glyph": return Controls.Glyph(Ahoy.Act.Use) + " " + Controls.Glyph(Ahoy.Act.Pee);
            case "spot": return Spot(a[1], int.Parse(a[2]));
        }
        throw new Exception("no such thing: " + what);
    }

    /// The nth place of this kind on the island, with room for two.
    static string Spot(string kind, int n)
    {
        var s = Sea.Plan.Shape; var isle = Sea.Island.transform; string At(Vector3 l) { var w = isle.TransformPoint(l); return $"{w.x:R} {w.y:R} {w.z:R}"; }
        if (kind == "cave") { var u = s.Under; if (u == null) return ""; for (int k = 0; k < 4000; k++) { float a = k * 2.4f, r = Mathf.Sqrt(k / 4000f) * 11f, x = u.Pool.x + Mathf.Sin(a) * r, z = u.Pool.z + Mathf.Cos(a) * r; bool all = true; for (int i = 0; i < 12 && all; i++) { var q = new Vector3(x + Mathf.Sin(i * 0.5236f) * 2f, 0f, z + Mathf.Cos(i * 0.5236f) * 2f); q.y = u.Floor(q.x, q.z); all = u.Holds(q) && q.y > 0.15f; } if (all && n-- == 0) return At(new Vector3(x, u.Floor(x, z), z)); } return ""; }
        for (int k = 0; k < 9000; k++)
        {
            float a = k * 2.4f, r = Mathf.Sqrt(k / 9000f) * s.Extent, x = Mathf.Sin(a) * r, z = Mathf.Cos(a) * r, h = s.Height(x, z), up = s.Slope(x, z); if (s.Blocks(x, z, 1.4f) || !Sea.Leg.Shore.Reached(x, z)) continue; bool even = true; for (int i = 0; i < 12 && even; i++) { float q = s.Slope(x + Mathf.Sin(i * 0.5236f) * 1.5f, z + Mathf.Cos(i * 0.5236f) * 1.5f); even = q < 50f && Mathf.Abs(q - up) < (kind == "steep" ? 22f : 9f); } for (int i = 0; i < 12 && even; i++) { float qx = x + Mathf.Sin(i * 0.5236f) * (i % 3) * 0.5f, qz = z + Mathf.Cos(i * 0.5236f) * (i % 3) * 0.5f; var w = isle.TransformPoint(new Vector3(qx, 0f, qz)); even = Mathf.Abs(Ground.At(w.x, w.z, out _) - s.Height(qx, qz)) < 0.2f; } if (!even) continue;
            if (kind == "sand" ? h > 0.4f && h < 1.1f && up < 8f : kind == "level" ? h > 1.6f && up < 7f : kind == "slope" ? h > 1.4f && up > 14f && up < 26f : h > 1.4f && up > 28f && up < 44f) if ((n -= 1) < 0) return At(new Vector3(x, h, z));
        }
        return "";
    }
}
