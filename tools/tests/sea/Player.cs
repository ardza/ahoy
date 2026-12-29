using System;
using System.Collections.Generic;
using System.Linq;
using Ahoy.AtSea;
using UnityEngine;

/// The ways people play. None of them is clever; skill is how well the hands do it.
enum Style { Drifter, Careful, Bold, Planner }

/// <summary>A pretend player. It sees only what a player would (what has been sighted, what is near) and acts only through VoyageHands.</summary>
sealed class Player
{
    public readonly Style Style; public readonly float Skill; readonly System.Random r;
    public Find Target; readonly Dictionary<long, float> skip = new(); public readonly HashSet<long> Reached = new(); public readonly HashSet<long> Landed = new(); public readonly int[] Kinds = new int[8];
    public List<Find> Known = new(); public Find Bound; /* made up its mind to go here */ float think, strokeT, course; bool left, fend; SharkMood mood; float nerve; int spot = -1; float spotTime, ashoreTime; bool turningBack, leaving; int turnedAt; float hop; bool struck;
    public Player(Style s, float skill, int seed) { Style = s; Skill = skill; r = new System.Random(seed); course = float.NaN; }
    float U => (float)r.NextDouble();
    bool Sail(Voyage v) => v.HasSail;

    public VoyageHands Act(Voyage v, float dt)
    {
        var h = new VoyageHands(); var b = v.Body; think -= dt; hop += dt;
        if (float.IsNaN(course)) course = v.Chart.FirstHeading;
        if (v.Site != null && Reached.Add(v.Site.Find.Id)) Kinds[(int)v.Site.Find.Kind]++;

        // Sharks: decide once per lunge whether the hands are quick enough.
        if (v.Shark.Mood != mood) { mood = v.Shark.Mood; if (mood == SharkMood.Lunge) { bool armed = v.Stores.FirstOf(SeaItems.Fenders) != null; fend = Style == Style.Drifter && U < 0.5f ? false : U < (armed ? 0.5f + 0.45f * Skill : 0.2f + 0.45f * Skill); } }
        if (mood == SharkMood.Lunge && fend && v.Shark.Timer < 0.4f) { h.Strike = true; h.StrikeAt = v.Shark.From + (U - 0.5f) * 60; }

        if (v.Ashore && Reached.Add(v.Stay.Find.Id)) Kinds[(int)v.Stay.Find.Kind]++;
        if (v.Ashore) { Shore(v, ref h, dt); return h; }
        spot = -1; ashoreTime = 0;
        bool busy = v.Site != null && v.Site.Busy;
        if (!busy)
        {
            if (b.Water < 0.45f && v.Stores.Drinks >= 1) h.Job = RaftJob.Drink;
            else if (b.Food < 0.45f && v.Stores.Meals > 0) h.Job = RaftJob.Eat;
            else if (v.Now.Sky == Sky.StormComing && v.Has("rope") && !v.Lashed && Style != Style.Drifter) h.Job = RaftJob.Lash;
            else if (v.Hull.NeedsMending(v.Stores.Boards) >= 0 && (v.Now.StormTime < 0 || Skill > 0.5f)) h.Job = RaftJob.Mend;
            else if (v.Stores.Meals < 1 && b.Food < 0.6f && (v.Site == null || Style == Style.Drifter) || v.Stores.Meals < 3 && Target == null && v.Site == null) h.Job = RaftJob.Fish;
            else if ((v.Dark || v.Now.Rain > 0.3f) && b.Warmth < 0.6f) h.Job = RaftJob.Shelter;
            else if (v.Stores.Meals < 3 && v.Site == null && v.Dark) h.Job = RaftJob.Fish;
        }
        // Storm: bow into it.
        if (v.Now.StormTime >= 0 || v.Now.UntilStorm < 12)
        {
            if (v.InLagoon) { h.GoAshore = v.Nav.Aground; if (!h.GoAshore) SteerTo(v, ref h, Landing(v, v.IslandHere), dt); return h; }
            if (Style == Style.Drifter) return h;
            float off = Chart2.Turn(v.Nav.Heading, v.Now.WindTo + 180 + (1 - Skill) * 35 * MathF.Sin(v.Time * 0.3f)); h.Raft.Steer = Mathf.Clamp(off / 30, -1, 1);
            if (MathF.Abs(off) > 25) Stroke(ref h, dt); return h;
        }
        if (v.Site is FindSite s && Visit(v, s, ref h, dt)) return h;
        if (think <= 0) { think = 2; Choose(v); }
        if (Style == Style.Drifter) { if (v.IslandHere != null && v.Nav.Aground && !Landed.Contains(v.IslandHere.Id)) { h.GoAshore = true; Landed.Add(v.IslandHere.Id); } else if (v.Nav.Aground) h.Raft.Shove = true; return h; }

        if (leaving && v.IslandHere != null)
        {
            if (v.Nav.Aground) { h.Raft.Shove = true; return h; }
            var shape = v.Chart.Shape(v.IslandHere); var gap = v.IslandHere.ToChart(shape.Gap);
            if (Chart2.Dist(v.Nav.At, gap) < 6 || !v.InLagoon) leaving = false; else { SteerTo(v, ref h, gap, dt); return h; }
        }
        leaving = false;
        if (Target != null && Target.IsIsland)
        {
            if (v.IslandHere == Target && v.Nav.Aground) { var l = v.RaftOnIsland; if (v.Chart.Shape(Target).Shore(l.x, l.y) > -7) { h.GoAshore = true; Landed.Add(Target.Id); leaving = false; ashoreTime = 0; return h; } h.Raft.Shove = true; }
            SteerTo(v, ref h, v.IslandHere == Target ? Approach(v, Target) : Round(v, Approach(v, Target), Target), dt); return h;
        }
        if (Target != null) { SteerTo(v, ref h, Round(v, Target.At, null), dt); return h; }
        if (v.Nav.Aground) { h.Raft.Shove = true; return h; }
        // Nothing in sight: hold a course, bending away from land already visited.
        if (v.IslandHere != null) SteerTo(v, ref h, v.Nav.At + (v.Nav.At - v.IslandHere.At).normalized * 100, dt); else SteerTo(v, ref h, v.Nav.At + Chart2.Dir(course) * 200, dt);
        return h;
    }

