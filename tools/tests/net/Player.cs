using System;
using Ahoy.Net;
using UnityEngine;
using Random = System.Random;

/// One PC with a pretend game on it: a captain who does things at random, and (on the host) a pretend sea and ship.
sealed class Player
{
    public const int Things = 24, Mates = 3;
    public static readonly uint Rules = Protocol.Rules("test", "24", "3");
    public readonly Session S; public readonly Random Rng;
    public int Refusals, Did, Runs, Came, Left, Shots, SaidShots, Hazards;
    public bool Busy = true, Lands;
    /// Kept only from what the session told us, to prove that it tells all.
    public readonly Thing[] Seen = new Thing[Things]; public readonly Fate[] SeenFates = new Fate[2]; public readonly MatePhase[] SeenMates = new MatePhase[Mates]; public Stage SeenStage; public uint SeenHazards;
    public readonly Vector3[] Where = new Vector3[Things]; readonly Vector3[] _speed = new Vector3[Things]; readonly float[] _air = new float[Things];
    readonly float[] _going = new float[Mates];
    public Vector3 At, Go; float _yaw; public float Elapsed = -2f; float _until;
    public double LastClock = double.NegativeInfinity; public string Wrong;
    public CaptainState Mine;

    public Player(ILink link, int seed, uint? rules = null)
    {
        Rng = new Random(seed); S = new Session(link, rules ?? Rules, Things, Mates);
        S.RunBegan += () => { Runs++; Look(); LastClock = double.NegativeInfinity; };
        S.Changed += (i, a, b) => { if (!Same(Seen[i], a)) Wrong ??= $"thing {i} was {Show(Seen[i])} here, but the session said {Show(a)}"; See(i, b); };
        S.FateChanged += (i, f) => SeenFates[i] = f; S.MateChanged += (i, m) => SeenMates[i] = m.Phase; S.StageChanged += s => SeenStage = s;
        S.HazardPassed += i => { if ((SeenHazards >> i & 1) != 0) Wrong ??= "a hazard came twice"; SeenHazards |= 1u << i; Hazards++; };
        S.Refused += o => Refusals++; S.FriendCame += () => { Came++; if (!S.IsHost) Look(); }; S.FriendLeft += f => Left++; S.Heard += s => Shots++;
        Look();
    }
    static bool Same(Thing a, Thing b) => a.Place == b.Place && a.Who == b.Who && a.Turn == b.Turn;
    static string Show(Thing t) => $"{t.Place}/{t.Who}/{t.Turn}";

    void See(int i, Thing t) { Seen[i] = t; if (t.Place == Place.Loose || t.Place == Place.Flying || t.Place == Place.Lashed) { Where[i] = t.Pos; _speed[i] = t.Vel; } _air[i] = 0f; }
    void Look()
    {
        var w = S.World; for (int i = 0; i < Things; i++) See(i, w.Things[i]);
        for (int i = 0; i < 2; i++) SeenFates[i] = w.Fates[i]; for (int i = 0; i < Mates; i++) SeenMates[i] = w.Mates[i].Phase; SeenStage = w.Stage; SeenHazards = w.Hazards;
        At = V(20f, 1f);
    }
    float R(float a, float b) => a + (float)Rng.NextDouble() * (b - a);
    Vector3 V(float flat, float up) => new Vector3(R(-flat, flat), R(0f, up), R(-flat, flat));
    Quaternion Q() => Pack.Sound(new Quaternion(R(-1, 1), R(-1, 1), R(-1, 1), R(-1, 1)));

    public void StartRun(int seed)
    {
        var t = new Thing[Things]; for (int i = 0; i < Things; i++) t[i] = Thing.At(V(20f, 2f), Q(), i % 3 == 0);
        S.Start((ushort)(S.World.Attempt + 1), seed, (byte)(seed & 3), t); Elapsed = -2f; Array.Clear(_going, 0, Mates); Look(); Runs++;
    }

