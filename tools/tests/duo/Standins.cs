// The parts of the game that need the real engine, cut down to what a run for two asks of them.
using System;
using System.Collections.Generic;
using Ahoy.Net;
using UnityEngine;
namespace Ahoy
{
    public enum CrewAct { Cling, Wave, Leap, Run, Sit, Cheer, Work, Turn, Down, Swim, Refuse, Haul, Jig, Smooth, GiveUp, Carry, Take, SadStart, Sad, SadEnd, SadLeftStart, SadLeft, SadLeftEnd }
    public sealed class CrewLook { public string Model; public Color Coat, Skin, Hair, Legs; public Action<Transform> Extras; public float RunSpeed, SwimSpeed, StrokeAt, Hip, Arm, Thick, Shoulder, ShoulderUp, Feet, Head, Stoop, Swing, Beat; public int Strokes; public Vector3 Torso, Skull; public static readonly CrewLook Oda = new CrewLook(), Doc = new CrewLook(); }
    public sealed class CrewBody { public static bool Dances; public CrewAct Now; public float RoundNow; public bool Has(CrewAct a) => Dances; public void At(CrewAct a, float round, float share, float dt) { Now = a; RoundNow = round; } public bool Stroke => false; public CrewBody(Transform p, CrewLook l, CrewAct a) { } public void Dispose() { } public void Snap(CrewAct a) { } public void Stride(CrewAct a, float s, float dt) { } public void Tick(CrewAct a, float s, float dt) { Now = a; } }
    public static class CaptainModel { public static ICaptainBody TryLoad(Transform p, bool friend = false) => null; }
    public sealed class CaptainStandIn : ICaptainBody
    {
        public CaptainStandIn(Transform p, bool friend = false) { _friend = friend; Root = Make(p, Vector3.zero); HandL = Make(Root, new Vector3(-0.4f, 0.8f, 0.3f)); HandR = Make(Root, new Vector3(0.4f, 0.8f, 0.3f)); Carry = Make(Root, new Vector3(0, 1f, 0.4f)); Head = Make(Root, new Vector3(0, 1.5f, 0)); }
        static Transform Make(Transform p, Vector3 at) { var t = new GameObject("joint").transform; t.SetParent(p, false); t.localPosition = at; return t; }
        public Transform Root { get; } public Transform HandL { get; } public Transform HandR { get; } public Transform Carry { get; } public Transform Head { get; }
        readonly bool _friend; public static CaptainPose Friend; public void Tick(in CaptainPose p, float dt) { if (_friend) Friend = p; } public void Throw(float r) { } public void Grab() { } public void Snap() { } public void Dispose() { }
    }