    void Choose(Voyage v)
    {
        bool dry = v.Stores.Drinks < 3, parched = v.Stores.Drinks < 1, thin = v.Hull.Count < 10; float best = 0; Find pick = null;
        foreach (var f in Known.Concat(v.Guests))
        {
            if (!v.Seen.Contains(f.Id) || v.Finished(f) || skip.TryGetValue(f.Id, out var until) && v.Time < until) continue;
            float d = Chart2.Dist(f.At, v.Nav.At), want = 0; if (d > 900) continue;
            switch (f.Kind)
            {
                case FindKind.Leavings: want = 1.6f + (dry ? 1 : 0); if (d > 160) want = 0; break;
                case FindKind.Wreck: want = Style == Style.Bold ? 1.6f : Style == Style.Careful ? (v.Has("rope") || f.Ship == Ship.Widow ? 0.9f : 0.3f) : 1.2f; if (v.Body.Injury > 1) want = 0; if (v.Dark && Style != Style.Bold) want *= 0.4f; break;
                case FindKind.SaintOrla: want = v.Has("keg") || v.Has("hammer") || v.Has("oar") ? 1.6f : Style == Style.Bold ? 1f : 0.4f; break;
                case FindKind.SmallIsland: want = Landed.Contains(f.Id) ? (parched && (f.Island == IslandKind.CaveSpring || f.Island == IslandKind.Hut) ? 0.8f : 0) : 1.5f + (dry ? 1f : 0) + (thin ? 0.5f : 0); break;
                case FindKind.LargeIsland: want = Landed.Contains(f.Id) ? (parched ? 1f : 0) : 3.4f; break;
                case FindKind.Whale: want = Style == Style.Careful ? 0 : 1.4f; break;
                case FindKind.OtherRaft: want = Style == Style.Careful ? 0 : 1.6f; break;
                case FindKind.FogBank: want = v.Has("bell") ? 1.8f : Style == Style.Bold && U < 0.1f ? 0.6f : 0; break;
            }
            want /= 120 + d; if (d > 60 && MathF.Abs(Chart2.Turn(v.Now.WindTo, Chart2.Heading(f.At - v.Nav.At))) > 105) want *= 0.5f; // a long way against the wind
            if (f == Target) want *= 1.35f;
            if (want > best) { best = want; pick = f; }
        }
        if (Bound != null && !Landed.Contains(Bound.Id) && (pick == null || !(pick.Kind == FindKind.Leavings || Chart2.Dist(pick.At, v.Nav.At) < 90 && dry))) pick = Bound;
        if (pick != Target) { Target = pick; nerve = 0; }
        else if (Target != null && Target != Bound && (nerve += 2) > 480 && !Landed.Contains(Target.Id)) { skip[Target.Id] = v.Time + 500; Target = null; } // cannot get there: give up
        if (Target == null && v.Time > 60 && U < 0.02f) course = v.Now.WindTo + (U - 0.5f) * 80;
    }

