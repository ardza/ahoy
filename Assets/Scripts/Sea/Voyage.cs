using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    public enum RaftJob { None, Drink, Eat, Mend, Fish, Lash, Shelter }

    /// Everything the player may be doing in one step of the voyage.
    public struct VoyageHands
    {
        public RaftHands Raft; public FindHands Find; public RaftJob Job;
        public bool Strike; public float StrikeAt;   // at a shark: which way, as a heading
        public Vector2 Walk;                         // ashore, in the island's own space, 0..1 long
        public bool GoAshore, GoAboard, LightFire, RingBell;
        /// Item to throw over the side to ride lighter, or null.
        public string Jettison;
    }

    /// <summary>
    /// One voyage from the leap onwards: the raft, the captain, the weather and whatever is near. Plain C#, stepped by time, so the
    /// same thing runs in the game and in a thousand test voyages. It decides what is true; Unity shows it.
    /// </summary>
    public sealed partial class Voyage : IFindVisitor
    {
        public readonly SeaChart Chart;
        public readonly RaftNav Nav = new RaftNav();
        public readonly RaftHull Hull = new RaftHull();
        public readonly SeaBody Body = new SeaBody();
        public readonly Stores Stores = new Stores();
        public readonly SharkWatch Shark = new SharkWatch();
        public readonly List<string> CrewAboard = new List<string>();
        public readonly List<Find> Guests = new List<Find>();
        public readonly HashSet<long> Seen = new HashSet<long>();
        public readonly Leavings Left = new Leavings();

        public float Time { get; private set; }
        public SeaClock Clock => new SeaClock(Time);
        public WeatherNow Now { get; private set; }
        public FindSite Site { get; private set; }
        public IslandStay Stay { get; private set; }
        public bool Ashore { get; private set; }
        /// Where the captain stands on the island. The voyage walks him in tests; in the game the real captain sets it.
        public Vector2 Captain;
        public bool Over { get; private set; }
        public string Cause { get; private set; }
        public bool BeaconLit { get; private set; }
        public bool WhaleFriend { get; private set; }
        /// Cargo tied down. Holds until the next storm has worked it loose.
        public bool Lashed { get; private set; }
        public bool Dark => Clock.Dark;

        public event Action<string> Cued;
        public event Action<Find> Sighted;
        /// Which board was hit (-1 for a wave over all of them), and by what.
        public event Action<int, string> BoardHit;
        /// It slid off, was washed off or was thrown over. It is drifting now and may be met again.
        public event Action<string> CargoLost;
        public event Action<Loot> Gained;

        readonly Dictionary<long, int[]> memory = new Dictionary<long, int[]>();
        readonly List<Find> near = new List<Find>();
        Rng dice; float quiet, look, job, crewMeal, rain, reefKnock, reefHang, calmUntil = -1f, friendRested; int guestNo, storySlot = -1, again;
        string hurtBy, lastBlow = "the sea"; RaftJob lastJob;
        // The four things that come once: when they are due. The first day has none of them.
        static readonly FindKind[] Once = { FindKind.Whale, FindKind.SaintOrla, FindKind.OtherRaft, FindKind.FogBank };
        readonly float[] due = { SeaTuning.DayLength + 70f, SeaTuning.DayLength + 240f, SeaTuning.DayLength + SeaTuning.NightStarts, 2f * SeaTuning.DayLength + 60f };

        Voyage(SeaChart chart) { Chart = chart; dice = new Rng(Hash.Mix(chart.Seed, 0x5EAu)); Now = Chart.Weather.At(0f); }
        Voyage(uint seed) { Chart = new SeaChart(seed); dice = new Rng(Hash.Mix(seed, 0x5EAu)); Now = Chart.Weather.At(0f); }

        /// haul: ids on the raft at the leap. left: ids that went down with the ship.
        public Voyage(uint seed, IEnumerable<string> haul, IEnumerable<string> left, IEnumerable<string> crew = null) : this(seed)
        {
            foreach (var i in haul) Stores.Add(new Loot(i));
            if (crew != null) CrewAboard.AddRange(crew);
            Left.Share(left, seed);
            Chart.FirstDay[0].Cargo = DriftCargo();
            Nav.Heading = Chart.FirstHeading;
            if (Has("bell")) Chart.Weather.Curse = 0.12f;
        }

        // ------------------------------------------------------------ IFindVisitor

        public bool Has(string item) => item == "food" ? Stores.Meals > 0 : Stores.Has(item);
        public bool Spend(string item) => Stores.Spend(item);
        public void Gain(Loot l)
        {
            if (l.Id.StartsWith("left:")) l = new Loot(Left.Take(l.Id.Substring(5)) ?? "board");
            // A second one of something is only good for its wood.
            if (l.Id != "keg" && l.Id != "hardtack" && l.Id != "limes" && l.Id != "saltpork" && l.Id != "pistol" && Stores.Items.Contains(l.Id)) l = new Loot("board");
            Stores.Add(l); Gained?.Invoke(l);
        }
        public void Hurt(float amount, string by) { Body.Hurt(amount); if (amount > 0.5f) hurtBy = by; }
        public void Soak() => Body.Wet = 1f;
        /// On the first day a splash is only a splash.
        public void Splash(float amount) => Shark.Stir(Clock.Day == 0 ? amount * 0.3f : amount);
        public void LoseBoard(string by) => HitBoard(by, true);
        public void Drown(string by) => End("drowned in " + by);
        public void Cue(string id)
        {
            if (id == "whale_tows" || id == "whale_free") { WhaleFriend = true; friendRested = Time + 240f; }
            if (id == "beacon_lit") BeaconLit = true;
            if (id == "crab_theft") CrabsTake();
            if (id == "view") foreach (var f in new List<Find>(Around(1000f))) See(f);
            Cued?.Invoke(id);
        }
        public int Crew => CrewAboard.Count;
        public float Vigour => Body.Vigour;
        public Vector2 RaftAt => Nav.At;
        public Vector2 NearestLand
        {
            get
            {
                Find best = null; float bd = 1e9f;
                foreach (var f in Around(1500f))
                {
                    if (!f.IsIsland || memory.ContainsKey(f.Id)) continue;
                    float d = Chart2.Dist(f.At, Nav.At) * (f.Kind == FindKind.LargeIsland ? 0.6f : 1f);
                    if (d < bd) { bd = d; best = f; }
                }
                return best != null ? best.At : Nav.At + Chart2.Dir(Chart.FirstHeading) * 400f;
            }
        }

        // ------------------------------------------------------------ asking about the world

        public int Load => Stores.Load + CrewAboard.Count;
        /// How heavily she rides for her size: 0 bare, 1 about ten load on twelve boards. Everything about her handling follows from this.
        public float Ride => RaftNav.RideOf(Load, Hull.Count, (leg != null ? sea.Rigs.Has(RigKind.Float) : Standing("float", "barrel", "rope")) ? 1 : 0);
        public bool HasSail => Has("sailcloth") || Standing("blanket_sail", "blanket", "oar");
        /// Shared list: use it before asking again.
        public List<Find> Around(float radius)
        {
            near.Clear(); Chart.Near(Nav.At, radius, near);
            foreach (var g in Guests) if (Chart2.Dist(g.At, Nav.At) <= radius) near.Add(g);
            return near;
        }
        public bool Finished(Find f) => memory.TryGetValue(f.Id, out var m) && m[0] == -1;
        /// What a find on the water remembers of earlier visits.
        public int MemoryOf(Find f) => memory.TryGetValue(f.Id, out var m) && m.Length > 1 ? m[1] : 0;
        public bool Visited(Find f) => memory.ContainsKey(f.Id);
        public bool Sheltered { get; private set; }
        public Find IslandHere { get; private set; }
        public Vector2 RaftOnIsland => IslandHere != null ? IslandHere.ToLocal(Nav.At) : Vector2.zero;
        /// Inside a reef the hills take most of the wind, so a raft can always be paddled out again.
        public Vector2 WindHere => Now.Wind * (IslandHere == null ? 1f : Mathf.Lerp(0.35f, 1f, Chart2.Smooth01((Chart2.Dist(IslandHere.At, Nav.At) - IslandHere.Radius + 14f) / 14f)));
        public bool InLagoon => IslandHere != null && Chart2.Dist(IslandHere.At, Nav.At) < IslandHere.Radius - 14f;
        /// A safe moment to save: not under water, not beside a lit fuse, not mid-raid. The game saves at the first such moment after dawn.
        public bool CanSave => !Over && !(Site != null && Site.Busy) && Shark.Mood == SharkMood.Away && Now.StormTime < 0f && (Stay == null || Stay.Crabs != CrabState.Raiding);

        // ------------------------------------------------------------ the step

        public void Step(float dt, in VoyageHands h)
        {
            if (Over || FirstLeg) return;
            float t0 = Time; Time += dt; Now = Chart.Weather.At(Time); IslandHere = Chart.IslandAt(Nav.At);

            bool busy = Site != null && Site.Busy, diving = busy && Site.Find.Kind == FindKind.Wreck;
            var rh = h.Raft;
            if (Ashore || busy) { rh.StrokeLeft = rh.StrokeRight = false; rh.Steer = 0f; rh.Sail = 0f; if (busy) rh.Shove = rh.Haul = false; }
            if (Ashore && Chart2.Dist(RaftOnIsland, Captain) > 5f) rh.Shove = rh.Haul = false;
            Nav.Step(dt, rh, Chart, Time, WindHere, Ride, HasSail, Has("oar"), Body.Vigour);
            Ground(dt);
            if (Site is FogSite fog) { Nav.Turning += fog.Twist * dt; Nav.At += fog.Push * dt; }
            if (Site is WhaleSite w && w.State == WhaleState.Towing)
            {
                var to = NearestLand - Nav.At; Nav.Velocity += (to.normalized * WhaleSite.TowSpeed - Nav.Velocity) * Mathf.Min(1f, dt * 0.8f);
                Nav.Heading += Chart2.Turn(Nav.Heading, Chart2.Heading(to)) * Mathf.Min(1f, dt);
                w.Find.At = Nav.At + to.normalized * 11f;
            }
            if (h.Jettison != null && Stores.Items.Contains(h.Jettison) && !busy && !Ashore) Overboard(h.Jettison);

            Jobs(dt, h, busy);
            Storm(t0, Time, h);
            Sharks(dt, h);
            Horizon(dt);
            Visit(dt, h);
            foreach (var g in Guests) if (g.Kind == FindKind.Leavings || g.Kind == FindKind.OtherRaft || g.Kind == FindKind.Whale) g.At += (Chart.Current(g.At, Time) + g.Drift + Now.Wind * (g.Kind == FindKind.Leavings ? 0.035f : 0f)) * dt;
            var first = Chart.FirstDay[0]; first.At += (Chart.Current(first.At, Time) + Now.Wind * 0.035f) * dt;

            Sheltered = h.Job == RaftJob.Shelter && (Ashore || Has("sailcloth") || Has("blanket") || Has("oilskin"));
            bool fire = Ashore && Stay.Fire && Chart2.Dist(Captain, Stay.Shape.Landing) < 16f;
            Body.Step(dt, Dark, Now.Rain * (Has("oilskin") ? 0.4f : 1f), Now.WindSpeed, fire, Sheltered, diving || rh.StrokeLeft || rh.StrokeRight);
            if (CrewAboard.Contains("doc") && Body.Injury > 0f) Body.Injury = Mathf.Max(0f, Body.Injury - dt / 400f);
            Rain(dt); FeedCrew(dt); Rigs(dt);
            if (Body.Collapsed) End("collapsed from " + (Body.Injury >= 2.75f && hurtBy != null ? hurtBy : Body.Worst));
            if (Hull.Foundered) End("the raft broke up: " + lastBlow);
        }

        void End(string cause) { if (Over) return; Over = true; Cause = cause; Cued?.Invoke("over"); }

        void HitBoard(string by, bool outright)
        {
            int b = Hull.Strike(ref dice, outright); lastBlow = by; if (b >= 0) BoardHit?.Invoke(b, by);
        }

        /// Nothing vanishes. What goes over the side drifts, or the crabs have it by the time you meet it.
        void Overboard(string id)
        {
            Stores.Drop(id); Left.At[Leavings.IsSinker(id) ? "crabs" : "drift"].Insert(0, id); CargoLost?.Invoke(id);
        }

        /// Crabs carry off the first thing they can lift. It goes on the pile up the beach, where it can be taken back.
        void CrabsTake()
        {
            foreach (var id in Stores.Items) if (SeaItems.Load(id) < 4) { Stores.Drop(id); Left.At["crabs"].Insert(0, id); CargoLost?.Invoke(id); return; }
        }

        /// Something loose goes over the edge, unless it is tied down. The Bell never slides: it is too heavy.
        void Slide(float chance)
        {
            if (Lashed || Stores.Items.Count == 0 || !dice.Chance(chance)) return;
            string id = Stores.Items[dice.Range(0, Stores.Items.Count)]; if (SeaItems.Load(id) < 4) Overboard(id);
        }

        // ---- ground, reef and tide
        void Ground(float dt)
        {
            var isle = IslandHere; reefKnock -= dt; reefHang -= dt;
            if (isle == null) return;
            if (Nav.HitSpeed > 0.35f && reefKnock <= 0f)
            {
                var l = isle.ToLocal(Nav.At); reefKnock = 6f;
                if (Chart.Shape(isle).Shore(l.x, l.y) < -5f) { HitBoard("the reef", false); if (Nav.HitSpeed > 1.2f) HitBoard("the reef", false); Cued?.Invoke("reef"); }
                else if (Nav.HitSide > 0.62f && Nav.HitSpeed > 0.6f && !Has("oar")) { HitBoard("the surf", false); Cued?.Invoke("surf"); }
                else Cued?.Invoke("beached");
            }
            if (!Ashore) return;
            // The tide may take her while the captain is ashore, but never for good: she hangs up on the reef and is knocked about there.
            var d = Nav.At - isle.At; float far = d.magnitude, edge = isle.Radius - 16f;
            if (far <= edge) return;
            Nav.At = isle.At + d * (edge / far); Nav.Velocity = Vector2.zero;
            if (reefHang <= 0f) { reefHang = 25f; Cued?.Invoke("raft_on_reef"); if (Hull.Count > 6) HitBoard("the reef", false); }
        }

        // ---- things done with the hands on deck
        void Jobs(float dt, in VoyageHands h, bool busy)
        {
            if (h.LightFire && Ashore && !Stay.Fire) Stay.LightFire(this);
            if (h.Job != lastJob || busy) { job = 0f; lastJob = h.Job; }
            if (busy || h.Job == RaftJob.None || h.Job == RaftJob.Shelter) return;
            job += dt * Body.Vigour;
            switch (h.Job)
            {
                case RaftJob.Drink: if (job > 3f) { job = 0f; if (Spend("drink")) Body.Drink(); } break;
                case RaftJob.Eat: if (job > 4f) { job = 0f; if (Spend("food")) Body.Eat(); } break;
                case RaftJob.Lash: if (!Ashore && Has("rope") && job > 6f) { job = 0f; Lashed = true; Cued?.Invoke("tied"); } break;
                case RaftJob.Fish:
                    if (Ashore) break;
                    if (job > (Has("net") ? SeaTuning.FishNet : Has("hooks") || Has("harpoon") ? SeaTuning.FishHook : SeaTuning.FishHands) * (Dark && Has("lantern") ? 0.7f : 1f)) { job = 0f; Stores.Food++; Splash(0.2f); Cued?.Invoke("fish"); }
                    break;
                case RaftJob.Mend:
                    if (Ashore && Chart2.Dist(RaftOnIsland, Captain) > 6f) break;
                    int b = Hull.NeedsMending(Stores.Boards); if (b < 0) break;
                    bool good = Has("hammer"); if (job < (good ? 4f : 9f) * (CrewAboard.Contains("oda") ? 0.5f : 1f)) break;
                    job = 0f; if (Hull.Boards[b] == BoardState.Gone) Spend("board");
                    Hull.Mend(b, good); Cued?.Invoke("mended");
                    break;
            }
        }

        // ---- storm. A light raft is thrown about and spun; a heavy one sits steady and lets the sea wash over the deck.
        void Storm(float t0, float t1, in VoyageHands h)
        {
            if (h.RingBell && Has("bell") && Time > calmUntil) { calmUntil = Time + 8f; Chart.Weather.Curse += 0.05f; Cued?.Invoke("bell_rung"); }
            if (InLagoon || Ashore || Time < calmUntil || !Chart.Weather.WaveBetween(t0, t1, out var wave)) return;
            float side = Mathf.Abs(Mathf.Sin(Chart2.Turn(Nav.Heading, wave.From) * Mathf.Deg2Rad)), light = RaftNav.LightOf(Ride), heavy = RaftNav.HeavyOf(Ride);
            Cued?.Invoke("storm_wave_" + wave.InSet);
            if (Hull.Wave(wave.Size, side, light, heavy, h.Raft.SeaAnchor && Has("anchor"), ref dice) > 0) { lastBlow = "a storm"; BoardHit?.Invoke(-1, "a storm"); }
            Nav.Turning += dice.Range(-1f, 1f) * wave.Size * (14f + 42f * light) * (1f - 0.8f * heavy);
            Slide(wave.Size * (0.10f + 0.35f * light) * (0.3f + 0.7f * side));
            if (light > 0f && dice.Chance(0.5f * light * wave.Size)) { Hurt(0.25f, "a fall"); Cued?.Invoke("stumble"); }
            if (heavy > 0f && dice.Chance(0.9f * heavy)) { Soak(); Cued?.Invoke("awash"); if (Stores.Food > 0 && dice.Chance(0.55f)) Stores.Food--; else if (Stores.Drinks >= 1f && dice.Chance(0.4f)) Stores.Drinks--; }
            if (wave.InSet == 2 && dice.Chance(0.25f)) Lashed = false;
        }

        // ---- shark
        void Sharks(float dt, in VoyageHands h)
        {
            if (Site is WhaleSite ws && ws.State == WhaleState.Towing) return;
            if (InLagoon || Ashore || Nav.Aground) { Shark.SendOff(); if (Shark.Mood == SharkMood.Away) Shark.Timer = Mathf.Max(Shark.Timer, 25f); }
            // A quick raft can simply leave it behind.
            if (Shark.Mood == SharkMood.Circling && Nav.SpeedThroughWater > 2.3f && dice.Chance(dt * 0.06f)) { Shark.SendOff(); Cued?.Invoke("shark_outrun"); }
            var was = Shark.Mood; float reach = Stores.FirstOf(SeaItems.Fenders) != null ? 1f : 0.55f;
            Shark.Step(dt, Mathf.Min(5f, Clock.Day + SeaChart.TierAt(Nav.At) * 0.5f), reach, h.Strike, h.StrikeAt, Crew == 0, ref dice);
            if (Shark.Mood != was)
            {
                Cued?.Invoke(SharkCues[(int)Shark.Mood]);
                if (Shark.Mood == SharkMood.Warning && WhaleFriend && Time > friendRested) { friendRested = Time + SeaTuning.DayLength; Shark.SendOff(); Cued?.Invoke("whale_returns"); }
            }
            if (!Shark.Bit) return;
            // With the captain in the water it is the captain it comes for.
            if (Site is DriftSite ds && ds.Busy) { Hurt(1.3f, "a shark"); return; }
            float light = RaftNav.LightOf(Ride), heavy = RaftNav.HeavyOf(Ride);
            // It gets its teeth under a light raft. A laden one barely moves: often the bite finds nothing, and seldom takes a whole board.
            if (dice.Chance(0.45f * heavy)) Cued?.Invoke("shark_thud"); else HitBoard("a shark", Clock.Day > 0 && !dice.Chance(0.6f * heavy));
            Nav.Turning += dice.Sign * 60f * (0.2f + light) * (1f - heavy); Slide(0.12f + 0.4f * light);
        }
        static readonly string[] SharkCues = { "shark_gone", "shark_fin", "shark_bump", "shark_lunge", "shark_off" };

        // ---- rain and crew
        void Rain(float dt)
        {
            if (Now.Rain < 0.5f || Stores.Drinks >= Stores.Room) return;
            rain += dt / (Standing("rain_catcher", "sailcloth", "barrel") ? 4.5f : Has("sailcloth") ? 9f : Has("barrel") || Has("pot") ? 14f : 24f);
            if (rain > 1f) { rain = 0f; Stores.Drinks = Mathf.Min(Stores.Room, Stores.Drinks + 1f); }
        }
        public bool CrewFed { get; private set; } = true;
        void FeedCrew(float dt)
        {
            if (Crew == 0) return;
            crewMeal += dt * Crew; if (crewMeal < SeaTuning.DayLength * 0.9f) return;
            crewMeal = 0f; CrewFed = Spend("drink") & Spend("food"); if (!CrewFed) Cued?.Invoke("crew_hungry");
        }

        // ------------------------------------------------------------ what comes over the horizon

        Loot[] DriftCargo()
        {
            string own = Left.Take("drift");
            return new[] { new Loot("drink", Clock.Day < 2 ? 2 : 1), new Loot("food", Clock.Day < 2 && dice.Chance(0.4f) ? 2 : 1), new Loot(Clock.Day < 2 || dice.Chance(0.35f) ? "board" : "wood"), new Loot(own ?? "wood", own != null ? 1 : 2) };
        }

        void See(Find f) { if (Seen.Add(f.Id)) { quiet = 0f; Sighted?.Invoke(f); } }

        void Horizon(float dt)
        {
            quiet += dt; look -= dt;
            if (look <= 0f)
            {
                look = 0.5f; bool glass = Has("spyglass") || CrewAboard.Contains("pip");
                foreach (var f in Around(glass ? 1100f : 800f)) if (!Seen.Contains(f.Id) && Chart2.Dist(f.At, Nav.At) < SeaChart.Sight(f, Standing("mast_light", "chandelier", "rope") ? Mathf.Max(0.7f, Clock.Light) : Clock.Light, Now.Mist, glass)) See(f);
                for (int i = Guests.Count - 1; i >= 0; i--)
                {
                    var g = Guests[i]; float d = Chart2.Dist(g.At, Nav.At); int o = Array.IndexOf(Once, g.Kind);
                    bool past = Finished(g) || d > (o < 0 ? 260f : 600f) || g.Leaves > 0f && Time > g.Leaves || g.Kind == FindKind.OtherRaft && !Dark;
                    if (!past || Site != null && Site.Find == g) continue;
                    // Passed by without a visit: it comes round once more, a day later.
                    if (o >= 0 && !Visited(g) && !g.Again) { due[o] = g.Kind == FindKind.OtherRaft ? (Dark ? Clock.Day + 1 : Clock.Day) * SeaTuning.DayLength + SeaTuning.NightStarts : Time + SeaTuning.DayLength * 0.8f; again |= 1 << o; }
                    Guests.RemoveAt(i);
                }
            }
            if (Ashore || InLagoon || Site != null || Now.Sky == Sky.Storm) return;
            float to = Nav.Velocity.magnitude > 0.3f ? Chart2.Heading(Nav.Velocity) : Nav.Heading; int slot = Clock.Day * 2 + (Dark ? 1 : 0);
            if (quiet > 45f && Now.UntilStorm > 80f && storySlot != slot)
                for (int o = 0; o < Once.Length; o++)
                {
                    bool night = Once[o] == FindKind.OtherRaft;
                    if (Time < due[o] || Dark != night || night && Clock.Hour > 540f) continue;
                    var probe = new Find { Kind = Once[o] }; var p = Nav.At + Chart2.Dir(to + dice.Range(-35f, 35f)) * (night ? 105f : (Once[o] == FindKind.Whale ? 0.7f : 0.9f) * SeaChart.Sight(probe, Clock.Light, Now.Mist, false));
                    // The lantern is simply there, and it comes to you. Everything else is raised from far off.
                    var drift = night ? (Nav.At - p).normalized * 0.45f : Vector2.zero;
                    if (!OpenWater(p, probe.Radius + (night ? 20f : 60f))) return; // try again next step, on another bearing
                    due[o] = 1e9f; storySlot = slot; Bring(Once[o], p, drift, -1f).Again = (again >> o & 1) != 0;
                    return;
                }
            if (quiet > SeaTuning.LongestQuiet || quiet > SeaTuning.ShortestQuiet && Stores.Drinks < 1f && Body.Water < 0.4f)
            {
                var probe = new Find { Kind = FindKind.Leavings }; var p = Nav.At + Chart2.Dir(to + dice.Range(-55f, 55f)) * (0.95f * SeaChart.Sight(probe, Clock.Light, Now.Mist, false));
                if (!OpenWater(p, 30f)) return;
                // It drifts to pass within a short paddle.
                var pass = Nav.At + Nav.Velocity * 40f + Chart2.Dir(to + 90f) * (dice.Sign * dice.Range(12f, 30f));
                Bring(FindKind.Leavings, p, (pass - p).normalized * 0.22f, Time + 300f).Cargo = DriftCargo(); quiet = 0f;
            }
        }

        bool OpenWater(Vector2 p, float gap)
        {
            foreach (var f in Around(700f)) if (Chart2.Dist(f.At, p) < gap + f.Radius) return false;
            return true;
        }

        Find Bring(FindKind kind, Vector2 at, Vector2 drift, float leaves)
        {
            guestNo++; var g = new Find { Id = -1000 - guestNo, Guest = true, Kind = kind, At = at, Drift = drift, Leaves = leaves, Seed = dice.Next(), Facing = dice.Range(0f, 360f), Tier = SeaChart.TierAt(at) };
            Guests.Add(g); return g;
        }

        // ------------------------------------------------------------ visiting

        void Visit(float dt, in VoyageHands h)
        {
            if (Site != null)
            {
                Site.Step(dt, this, h.Find);
                if (!Site.Busy && (Site.Done || Chart2.Dist(Site.Find.At, Nav.At) > Site.Find.Radius + 55f)) { Remember(Site.Find, Site.Done, new[] { Site.Memory }); Site = null; }
            }
            else if (!Ashore)
            {
                Find best = null; float bd = 34f;
                foreach (var f in Around(130f)) { if (f.IsIsland || Finished(f)) continue; float d = Chart2.Dist(f.At, Nav.At) - f.Radius; if (d < bd) { bd = d; best = f; } }
                if (best != null) Site = FindSite.Open(best, memory.TryGetValue(best.Id, out var m) ? m[1] : 0);
            }
            if (!Ashore && Stay?.Find != IslandHere)
            {
                if (Stay != null) Remember(Stay.Find, false, Stay.Memory());
                Stay = IslandHere == null ? null : new IslandStay(IslandHere, Chart.Shape(IslandHere), memory.TryGetValue(IslandHere.Id, out var m) ? Tail(m) : null);
            }
            if (Stay == null) return;
            if (!Ashore)
            {
                if (!h.GoAshore) return;
                var l = RaftOnIsland; float s = Stay.Shape.Shore(l.x, l.y);
                if (!Nav.Aground || s < -7f) { if (s < -12f) return; Soak(); Splash(0.1f); }
                Ashore = true; Captain = l; Cued?.Invoke("ashore"); return;
            }
            // Walking. Over water the captain swims, which is slow and wet.
            bool swim = Stay.Shape.Height(Captain.x, Captain.y) < Clock.Tide - 0.9f; if (swim) Soak();
            Captain += h.Walk * ((swim ? 1.3f : 4.4f) * Body.Vigour * dt);
            float raft = Chart2.Dist(RaftOnIsland, Captain);
            Stay.Step(dt, this, Captain, h.Find, raft, Dark, Nav.Aground);
            if (h.GoAboard && raft < 4f) { Ashore = false; Cued?.Invoke("aboard"); }
        }

        void Remember(Find f, bool done, int[] m) { var a = new int[m.Length + 1]; a[0] = done ? -1 : 0; Array.Copy(m, 0, a, 1, m.Length); memory[f.Id] = a; }
        static int[] Tail(int[] m) { var a = new int[m.Length - 1]; Array.Copy(m, 1, a, 0, a.Length); return a; }
    }
}