    /// A captain who knows no walls and plays by rote, with the game's real hands.
    [DefaultExecutionOrder(50)]
    public sealed partial class Captain : MonoBehaviour, IPlayer
    {
        public static Captain Instance; internal int Warps; public CaptainHands Hands; public static string Plan = "early"; public static int Seed;
        readonly System.Random _rng = new System.Random(Seed); Vector3 _v; bool _control = true, _swim, _raft; float _stumble, _wait, _busy; ItemObject _goal; Lashing _knot; int _mate; public int Lost, Took, Threw;
        public Transform Transform => transform; public Vector3 Velocity => _v; public IReadOnlyList<ItemDef> Held => Hands.Held; public IInteractable Focus => null; public bool Aiming => false; public bool ThrowReady => false; public bool InWater => _swim;
        void Awake() { Instance = this; Links.Player = this; var cc = gameObject.AddComponent<CharacterController>(); Hands = new CaptainHands(cc); var p = new GameObject("body").transform; p.SetParent(transform, false); Hands.Attach(new CaptainStandIn(p)); Run.Restarting += () => { Hands.Forget(); _goal = _want = null; _plan = 0; _mate = 0; Warps++; ForgetLift(); _motor?.Warp(Duo.StartSpot, 180f); Teleport(Duo.StartSpot, 180f); }; }
        public void Stumble(Vector3 i, float s) { _v += i; _stumble = Mathf.Max(_stumble, s); Hands.DropHands(_v, _raft, 1f); }
        public void ControlEnabled(bool on) => _control = on; public void Teleport(Vector3 p, float yaw) { transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); _v = default; Warps++; } public void DropAll() => Hands.DropAll(_v, _raft, 1f);
        internal void Tell(ref CaptainState s) { s.Pos = transform.position; s.Vel = _v; s.Yaw = transform.eulerAngles.y; s.OnRaft = _raft; s.InWater = _swim; s.Limps = Ahoy.AtSea.LegSea.Current != null && Ahoy.AtSea.LegSea.Current.Hurt.Limping; TellRod(ref s.Fish); s.Speed = _v.magnitude; TellPaddle(ref s); TellBlow(ref s); TellWalk(ref s); Hands.Tell(ref s); for (int i = 0; i < Hands.Count; i++) if (Hands.ItemAt(i).Def.Id == "lantern") s.Lit = Hands.ItemAt(i).Lit; TellChart(ref s); }
        static float Up(ItemDef d) => d.Bounds.y * 0.5f;

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f); if (dt <= 0) return; BodyBot.Tick();
            if (Walk(dt)) return;
            var raft = Raft.Current; var p = transform.position; bool was = _raft;
            if (Run.State == RunState.Aboard) { transform.position = raft.transform.TransformPoint(RaftRules.CaptainSeat(Duo.Me)); _raft = true; _v = default; return; }
            if (raft == null) was = _raft = false; if (was) p += raft.Deck.DeltaAt(p);
            Vector3 want = default; if (_stumble > 0) _stumble -= dt; else if (_control && !Run.MenuOpen && (Run.State == RunState.Scramble || Run.State == RunState.Leap)) want = Think(ref p, dt); else if (Run.State == RunState.Sea) want = Sail(ref p, dt);
            if (_stumble <= 0) { _v.x = want.x; _v.z = want.z; }
            _v.y += -9.8f * dt; p += _v * dt; bool over = raft != null && raft.Contains(p, 0f), out_ = ShipMotion.AtSea && Ahoy.AtSea.LegSea.Current != null;
            float floor = over ? raft.transform.TransformPoint(raft.transform.InverseTransformPoint(p) is var q ? new Vector3(q.x, 0, q.z) : default).y : out_ ? Ground(p) : ShipSolids.OverHull(p) ? ShipSolids.FloorBelow(p.x, p.z, p.y + 0.7f) : -1000f, sea = (out_ ? Ahoy.AtSea.LegSea.Current.SeaAt(p) : ShipSolids.SeaHeight(p.x, p.z)) - 1.1f;
            _raft = false; bool wet = _swim; _swim = false; if (p.y <= floor) { p.y = floor; _v.y = 0; _raft = over; } else if (p.y < sea + (wet ? 0.6f : 0f) && !over && (out_ || !ShipSolids.OverHull(p))) { p.y = sea; _v.y = 0; _swim = true; } transform.position = p; if (want.sqrMagnitude > 0.1f) transform.rotation = Quaternion.LookRotation(new Vector3(want.x, 0, want.z));
        }
        Vector3 To(Vector3 p, Vector3 to, float pace = 5.5f) { var d = to - p; d.y = 0; return d.magnitude < 0.05f ? default : d.normalized * Mathf.Min(pace, d.magnitude * 8f); }

        Vector3 Think(ref Vector3 p, float dt)
        {
            var raft = Raft.Current; var home = raft.transform.position; _wait -= dt;
            if (Plan == "drown") return Run.State == RunState.Leap ? new Vector3(-3, 0, 0) : new Vector3(0, 0, 0);
            if (Run.State == RunState.Leap) { if (Plan == "leap" && !_raft) { if (raft.Contains(p, 0.3f)) { p = home + Vector3.up * 0.3f; Warps++; } return To(p, home, 3f); } return default; }
            float left = Run.Remaining;
            if (Plan == "early" && left < 12f + (Seed % 3) * 3f) { if (_raft) return default; if (p.x > 3.2f) { p = home + Vector3.up * 0.2f; Warps++; return default; } return To(p, new Vector3(3.4f, 0, 0)); }
            if (_mate < 4 && Run.Elapsed > 8f + _mate * 7f + Seed % 5) { var all = RunDirector.Current.GetComponentsInChildren<CrewFigure>(true); if (_mate == 0) { transform.position = p = ShipLayout.PipCatchSpot; Warps++; Duo.Whistle(); Controls.WhistleDown = true; } else { Controls.WhistleDown = false; foreach (var f in all) if (f.Mind.Id == (_mate == 1 ? "oda" : _mate == 2 ? "doc" : "pip") && f is IInteractable i && i.CanUse(this)) i.Use(this); } _mate++; return default; }
            Controls.WhistleDown = false;
            if (Hands.Active != null && (Hands.TwoHanded || Hands.Held.Count >= 2 || _goal == null))
            {
                var rail = new Vector3(3.1f, 0, Mathf.Clamp(home.z, -3f, 3f)); if ((rail - p).magnitude > 0.6f && p.x < 3f) return To(p, rail); if (_wait > 0) return default; _wait = 0.3f;
                var it = Hands.Active; var from = transform.position + Vector3.up * 1.3f + new Vector3(0.6f, 0, 0); int luck = _rng.Next(10); var aim = luck == 0 ? new Vector3(9, -1.5f, 9) : luck == 1 ? new Vector3(-1, 0, 0) : home + Vector3.up * Up(it.Def);
                if (luck == 2) { Hands.Drop(it, _v, false); return default; } Hands.Throw(it, from, RunRules.Toss(from, aim, ShipMotion.WorldUp, out float t), t); Threw++; return default;
            }
            if (_goal != null && (_goal.Aboard || _goal.Held && _knot == null || !_goal.gameObject.activeSelf)) _goal = null;
            if (_goal == null)
            {
                float best = 1e9f; _knot = null; foreach (var i in ItemSpawner.Live) if (!i.Aboard && !i.Held && Duo.Free(i) && i.WetSince < 0) { float d = (i.transform.position - p).magnitude + (float)_rng.NextDouble() * 6f; if (d < best) { best = d; _goal = i; } }
                if (_rng.Next(2) == 0 || _goal == null) foreach (var l in ItemSpawner.Live) if (l.Held && !l.Aboard && KnotOn(l) is Lashing k && _rng.Next(4) == 0) { _goal = l; _knot = k; } if (_goal == null) return default; _busy = 0;
            }
            var at = _goal.transform.position; if (Mathf.Abs(at.y - p.y) > 1.5f) { transform.position = p = at; Warps++; } _busy += dt; if (_busy > 6f) { _goal = null; return default; } var flat = at - p; flat.y = 0; if (flat.magnitude > 0.7f) return To(p, at);
            if (_knot != null) { if (_wait > 0) return default; _wait = 0.4f; _knot.Use(this); _knot = null; return default; }
            if (Hands.Take(_goal)) Took++; else Lost++; _goal = null; return default;
        }
        static Lashing KnotOn(ItemObject i) { foreach (var l in Object_All()) if (l.Prompt == "Untie: " + i.Def.Name) return l; return null; }
        static Lashing[] Object_All() => RunDirector.Current.GetComponentsInChildren<Lashing>();
        void LateUpdate() { float dt = Mathf.Min(Time.deltaTime, 0.05f); if (_motor != null && dt > 0f) RideAlong(dt); Hands.Follow(dt); Angle(dt); }
    }
}

namespace Ahoy.Net
{
    /// In place of the PC's own clock, where a match takes its number from it.
    static class Environment { public static int TickCount => int.Parse(System.Environment.GetEnvironmentVariable("LUCK")); public static string[] GetCommandLineArgs() => System.Environment.GetCommandLineArgs(); }
}