    /// Go round islands that lie in the way, not over them.
    Vector2 Round(Voyage v, Vector2 p, Find not)
    {
        var to = p - v.Nav.At; float d = to.magnitude; to = to.normalized;
        foreach (var f in Known)
        {
            if (!f.IsIsland || f == not) continue; var o = f.At - v.Nav.At; float r = f.Radius + 12, along = Chart2.Dot(o, to), od = o.magnitude; if (along < 0 && od > r || along > d + r) continue;
            float across = o.x * to.y - o.y * to.x; if (MathF.Abs(across) > r) continue;
            float hd = Chart2.Heading(o); if (od < r + 4) return v.Nav.At + Chart2.Dir(hd + (across > 0 ? -1 : 1) * -(od < r - 6 ? 150 : 100)) * 40;
            float a = MathF.Asin(r / od) * Mathf.Rad2Deg + 4; return v.Nav.At + Chart2.Dir(hd + (across > 0 ? 1 : -1) * a) * MathF.Max(40, od);
        }
        return p;
    }

    Vector2 Landing(Voyage v, Find f) => f.ToChart(v.Chart.Shape(f).Landing);
    /// Round to the gap, then in.
    Vector2 Approach(Voyage v, Find f)
    {
        var s = v.Chart.Shape(f); var l = f.ToLocal(v.Nav.At); var gap = s.Gap;
        if (l.y < s.Landing.y && MathF.Abs(l.x - s.Landing.x) < s.GapHalf * 0.7f && l.y > gap.y - 14) return f.ToChart(new Vector2(s.Landing.x, s.Landing.y + 3));
        float a = Chart2.Heading(l), g = Chart2.Heading(gap), t = Chart2.Turn(a, g);
        if (MathF.Abs(t) > 32) return f.ToChart(Chart2.Dir(a + MathF.Sign(t) * 30) * (f.Radius + 14));
        return f.ToChart(new Vector2(gap.x, gap.y - 5));
    }

    void Stroke(ref VoyageHands h, float dt) { strokeT -= dt; if (strokeT > 0) return; strokeT = SeaTuning.StrokeGap * (1.25f - 0.2f * Skill); left = !left; h.Raft.StrokeLeft = left; h.Raft.StrokeRight = !left; }
    void SteerTo(Voyage v, ref VoyageHands h, Vector2 p, float dt)
    {
        var d = p - v.Nav.At; float dist = d.magnitude; bool sail0 = Sail(v); var cur = v.Chart.Current(v.Nav.At, v.Time);
        // Allow for everything carrying the raft that is not its own way through the water.
        cur = v.Nav.Aground ? cur : v.Nav.Velocity - Chart2.Dir(v.Nav.Heading) * v.Nav.SpeedThroughWater; var want = d.normalized * (sail0 ? 1.8f : 0.9f) - cur; float hd = Chart2.Heading(want), wind = Chart2.Turn(hd, v.Now.WindTo);
        bool sail = Sail(v) && dist > 12;
        if (sail && MathF.Abs(wind) > 112 && dist > 60 && v.Now.WindSpeed > 4) hd = v.Now.WindTo - MathF.Sign(wind) * 100 * (((int)(v.Time / 40) & 1) == 0 ? 1 : 1); // beat across the wind
        float off = Chart2.Turn(v.Nav.Heading, hd); h.Raft.Steer = Mathf.Clamp(off / 25 - v.Nav.Turning / 45, -1, 1);
        if (sail) h.Raft.Sail = MathF.Abs(off) < 60 ? 1 : 0.3f;
        if (Bound != null && Target == Bound && h.Job == RaftJob.Fish && v.Stores.Meals > 0) h.Job = RaftJob.None;
        bool lazy = h.Job != RaftJob.None && (dist > 40); // hands are full
        if (!lazy && (v.Nav.SpeedThroughWater < 1.2f || !sail) && (MathF.Abs(off) < 70 || v.Nav.SpeedThroughWater < 0.2f)) Stroke(ref h, dt);
    }

