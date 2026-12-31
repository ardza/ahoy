using System;
using System.Reflection;
using Ahoy.AtSea;
using Ahoy.Net;
using UnityEngine;

// The first leg at sea, shared by two: everything about it survives the trip, and paddling is immediate and smooth on any line.
static partial class NetTests
{
    static object Some(Type t, System.Random r, string name)
    {
        if (t == typeof(float)) return (float)r.NextDouble(); if (t == typeof(bool)) return true; if (t == typeof(uint)) return (uint)r.Next(1, int.MaxValue); if (t == typeof(sbyte)) return (sbyte)1;
        if (t == typeof(byte)) return (byte)(name == "By" || name == "Prey" ? 1 : name == "Along" ? r.Next(1, RaftWear.Along) : r.Next(1, 4)); if (t == typeof(RaftWear)) return RaftWear.From((uint)r.Next(1, int.MaxValue)); if (t == typeof(Vector2)) return new Vector2((float)r.NextDouble() * 900f + 1f, (float)r.NextDouble() * -900f - 1f);
        if (t == typeof(Ahoy.AtSea.RaftFrame)) { var f = Ahoy.AtSea.RaftFrame.First; for (int i = r.Next(2, 7); i > 0; i--) f.Add(r.Next(2) == 0, out _); f.Tie(0, 0); f.Tie(f.Logs - 2, 1); return f; }
        if (t == typeof(RaftRigs)) { var g = new RaftRigs(); for (int i = 0; i < RaftRigs.Kinds; i++) g.Put((RigKind)i, r.Next(-1, World.MostThings), r.Next(-1, World.MostThings)); return g; }
        if (t.IsEnum) return Enum.ToObject(t, Convert.ToInt32(Enum.GetValues(t).GetValue(Enum.GetValues(t).Length - 1)));
        object o = Activator.CreateInstance(t); foreach (var f in t.GetFields(BindingFlags.Public | BindingFlags.Instance)) f.SetValue(o, Some(f.FieldType, r, f.Name)); return o;
    }
    static bool Alike(object a, object b) => a is float x && b is float y ? Math.Abs(x - y) < 0.011f : a is Vector2 p && b is Vector2 q ? (p - q).magnitude < 0.01f : a is SharkState ? Differs(a, b) == null : a.Equals(b);
    static string Differs(object a, object b)
    {
        foreach (var f in a.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
        {
            if (f.Name == "Bodies") continue; // in a message of its own
            object x = f.GetValue(a), y = f.GetValue(b);
            if (x is Array m) { var n = (Array)y; for (int i = 0; i < m.Length; i++) { object u = m.GetValue(i), v = n.GetValue(i); if (u.GetType().IsPrimitive ? !Alike(u, v) : Differs(u, v) != null) return f.Name + i; } }
            else if (!Alike(x, y)) return $"{f.Name} {x} {y}";
        }
        return null;
    }

    /// Every field there is, found by looking, so that one added later can't be forgotten on the wire.
    static FireState SomeFire(System.Random r)
    {
        var f = new FireState { Laid = r.Next(2) == 0, Rich = r.Next(2) == 0, At = new Vector3(F(r, 80), F(r, 80), F(r, 80)), Pot = (byte)r.Next(World.MostThings + 1), StewIn = (byte)r.Next(World.MostThings + 1), Stew = (byte)r.Next(FireRules.MostStew + 1), StewFar = (byte)r.Next(FireState.Done + 1), Shell = (uint)r.Next(), Black = (ushort)r.Next(1 << 12), Grows = (uint)r.Next() };
        for (int i = 0; i < FireState.Stones; i++) f.Lay(i, r.Next(World.MostThings) - 1, r.Next(FireState.Burnt + 1)); return f;
    }

    static RaftState SomeRaft(System.Random r)
    {
        var s = new RaftState { Water = r.Next(256) / 255f, Wrecks = (byte)r.Next(256), Knocks = (byte)r.Next(256), KnockAt = (byte)r.Next(12), Mends = (byte)r.Next(256) }; uint Twos(int n, int most) { uint b = 0; for (int i = 0; i < n; i++) b |= (uint)r.Next(most + 1) << i * 2; return b; }
        s.Boards = Twos(12, 2); s.Lash = (ushort)Twos(6, 2); s.Knots = (ushort)Twos(6, 2); s.Leak = (byte)Twos(4, 2); s.Plugs = (byte)Twos(4, 3); int k = r.Next(4); s.MendAt = (byte)(k == 0 ? 0 : k << 4 | r.Next(k == 1 ? 12 : k == 2 ? 6 : 4)); return s;
    }

    static void LegNumbers()
    {
        var r = new System.Random(4); var w = new Writer(Protocol.MaxMessage); var rd = new Reader(); int longest = 0;
        for (int k = 0; k < 500; k++)
        {
            object o = LegState.New();
            foreach (var f in typeof(LegState).GetFields(BindingFlags.Public | BindingFlags.Instance))
                if (f.Name == "Raft" || f.Name == "Bodies") continue; else if (f.FieldType.IsArray) { var a = (Array)f.GetValue(o); for (int i = 0; i < a.Length; i++) a.SetValue(Some(a.GetType().GetElementType(), r, f.Name), i); } else f.SetValue(o, f.Name == "Velocity" || f.Name == "Drift" ? new Vector2(3f, -2f) : f.Name == "More" ? LegMore.WashedUp | LegMore.Crabs | LegMore.Making : Some(f.FieldType, r, f.Name));
            var s = (LegState)o; for (int i = 0; i < s.Crew.Length; i++) { ref var c = ref s.Crew[i]; int arms = (k + i) % (LegMate.MostArms + 1); c.Arms = c.Arm0 = c.Arm1 = c.Arm2 = 0; for (int j = 0; j < arms; j++) c.Load(r.Next(World.MostThings)); } s.PieceCount = LegState.MostPieces; s.SpotCount = LegState.MostSpots; s.Fire = (s.More & LegMore.Fire) != 0 ? SomeFire(r) : default; if (k % 2 == 0) { s.Rigs = default; s.Made = 0; } else { s.More |= LegMore.Making; s.Rigs = default; for (int i = 0; i < RaftRigs.Kinds; i++) s.Rigs.Put((RigKind)i, r.Next(World.MostThings), r.Next(World.MostThings)); } s.Heading = (float)r.NextDouble() * 9000f - 4000f;
            w.Begin(Msg.Leg); LegWire.Write(w, s); var back = LegState.New(); rd.Begin(w.Data, w.Length).Byte(); LegWire.Read(rd, ref back); longest = Math.Max(longest, w.Length);
            string no = !w.Ok || !rd.Done ? "unreadable" : Differs(s, back); if (no != null) { Check(false, "all of the leg survives the trip: " + no); break; }
            s.Raft = SomeRaft(r); w.Begin(Msg.Raft); RaftWire.Write(w, s.Raft); rd.Begin(w.Data, w.Length).Byte(); no = Differs(s.Raft, RaftWire.Read(rd)); if (no != null || !rd.Done || w.Length > 40) { Check(false, $"how the raft holds survives the trip: {no}, {w.Length} bytes"); break; }
            var copy = LegState.New(); copy.CopyFrom(s); no = Differs(s, copy); if (no != null) { Check(false, "all of the leg is copied: " + no); break; }
            // How the captains are, in a message of its own.
            {
                BodyNow One() => new BodyNow { Food = r.Next(1001) / 1000f, Water = r.Next(1001) / 1000f, Warmth = 1f, Limp = r.Next(241), Weak = r.Next(241), Full = r.Next(101) / 100f, Phase = (DownPhase)r.Next(3), By = (HurtBy)r.Next(7), How = (HowUp)r.Next(6), Got = r.Next(101) / 100f, Time = r.Next(60), Turn = (byte)r.Next(256), Last = r.Next(2) == 1 };
                var b = new BodiesNow { One = One(), Two = One(), Over = r.Next(2) == 1 }; if (r.Next(2) == 1) b.Mark = new ThiefMark { Who = (Thief)r.Next(1, 9), Turn = (byte)r.Next(256), From = new UnityEngine.Vector3(r.Next(-140, 140), 2f, r.Next(-140, 140)), To = new UnityEngine.Vector3(5f, 1f, -7f) };
                w.Begin(Msg.Body); BodyWire.Write(w, b); rd.Begin(w.Data, w.Length).Byte(); var c = BodyWire.Read(rd); bool Near(BodyNow x, BodyNow y) => Math.Abs(x.Food - y.Food) < 0.001f && Math.Abs(x.Water - y.Water) < 0.001f && Math.Abs(x.Limp - y.Limp) < 0.1f && Math.Abs(x.Weak - y.Weak) < 0.1f && Math.Abs(x.Full - y.Full) < 0.01f && x.Phase == y.Phase && x.By == y.By && x.How == y.How && Math.Abs(x.Got - y.Got) < 0.01f && Math.Abs(x.Time - y.Time) < 0.01f && x.Turn == y.Turn && x.Last == y.Last;
                Check(rd.Done && w.Length <= 70 && Near(b.One, c.One) && Near(b.Two, c.Two) && b.Over == c.Over && b.Mark.Who == c.Mark.Who && b.Mark.Turn == c.Mark.Turn && (b.Mark.To - c.Mark.To).magnitude < 0.05f && (b.Mark.From - c.Mark.From).magnitude < 0.05f, $"the captains' bodies get across, {w.Length} bytes");
            }
            var ask = (LegAsk)Some(typeof(LegAsk), r, ""); w.Begin(Msg.Row); LegWire.Write(w, ask); rd.Begin(w.Data, w.Length).Byte(); no = Differs(ask.Held, LegWire.ReadAsk(rd)); if (no != null || !rd.Done) { Check(false, "all a captain does survives the trip: " + no); break; }
        }
        Check(longest > 100 && longest < 600, $"with plenty of room to spare: {longest} bytes"); var deeds = Enum.GetValues(typeof(LegDeed)); Check((LegDeed)deeds.GetValue(deeds.Length - 1) == LegWire.LastDeed, "the last deed there is can be asked for"); Note($"the whole leg is {longest} bytes");
        foreach (var bad in new Action<Writer>[] { x => x.Real(float.NaN), x => x.Real(float.PositiveInfinity), x => x.Real(1e9f) }) { w.Begin(Msg.Leg); bad(w); rd.Begin(w.Data, w.Length).Byte(); rd.Real(20000f); Check(!rd.Done, "a place that is no place is turned down"); }
        { var s = LegState.New(); s.Wear.Bits = 1u << 24; w.Begin(Msg.Leg); LegWire.Write(w, s); var back = LegState.New(); rd.Begin(w.Data, w.Length).Byte(); LegWire.Read(rd, ref back); Check(!rd.Done, "bitten where the raft has no place"); }
        foreach (var bad in new[] { new RaftState { Boards = 1u << 24 }, new RaftState { Boards = 3u << 4 }, new RaftState { Lash = 3 }, new RaftState { Knots = 1 << 12 }, new RaftState { Leak = 3 << 2 }, new RaftState { MendAt = 0x26 }, new RaftState { MendAt = 0x48 }, new RaftState { MendAt = 0x50 }, new RaftState { KnockAt = 12 } }) { w.Begin(Msg.Raft); RaftWire.Write(w, bad); rd.Begin(w.Data, w.Length).Byte(); RaftWire.Read(rd); Check(!rd.Done, "a raft that can't be is turned down"); }
    }

    /// One host and one guest at sea, with a pretend voyage: the real paddling, on open water.
    sealed class Crewed
    {
        public readonly FakeNet Net; public readonly Session A; public Session B; public FakeNet.End End; public LegState Truth = LegState.New(), Seen = LegState.New(); public bool Any; public LegAsk One, Two; public Action EachHost = () => { }; readonly System.Random _r; double _h, _g, _hl, _gl;
        public Action<LegAsk> Deed = a => { };
        public Crewed(int seed, Weather sky, int things = 6)
        {
            _r = new System.Random(seed); Net = new FakeNet(seed, sky); A = new Session(Net.Host, 1, things, 3); Join(); Truth.Seed = 77; Truth.PieceCount = 7; Truth.SpotCount = 4; Truth.Ride = 1f; For(4 + sky.Loss * 8);
            var t = new Thing[things]; for (int i = 0; i < things; i++) t[i] = Thing.At(new Vector3(i, 1, 1), Quaternion.identity, false); A.Start(1, 1, 1, t); A.SetStage(Stage.Scramble); A.Catch(0); A.Catch(1); A.SetStage(Stage.Haul); For(1); A.SetSail(); One.Aboard = Two.Aboard = true; For(3 + sky.Loss * 8);
        }
        public void Join() { End = Net.Join(); B = new Session(End, 1, A.World.Things.Length, 3); Any = false; }
        public void For(double secs, Action each = null)
        {
            double end = Net.Now + secs; _h = Math.Max(_h, Net.Now); _g = Math.Max(_g, Net.Now);
            while (Net.Now < end)
            {
                bool host = _h <= _g; double from = host ? _h : _g; Net.Now = Math.Max(Net.Now, from); double dt = _r.NextDouble() < 0.002 ? 0.12 : 0.010 + _r.NextDouble() * 0.012;
                if (host)
                {
                    _h = from + dt; float d = (float)(Net.Now - _hl); _hl = Net.Now; A.Tick(Net.Now + 40, d);
                    if (A.World.Stage == Stage.Sea) { A.Ask(One); while (A.FriendDeed(out var a)) Deed(a); LegMotion.Step(ref Truth, One, A.FriendRow, d); EachHost(); A.ShowLeg(Truth); }
                }
                else { _g = from + dt; float d = (float)(Net.Now - _gl); _gl = Net.Now; B.Tick(Net.Now + 7000, d); B.Ask(Two); Two.Deed = LegDeed.None; Any = B.Leg(ref Seen); each?.Invoke(); }
            }
        }
    }

    static void Rowing()
    {
        foreach (var sky in Weather.All)
        {
            string who = sky.Name; bool foul = sky.Loss > 0.1; var c = new Crewed(3, sky); Check(c.Any && c.Seen.Seed == 77 && c.Seen.PieceCount == 7, "the guest knows the voyage, " + who); c.For(3);
            // From rest: how soon does the guest see their own stroke, and how far is that from what the host makes of it?
            c.Two.Paddling = true; c.Two.Push = 1f; c.Two.Side = -1; var calm = LegState.New(); calm.Ride = 1f; double ideal = 0; while (calm.Velocity.magnitude < 0.05f) { LegMotion.Step(ref calm, default, c.Two, 0.005f); ideal += 0.005; }
            double began = c.Net.Now, seen = -1; c.For(1, () => { if (seen < 0 && c.Seen.Velocity.magnitude > 0.05f) seen = c.Net.Now - began; }); seen -= ideal; Check(seen > -1 && seen < (foul ? 0.2 : 0.06), $"their own stroke moves the raft at once, {who}: {seen * 1000:0} ms");
            // Both row about, changing their minds; what the guest sees must be smooth and never far off.
            var rng = new System.Random(8); double turn = 0, off = 0, sum = 0, worst = 0, jerk = 0; int n = 0; Vector2 at = default, step = default; double last = -1, sinceBig = 0; float stroke = 0;
            c.For(90, () =>
            {
                double now = c.Net.Now; if (now > turn) { turn = now + 0.4 + rng.NextDouble() * 4; c.Two.Paddling = rng.Next(5) > 0; c.Two.Side = (sbyte)(rng.Next(2) * 2 - 1); c.Two.Push = rng.Next(4) == 0 ? -1f : 1f; c.Two.Turn = (float)rng.NextDouble() * 2f - 1f; c.One.Paddling = rng.Next(5) > 0; c.One.Side = (sbyte)(rng.Next(2) * 2 - 1); c.One.Push = 1f; c.One.Turn = (float)rng.NextDouble() - 0.5f; }
                double dt = now - last; if (last > 0 && dt > 0.005 && dt < 0.03) { var v = (c.Seen.At - at) * (float)(1 / dt); if (sinceBig > 1) jerk = Math.Max(jerk, (v - step).magnitude); step = v; sinceBig += dt; } else sinceBig = 0;
                last = now; at = c.Seen.At; stroke = c.Seen.Stroke1; off = (c.Seen.At - c.Truth.At).magnitude; worst = Math.Max(worst, off); sum += off; n++;
            });
            Note($"rowing, {who}: own stroke seen {seen * 1000:0} ms later than alone; raft {sum / n * 100:0} cm from the host's on average, {worst * 100:0} at worst; speed never changes by more than {jerk:0.00} m/s in a frame");
            Check(worst < (foul ? 1.6 : 0.6), $"the raft is nearly where the host has it, {who}: {worst:0.00} m"); Check(jerk < (sky.Loss > 0.2 ? 1.6 : foul ? 1.0 : 0.5), $"and moves without a jolt, {who}: {jerk:0.00} m/s in a frame");
            c.One.Paddling = c.Two.Paddling = false; c.For(14); Check((c.Seen.At - c.Truth.At).magnitude < 0.05f && Mathf.Abs(Pack.Between(c.Seen.Heading, c.Truth.Heading)) < 1f, $"at rest it lies in the same place, {who}: {(c.Seen.At - c.Truth.At).magnitude:0.000}");
            // Asked for once: heard once, in order, whatever the line does.
            int asked = 0, heard = 0; bool order = true; c.Deed = a => { if (a.Which != (byte)heard || a.Deed != LegDeed.Reach) order = false; heard++; }; for (int i = 0; i < 40; i++) { c.Two.Deed = LegDeed.Reach; c.Two.Which = (byte)asked++; c.For(0.15); } c.For(3 + sky.Loss * 10); Check(heard == asked && order, $"each ask is heard once and in order, {who}: {heard} of {asked}");
            // The rope closes in the hand at once, and is let go when the line goes quiet.
            c.EachHost = () => { var f = c.A.FriendRow; c.Truth.RopeBy = (byte)(f.Hold == LegHold.Rope ? 2 : 0); c.Truth.Hatch = Mathf.MoveTowards(c.Truth.Hatch, f.Hold == LegHold.Rope ? 1f : 0f, 0.01f); };
            c.Two.Hold = LegHold.Rope; began = c.Net.Now; seen = -1; c.For(4, () => { if (seen < 0 && c.Seen.RopeBy == 2) seen = c.Net.Now - began; }); Check(seen >= 0 && seen < 0.03, $"the rope is in their hands at once, {who}"); Check(c.Truth.RopeBy == 2 && c.Truth.Hatch > 0.95f && c.Seen.Hatch > 0.85f, $"and the hatch opens on both, {who}: {c.Truth.Hatch:0.00} {c.Seen.Hatch:0.00}");
            c.Two.Paddling = true; c.For(1 + sky.Delay * 2); c.Net.Cut = true; c.For(1.5); Check(c.Truth.RopeBy == 0 && !c.A.FriendRow.Paddling && c.A.FriendRow.Hold == LegHold.None, "a line gone quiet lets go of rope and paddle, " + who); c.Net.Cut = false; c.For(3 + sky.Loss * 8); Check(c.Truth.RopeBy == 2, "and takes it again when it's back, " + who);
            var was = c.Truth.At; c.B.Leave(); c.For(1); Check(c.Truth.RopeBy == 0 && !c.A.FriendRow.Aboard && c.A.World.Stage == Stage.Sea, "whoever leaves lets go, and the host sails on, " + who);
            c.One.Paddling = true; c.One.Push = 1f; c.For(5); Check((c.Truth.At - was).magnitude > 1f, "under their own power, " + who); c.Two = new LegAsk { Aboard = true }; c.Join(); c.For(5 + sky.Loss * 10); Check(c.Any && (c.Seen.At - c.Truth.At).magnitude < (foul ? 1.6f : 0.6f) && c.Seen.Time > 60f, $"someone who comes back sees it as it is, {who}: {(c.Seen.At - c.Truth.At).magnitude:0.00} m");
            Check(c.A.BadMessages == 0 && c.B.BadMessages == 0 && c.B.FriendHere, "nothing said was nonsense, " + who); c.A.SetStage(Stage.Lobby); c.For(1.5 + sky.Loss * 8); Check(!c.Any && c.B.World.Stage == Stage.Lobby, "back at the menu the sea is gone, " + who);
        }
        var still = new Crewed(5, Weather.All[2]); still.Two.Paddling = true; still.Two.Push = 1f; still.For(5); var spare = LegState.New(); void Use() { for (int i = 0; i < 500; i++) { still.B.Ask(still.Two); still.B.Leg(ref spare); still.A.ShowLeg(still.Truth); } } Use(); long before = GC.GetAllocatedBytesForCurrentThread(); Use(); Check(GC.GetAllocatedBytesForCurrentThread() == before, "no garbage from any of it");
        var ahead = new LegAhead(); var told = LegState.New(); before = GC.GetAllocatedBytesForCurrentThread(); for (int i = 0; i < 2000; i++) { ahead.Did(i * 0.016, new LegAsk { Aboard = true, Paddling = true, Push = 1f, Turn = i % 7 / 7f }); if (i % 3 == 0) ahead.Told(told, default, i); ahead.Step(i * 0.016, 0.2, 0.016f); } Check(GC.GetAllocatedBytesForCurrentThread() == before, "nor from looking ahead");
    }

    /// The ship's own way of picking up, passing on and stowing, ashore and a kilometre away.
    static void Ashore()
    {
        foreach (var sky in Weather.All)
        {
            string who = sky.Name; var c = new Crewed(11, sky); double wait = 1 + sky.Delay * 4 + sky.Loss * 10; var far = new Vector3(-900f, 3f, 790f); var a = c.A; var b = c.B; Check(b.World.Saved == 2 && b.World.Things[2].Place == Place.Sunk && b.World.Things[5].Place == Place.Sunk, "what wasn't saved went down with the ship, " + who); int dirt = 0; b.Changed += (i, x, y) => dirt++;
            Check(!a.Claim(2) && !b.Claim(2), "nothing sunk can be picked up, " + who); Check(a.WashUp(2, far, Quaternion.identity) && a.WashUp(3, far + Vector3.right, Quaternion.identity), "washed up, " + who); c.For(wait); Check(b.World.Things[2].Place == Place.Loose && (b.World.Things[2].Pos - far).magnitude < 0.01f && dirt == 2, "in the same place on both, " + who);
            bool one = a.Claim(2), two = b.Claim(2); c.For(wait); Check(one && two && a.World.Things[2].Who == 0 && b.World.Things[2].Who == 0, "two pairs of hands, one thing: both agree whose, " + who);
            Check(b.Claim(3) && b.Throw(3, far, Quaternion.identity, new Vector3(3, 3, 0)), "carried and thrown, " + who); c.For(0.3); b.Land(3, far + Vector3.right * 4f, Quaternion.identity, Vector3.zero); c.For(wait); Check(a.World.Things[3].Place == Place.Loose && (a.World.Things[3].Pos - far - Vector3.right * 4f).magnitude < 0.01f, "and lands there, " + who);
            Check(b.Claim(3) && b.Stow(3) && a.Stow(2), "stowed, " + who); c.For(wait); Check(a.World.Saved == 4 && b.World.Saved == 4 && a.World.Things[3].Order == b.World.Things[3].Order, "both on the raft, in the same order, " + who);
            Check(a.Snatch(3) && !a.Claim(3), "a crab has it, " + who); c.For(wait); Check(b.World.Things[3].Place == Place.Lashed && !b.Claim(3), "and on the guest's PC too, " + who); a.WashUp(3, far, Quaternion.identity); c.For(wait); Check(b.Claim(3), "dropped, and picked up again, " + who); c.For(wait);
            Check(!a.WashUp(3, far, Quaternion.identity), "nothing is washed out of anyone's hands, " + who); Check(a.Hang(3, far, Quaternion.identity), "hung on the rope, " + who); c.For(wait); Check(b.World.Things[3].Place == Place.Lashed && b.Untie(3) && b.Claim(3), "and taken off it, " + who); c.For(wait); Check(a.Burn(3) && !a.Burn(0), "burnt out of the hand, " + who); c.For(wait);
            Check(b.World.Things[3].Place == Place.Sunk && a.World.Hash() == b.World.Hash(), "and gone, " + who); Check(!a.SendMate(0) && !b.Finish(Fate.Lost, far), "nobody is lost at sea, " + who);
            a.WashUp(4, far, Quaternion.identity); c.For(wait); b.Claim(4); c.For(wait); b.Leave(); c.For(1); Check(a.World.Things[4].Place == Place.Loose, "what they held stays behind, " + who); c.Join(); c.For(4 + sky.Loss * 10); Check(c.B.World.Hash() == a.World.Hash() && c.B.World.Stage == Stage.Sea, "and whoever comes back finds it all as it is, " + who); Check(a.BadMessages == 0, "nothing said was nonsense, " + who);
        }
    }

    /// Both take things off the raft and put them back, all evening: never in two hands, never lost, and packed alike on both.
    static void OffTheRaft()
    {
        foreach (var sky in Weather.All)
        {
            string who = sky.Name; var c = new Crewed(23, sky, 12); double wait = 1 + sky.Delay * 4 + sky.Loss * 10; var a = c.A; var b = c.B; var far = new Vector3(40f, 1f, -60f); int n = a.World.Things.Length;
            int first = 0; while (a.World.Things[first].Place != Place.Aboard) first++;
            byte place = a.World.Things[first].Order; Check(b.Claim(first) && b.World.Things[first].Who == 1, "off the raft and in the hand at once, " + who); c.For(wait); Check(a.World.Things[first].Place == Place.Held && a.World.Things[first].Who == 1 && !a.Claim(first), "and nobody else can have it, " + who);
            Check(b.Stow(first), "put back, " + who); c.For(wait); Check(a.World.Things[first].Place == Place.Aboard && a.World.Things[first].Order > place && a.World.Hash() == b.World.Hash(), "last of all now, on both, " + who);
            bool one = b.Claim(first), two = a.Claim(first); c.For(wait); Check(one && two && a.World.Things[first].Who == 0 && b.World.Things[first].Who == 0, "both reach for the same thing: both agree whose, " + who); a.PutDown(first, far, Quaternion.identity, Vector3.zero); c.For(wait);
            for (int i = 0; i < n; i++) if (a.World.Things[i].Place != Place.Aboard) { a.WashUp(i, far, Quaternion.identity); a.Catch(i); } c.For(wait); Check(a.World.Saved == n && b.World.Saved == n, "everything aboard, " + who);
            var rng = new System.Random(5); int stows = 0; double next = 0; string wrong = null; var held = new int[2];
            c.For(260, () =>
            {
                if (c.Net.Now < next) return; next = c.Net.Now + 0.05 + rng.NextDouble() * 0.15; int w = rng.Next(2), i = rng.Next(4) == 0 ? rng.Next(3) : rng.Next(n); var s = w == 0 ? a : b; var t = s.World.Things[i];
                if (t.Place == Place.Aboard) s.Claim(i); else if (t.Place == Place.Held && t.Who == w) { if (s.Stow(i)) stows++; } else if (w == 0 && t.Place == Place.Loose && a.Catch(i)) stows++;
                for (int k = 0; k < 2; k++) if (a.World.Carrying(k) > World.Hands) wrong ??= "too much in one pair of hands";
                for (int x = 0; x < n; x++) for (int y = 0; y < x; y++) if (a.World.Things[x].Place == Place.Aboard && a.World.Things[y].Place == Place.Aboard && a.World.Things[x].Order == a.World.Things[y].Order) wrong ??= "two things in one place";
            });
            c.For(wait + 2); Check(wrong == null, wrong + ", " + who); Check(stows > 400, $"on and off {stows} times, {who}"); bool same = a.World.Hash() == b.World.Hash(); for (int i = 0; i < n; i++) if (a.World.Things[i].Place != b.World.Things[i].Place || a.World.Things[i].Who != b.World.Things[i].Who || a.World.Things[i].Place == Place.Aboard && a.World.Things[i].Order != b.World.Things[i].Order || a.World.Things[i].Place == Place.Sunk) same = false; Check(same, "and both rafts are alike after it, " + who);
            int mine = 0; for (int i = 0; i < n; i++) if (b.World.Things[i].Place == Place.Aboard && b.Claim(i)) mine++; c.For(wait); b.Leave(); c.For(1); for (int i = 0; i < n; i++) if (a.World.Things[i].Place == Place.Held && a.World.Things[i].Who == 1) mine = -99; Check(mine >= 0, "what a friend had taken stays when they go, " + who);
        }
        // The count starting again keeps the order they were in.
        var o = new World(5, 0) { Stage = Stage.Sea, NextOrder = 255 }; o.Fates[0] = Fate.Playing; byte[] was = { 250, 7, 254, 90, 0 }; for (int i = 0; i < 4; i++) { o.Things[i].Place = Place.Aboard; o.Things[i].Order = was[i]; }
        ulong changed = 0; Check(o.HostStow(4, ref changed) && o.Things[1].Order == 0 && o.Things[3].Order == 1 && o.Things[0].Order == 2 && o.Things[2].Order == 3 && o.Things[4].Order == 4 && o.NextOrder == 5 && changed == 31, "counted again from nought, in the same order");
        o.Stage = Stage.Scramble; Check(!o.Apply(0, new Op { Kind = OpKind.Claim, Index = 1 }, ref changed), "on the ship, what is aboard stays aboard");
    }

    /// Broken and made-up messages in the middle of the voyage: nothing throws, and what is shown stays a place.
    static void LegRubbish()
    {
        for (int g = 0; g < 24; g++)
        {
            var c = new Crewed(g, Weather.All[1]); var rng = new System.Random(g); bool some = g % 2 == 0; c.Net.Meddle = d => { if (rng.NextDouble() < (some ? 0.02 : 0.3)) for (int k = rng.Next(1, 4); k > 0; k--) d[rng.Next(d.Length)] = (byte)rng.Next(256); return true; };
            c.Two.Paddling = true; c.Two.Push = 1f; bool sane = true; c.For(15, () => { c.A.ShowCaptain(new CaptainState()); c.B.ShowCaptain(new CaptainState()); if (rng.Next(9) == 0) c.B.AskLift(LiftKind.Shoulders); if (rng.Next(9) == 0) c.A.AskLift(LiftKind.Shoulders); if (rng.Next(9) == 0) c.B.EndLift(); sane &= Pack.Sane(c.B.Lift.To.x + c.A.Lift.To.y) && c.B.Lift.By < 2 && c.A.Lift.By < 2; sane &= Pack.Sane(c.Seen.At.x + c.Seen.At.y + c.Seen.Heading + c.Seen.Velocity.magnitude + c.Seen.Hatch) && Pack.Sane(c.Truth.At.x + c.Truth.At.y); if (rng.Next(20) == 0) { var d = new byte[rng.Next(1, 200)]; rng.NextBytes(d); d[0] = (byte)rng.Next(14, 17); if (rng.Next(2) == 0) c.Net.Host.Inject(d); else c.End.Inject(d); } });
            Check(sane, "the sea survives rubbish"); Check(c.A.World.Stage == Stage.Sea, "and the host is still on it"); Interlocked_Add(500);
        }
    }
    static void Interlocked_Add(int n) => System.Threading.Interlocked.Add(ref _fuzzed, n);
}