    public void Frame(double now, float dt)
    {
        var w = S.World;
        if (S.IsHost && w.Underway)
        {
            Elapsed += dt;
            var stage = Elapsed < 0f ? Stage.Prelude : Elapsed < 25f ? Stage.Scramble : Elapsed < 32f ? Stage.Leap : Stage.Haul;
            if (stage == Stage.Scramble) S.SetStage(stage); else if (stage == Stage.Leap) S.SetStage(stage);
            else if (stage == Stage.Haul) { Do(S.Finish(Fate.Lost, At)); foreach (var f in w.Fates) if (f == Fate.Playing && Elapsed < 36f) stage = Stage.Leap; S.SetStage(stage); Look2(); }
            for (int i = 0; i < 20; i++) if (Elapsed > 1 + i) S.PassHazard(i);
            S.SetRaftState(Elapsed > 28f, Elapsed > 31f, new Vector2(Mathf.Clamp01(Elapsed / 30f), 0f));
            for (int i = 0; i < Mates; i++) if (w.Mates[i].Phase == MatePhase.Going && (_going[i] += dt) > 3f) S.SetMate(i, i == 1 && w.Seed % 5 == 0 ? MatePhase.Lost : MatePhase.Aboard);
        }
        if (S.IsHost) S.SetClock(Elapsed);
        S.SetRaft(new Vector3(8f, Mathf.Sin((float)S.SharedTime) * 0.3f, 0f), Quaternion.identity);
        if (!S.IsHost && w.Underway && S.Clock > 32.5f && w.Seed % 2 == 0) Do(S.Finish(Fate.Swam, At));
        Walk(dt); if (Busy && w.Underway) Act(now); Bodies(dt);
        S.Tick(now, dt);
        if (!S.IsHost && S.FriendHere && w.Underway) { double c = S.Clock; if (c < LastClock) Wrong ??= $"the clock went back {LastClock - c:0.0000}s"; LastClock = c; }
    }

    void Walk(float dt)
    {
        _until -= dt; if (_until <= 0f) { _until = R(0.3f, 1.5f); Go = V(6f, 0f); _yaw = R(0, 360); }
        At += Go * dt; At = new Vector3(Mathf.Clamp(At.x, -25, 25), At.y, Mathf.Clamp(At.z, -25, 25));
        Mine = new CaptainState { Pos = At, Vel = Go, Yaw = _yaw, LookYaw = _yaw, Speed = Go.magnitude };
        S.ShowCaptain(Mine);
    }
    public bool Do(bool ok) { if (ok) Did++; Look2(); return ok; }
    /// Our own doing isn't told back to us, so look.
    void Look2() { for (int i = 0; i < Things; i++) if (!Same(Seen[i], S.World.Things[i])) See(i, S.World.Things[i]); for (int i = 0; i < 2; i++) SeenFates[i] = S.World.Fates[i]; for (int i = 0; i < Mates; i++) SeenMates[i] = S.World.Mates[i].Phase; }

    void Act(double now)
    {
        if (S.World.Fates[S.Me] != Fate.Playing) return;
        if (Rng.NextDouble() < 0.004) { S.Say(new OneShot { Kind = 1, Pos = At }); SaidShots++; }
        double p = Rng.NextDouble(); if (p > 0.12) return;
        // Few enough things that both are forever after the same one.
        int i = Rng.Next(Things); var pos = At + Vector3.up;
        if (p < 0.02) Do(S.Untie(i));
        else if (p < 0.075) { i = Rng.Next(6); Do(S.Claim(i)); }
        else if (p < 0.09) Do(S.Throw(Mineish(Place.Held, i), pos, Q(), V(6f, 6f)));
        else if (p < 0.10) Do(S.PutDown(Mineish(Place.Held, i), pos, Q(), V(1f, 0f)));
        else if (p < 0.104) Do(S.Stow(Mineish(Place.Held, i)));
        else if (p < 0.108) Do(S.SendMate(Rng.Next(Mates)));
        else if (p < 0.1081) Do(S.Finish(Rng.Next(3) == 0 ? Fate.Lost : Fate.Aboard, At));
        else if (p < 0.112 && S.IsHost) { Do(Rng.Next(2) == 0 ? S.Catch(i) : Rng.Next(4) == 0 && S.LoseToSea(i)); }
    }
    int Mineish(Place place, int or) { int from = Rng.Next(Things); for (int k = 0; k < Things; k++) { int i = (from + k) % Things; if (S.World.Things[i].Place == place && S.World.Things[i].Who == S.Me) return i; } return or; }