    /// True if the site has our attention.
    bool Visit(Voyage v, FindSite s, ref VoyageHands h, float dt)
    {
        if (skip.TryGetValue(s.Find.Id, out var until) && v.Time < until && !s.Busy) return false;
        float d = Chart2.Dist(v.Nav.At, s.Find.At); bool drifter = Style == Style.Drifter;
        void Skip(float secs) => skip[s.Find.Id] = v.Time + secs;
        switch (s)
        {
            case DriftSite ds:
            {
                int n = ds.Nearest(v.RaftAt); if (n < 0) return false;
                for (int i = 0; i < ds.Pieces.Count; i++) if (ds.Pieces[i].State is Bob.Swimming or Bob.Looped) n = i;
                h.Find.Pick = n; var p = ds.Pieces[n]; float pd = ds.Distance(n, v.RaftAt);
                if (p.State == Bob.Swimming) return true;
                if (p.State == Bob.Looped) { h.Find.Way = Way.Rope; h.Find.Work = !ds.SwellPulls || U > 0.6f + 0.4f * Skill; h.Job = RaftJob.None; return true; }
                h.Job = pd < 12 ? RaftJob.None : h.Job;
                if (v.Has("rope") && pd < 9.5f) { h.Find.Way = Way.Rope; if (hop > 1.6f) { hop = 0; h.Find.Strike = true; h.Find.Aim = 0.35f + 0.65f * MathF.Sqrt(U) * (0.6f + 0.4f * Skill); } return true; }
                if (pd < (v.Has("oar") ? 3.3f : 2.3f)) { h.Find.Way = Way.Reach; h.Find.Work = true; return true; }
                if (pd < (drifter ? 14 : 9) && v.Shark.Mood == SharkMood.Away && v.Body.Injury < 1 && U < 0.02f) { h.Find.Way = Way.Swim; h.Find.Work = true; return true; }
                if (drifter) return true;
                if (pd > 60) return false;
                // Close in gently; back up if we have slid past.
                var to = s.Find.At + p.Off - v.Nav.At; float offb = Chart2.Turn(v.Nav.Heading, Chart2.Heading(to));
                if (pd < 9 && MathF.Abs(offb) > 110) { h.Raft.Steer = 0; Stroke(ref h, dt); h.Raft.Back = true; return true; }
                if (pd < 5 && MathF.Abs(offb) < 60 && v.Nav.SpeedThroughWater > 0.7f) { h.Raft.Steer = Mathf.Clamp(offb / 25, -1, 1); return true; }
                SteerTo(v, ref h, s.Find.At + p.Off, dt); if (pd < 14) h.Raft.Sail = 0; return true;
            }
            case WreckSite w:
            {
                if (w.State == DiveState.Surface)
                {
                    turningBack = false; if (drifter || v.Dark && Style == Style.Careful || Style == Style.Careful && w.Dives >= 5) { Skip(900); return false; }
                    if (v.Body.Injury > 1.2f || v.Body.Warmth < 0.3f || v.Now.UntilStorm < 40) { Skip(120); return false; }
                    if (d > 9) { if (Target == null) Target = s.Find; if (Target != s.Find) return false; SteerTo(v, ref h, s.Find.At, dt); return true; }
                    if (v.Body.Water < 0.4f && v.Stores.Drinks >= 1 || v.Body.Food < 0.4f && v.Stores.Meals > 0) return true;
                    h.Job = RaftJob.None; if (w.Silt < 0.25f) h.Find.Swim = 1; return true;
                }
                int n = w.Next; float need = w.In / w.SpeedOut(v), spare = w.Air - need;
                float margin = Mathf.Lerp(-1.5f, 3f, Skill) + (Style == Style.Careful ? 2.5f : Style == Style.Bold ? -0.8f : 0.8f);
                if (n < 0 || spare < margin + 0.5f) turningBack = true;
                if (turningBack) { h.Find.Swim = -1; return true; }
                float to = w.Things[n].At - w.In; if (MathF.Abs(to) > 0.6f) h.Find.Swim = MathF.Sign(to); else h.Find.Work = true;
                if (w.Taken != turnedAt) { turnedAt = w.Taken; if (spare < 8) turningBack = true; }
                return true;
            }
            case JamSite j:
            {
                if (drifter) { Skip(900); return false; }
                if (d > 9) { if (Target != s.Find) return false; SteerTo(v, ref h, s.Find.At, dt); return true; }
                if (v.Body.Injury > 1.3f) { Skip(200); return false; }
                h.Job = RaftJob.None; Jam(v, j, ref h); return true;
            }
            case WhaleSite w:
            {
                if (drifter || Style == Style.Careful) { Skip(900); return false; }
                if (w.State == WhaleState.Towing) { if (v.IslandHere != null || Chart2.Dist(v.NearestLand, v.Nav.At) < 125) h.Find.Strike = true; return true; }
                if (w.State == WhaleState.Free) { h.Find.Way = Way.Reach; h.Find.Work = true; return true; }
                if (v.Body.Injury > 1.5f) { Skip(300); return false; }
                if (d > 11) { if (Target != s.Find) return false; SteerTo(v, ref h, s.Find.At, dt); return true; }
                h.Job = RaftJob.None;
                if (Style == Style.Planner && v.Stores.Drinks < 2 && v.Stores.Meals < 2) { h.Find.Way = Way.Reach; h.Find.Work = true; return true; }
                if (v.Has("rope") && !w.TiedOn && Skill > 0.4f) { h.Find.Way = Way.Rope; h.Find.Work = true; return true; }
                if (hop > 0.7f && (w.Easy || U > 0.5f + 0.5f * Skill)) { hop = 0; h.Find.Strike = true; }
                return true;
            }
            case OtherRaftSite g:
            {
                if (drifter || Style == Style.Careful) { Skip(400); return false; }
                if (g.State == GhostState.Aboard) { h.Find.Pick = g.Took ? Math.Max(0, Array.FindIndex(new[] { 0, 1, 2 }, i => (g.Looked >> i & 1) == 0)) : 9; h.Find.Work = true; if (g.Took && g.Looked == 7) { h.Find.Work = false; h.Find.Swim = -1; } return true; }
                if (g.State == GhostState.Fading) { h.Find.Swim = -1; return true; }
                if (g.Took) return false;
                if (d > 6) { if (Target != s.Find) return false; SteerTo(v, ref h, s.Find.At, dt); return true; }
                if (v.Has("rope")) { h.Find.Way = Way.Rope; h.Find.Work = true; } else { h.Find.Way = Way.Jump; if (g.GapNow < 1.2f && hop > 1) { hop = 0; h.Find.Strike = true; } }
                return true;
            }
            case FogSite f:
            {
                if (Target != s.Find) return false;
                if (v.Has("bell")) { h.Find.Way = Way.Bell; h.Find.Strike = true; }
                if ((nerve += dt) > 240) { Skip(2000); Target = null; return false; }
                SteerTo(v, ref h, float.IsNaN(f.Heard) ? s.Find.At : v.Nav.At + Chart2.Dir(f.Heard) * 60, dt); return true;
            }
        }
        return false;
    }

    void Jam(Voyage v, JamSite j, ref VoyageHands h)
    {
        if (j.State == JamState.KegPlaced) { h.Find.Strike = true; return; }
        if (j.State == JamState.FuseLit) { h.Find.StandClear = true; return; }
        if (v.Has("hammer")) { h.Find.Way = Way.Hammer; if (j.Beat > 0.8f && U < 0.3f + 0.6f * Skill) h.Find.Strike = true; else if (U < 0.02f) h.Find.Strike = true; }
        else if (v.Has("oar")) { h.Find.Way = Way.Lever; h.Find.Work = true; }
        else if (v.Has("keg")) { h.Find.Way = Way.Keg; h.Find.Work = true; }
        else { h.Find.Way = Way.Force; h.Find.Strike = true; }
    }

    void Shore(Voyage v, ref VoyageHands h, float dt)
    {
        ashoreTime += dt; spotTime += dt; var st = v.Stay; var b = v.Body; var raft = v.RaftOnIsland; float rd = Chart2.Dist(v.Captain, raft);
        bool storm = v.Now.StormTime >= 0 || v.Now.UntilStorm < 30, night = v.Dark || v.Clock.Part == DayPart.Dusk && v.Clock.Hour > 445;
        if (b.Water < 0.5f && v.Stores.Drinks >= 1) h.Job = RaftJob.Drink; else if (b.Food < 0.5f && v.Stores.Meals > 0) h.Job = RaftJob.Eat;
        VoyageHands hh = h;
        bool Go(Vector2 p, float near) { var d = p - v.Captain; if (d.magnitude < near) return true; hh.Walk = d.normalized * 0.75f; return false; }
        // Dodge the boar, boot the crabs.
        if (st.Boar == BoarState.Charging) { if (!struck) { struck = true; if (U < 0.35f + 0.6f * Skill) h.Find.Strike = true; } } else struck = false;
        if (st.Crabs == CrabState.Raiding) { hh = h; if (Go(raft, 3) && hop > 0.9f) { hop = 0; hh.Find.Strike = U < 0.5f + 0.5f * Skill; } h = hh; return; }
        // First thing: get her up the sand.
        if (rd < 4 && v.Nav.Aground && v.Nav.Hauled < 0.25f + 0.3f * Skill && !leaving && Style != Style.Drifter && ashoreTime < 40) { h.Raft.Haul = true; return; }
        // Fetch her back if the tide has her.
        if (!v.Nav.Aground && rd > 6 && ashoreTime > 3) { hh = h; if (Go(raft, 3.5f)) hh.GoAboard = true; h = hh; return; }
        int next = -1; float bestD = 1e9f;
        for (int i = 1; i < st.Left.Length; i++)
        {
            var k = st.Shape.Spots[i].Kind; bool worth = st.Left[i] > 0;
            if (k == SpotKind.Spring) worth = v.Stores.Drinks < v.Stores.Room - 1 || b.Water < 0.7f;
            if (k == SpotKind.View) worth &= Style != Style.Drifter;
            if (k == SpotKind.Hut) worth &= st.HutClear || v.Stores.Meals > 1 || v.Has("portrait") || b.Injury < 0.5f && Style != Style.Careful;
            if (k == SpotKind.BlockedCave) worth = !st.Blocked.Done && (v.Has("hammer") || v.Has("oar") || v.Has("keg")) && b.Injury < 1;
            if (k == SpotKind.CrabPile) worth |= st.Stolen > 0;
            if (k == SpotKind.Beacon) worth = !v.BeaconLit && !st.BeaconLit && v.Stores.Wood > 0 && (v.Stores.Wood >= IslandStay.BeaconNeeds - st.BeaconWood);
            if (k == SpotKind.Wood) worth &= v.Stores.Wood < 8;
            if (k == SpotKind.Climb && Style == Style.Careful) worth = false;
            if (!worth || night && k != SpotKind.Spring && k != SpotKind.Wood) continue;
            var a = st.Shape.Spots[i].At; float d = Chart2.Dist(new Vector2(a.x, a.z), v.Captain) * (k == SpotKind.Spring && v.Stores.Drinks < 2 ? 0.2f : 1);
            if (i == spot) d *= 0.4f; if (d < bestD) { bestD = d; next = i; }
        }
        if (next != spot) { spot = next; spotTime = 0; }
        if (Style == Style.Drifter && ashoreTime > 120) next = -1;
        if (storm || night && (next < 0 || b.Warmth < 0.6f || ashoreTime > 60 && b.Water > 0.5f)) next = -1;
        if (next > 0 && ashoreTime < 700)
        {
            var a = st.Shape.Spots[next].At; var k = st.Shape.Spots[next].Kind; hh = h;
            if (Go(new Vector2(a.x, a.z), 1.6f) && h.Job == RaftJob.None)
            {
                if (k == SpotKind.BlockedCave) Jam(v, st.Blocked, ref hh);
                else if (k == SpotKind.Hut && !st.HutClear) { if (v.Has("portrait") || v.Stores.Meals > 1) { hh.Find.Way = Way.Reach; hh.Find.Work = true; } else if (spotTime > 60) st.Left[next] = 0; }
                else hh.Find.Work = true;
            }
            h = hh; return;
        }
        // Night or storm: a fire by the raft, and wait. Otherwise back aboard and off.
        hh = h; var land = st.Shape.Landing;
        if (night || storm) { if (Go(new Vector2(land.x, land.y + 5), 1.5f)) { hh.LightFire = !st.Fire && b.Warmth < 0.9f; if (hh.Job == RaftJob.None) hh.Job = v.Hull.NeedsMending(v.Stores.Boards) >= 0 && rd < 6 ? RaftJob.Mend : RaftJob.Shelter; } h = hh; return; }
        if (Go(raft, 3.5f)) { if (v.Hull.NeedsMending(v.Stores.Boards) >= 0) hh.Job = RaftJob.Mend; else { hh.GoAboard = true; leaving = true; Target = null; course = Chart2.Heading(v.Nav.At - st.Find.At) + (U - 0.5f) * 120; } }
        h = hh;
    }
}