    void Bodies(float dt)
    {
        if (!S.World.Underway && S.World.Stage != Stage.Haul) return;
        for (int i = 0; i < Things; i++)
        {
            if (!S.Simulates(i)) { if (S.Body(i, out var p)) Where[i] = p.Pos; continue; }
            var t = S.World.Things[i];
            if (t.Place == Place.Flying)
            {
                _air[i] += dt; _speed[i] += Vector3.down * 9.8f * dt; Where[i] += _speed[i] * dt;
                if (_air[i] > 0.9f) { int r = Lands ? 5 : Rng.Next(6); if (r == 0) Do(S.Stow(i)); else if (r == 1) Do(S.Sink(i)); else Do(S.Land(i, Where[i], Q(), Vector3.zero)); continue; }
            }
            else { _speed[i] *= Mathf.Exp(-dt * 3f); if (_speed[i].magnitude < 0.01f) _speed[i] = Vector3.zero; Where[i] += _speed[i] * dt; }
            S.SetBody(i, new BodyPose { Pos = Where[i], Rot = t.Rot, Resting = t.Place != Place.Flying && _speed[i] == Vector3.zero });
        }
        if (S.IsHost) for (int k = 0; k < 6; k++) S.SetBody(Session.FirstProp + k, new BodyPose { Pos = new Vector3(Mathf.Sin((float)S.SharedTime + k) * 3f, 0f, k), Rot = Quaternion.identity });
    }

    public string Mismatch(Player o)
    {
        var a = S.World; var b = o.S.World;
        if (a.Run != b.Run) return $"run {a.Run} and {b.Run}";
        for (int i = 0; i < Things; i++) if (!Same(a.Things[i], b.Things[i]) || a.Things[i].Place == Place.Aboard && a.Things[i].Order != b.Things[i].Order) return $"thing {i}: {Show(a.Things[i])} and {Show(b.Things[i])}";
        for (int i = 0; i < Mates; i++) if (a.Mates[i].Phase != b.Mates[i].Phase || a.Mates[i].By != b.Mates[i].By) return $"mate {i}";
        for (int i = 0; i < 2; i++) if (a.Fates[i] != b.Fates[i]) return $"captain {i}: {a.Fates[i]} and {b.Fates[i]}";
        if (a.Stage != b.Stage) return $"stage {a.Stage} and {b.Stage}";
        if (a.Hazards != b.Hazards) return "hazards"; if (a.RaftCloser != b.RaftCloser || a.RaftAway != b.RaftAway) return "raft";
        if (a.Score != b.Score || a.Saved != b.Saved || a.AnyoneMade != b.AnyoneMade || a.Seed != b.Seed) return "result";
        return a.Hash() != b.Hash() ? "hash" : null;
    }
    /// Does what the events told us match what is so?
    public string Untold()
    {
        if (Wrong != null) return Wrong; var w = S.World;
        for (int i = 0; i < Things; i++) if (!Same(Seen[i], w.Things[i])) return $"never told of thing {i}: {Show(Seen[i])} is now {Show(w.Things[i])}";
        if (S.IsHost) return SeenFates[1] != w.Fates[1] && w.Fates[1] != Fate.Absent && w.Fates[1] != Fate.Watching ? "never told of the friend's fate" : null;
        for (int i = 0; i < 2; i++) if (SeenFates[i] != w.Fates[i]) return $"never told of captain {i}: {SeenFates[i]} is now {w.Fates[i]}";
        for (int i = 0; i < Mates; i++) if (SeenMates[i] != w.Mates[i].Phase) return $"never told of mate {i}";
        return SeenStage != w.Stage ? $"never told of {w.Stage}" : SeenHazards != w.Hazards ? "never told of a hazard" : null;
    }
}
