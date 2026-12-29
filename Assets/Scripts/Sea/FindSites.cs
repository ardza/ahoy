using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    public enum Way { None, Rope, Reach, Swim, Keg, Hammer, Lever, Force, Jump, Bell }

    /// What the captain's hands are doing at a find this moment.
    public struct FindHands
    {
        public Way Way;
        public bool Work;       // held: haul, feel about, push, pull
        public bool Strike;     // one tap: throw the loop, hit on the beat, cut, jump, ring, dodge, fend
        public float Aim;       // how true a throw is, 0..1
        public float Swim;      // 1 further in .. -1 back out
        public bool StandClear; // get away from the keg
        public int Pick;        // which piece, or which thing to look at
    }

    /// <summary>What a find needs to know about, and can do to, whoever visits it. The voyage supplies it now; the real raft and captain do later.</summary>
    public interface IFindVisitor
    {
        bool Has(string item);
        bool Spend(string item);
        /// "left:stern" and so on hands over the next thing left there; if nothing is, a board.
        void Gain(Loot loot);
        void Hurt(float amount, string by);
        void Soak();
        void Splash(float amount);              // brings the shark
        void LoseBoard(string by);
        void Drown(string by);
        void Cue(string id);                    // for sound, voice and pictures; never the only sign of danger
        int Crew { get; }
        float Vigour { get; }
        bool Dark { get; }
        Vector2 RaftAt { get; }
        Vector2 NearestLand { get; }
    }

    /// <summary>One find being visited. Each kind is a small state machine; Memory is all that needs saving.</summary>
    public abstract class FindSite
    {
        public readonly Find Find;
        public bool Done { get; protected set; }
        protected Rng Dice;
        protected FindSite(Find f) { Find = f; Dice = new Rng(f.Seed); }
        public abstract int Memory { get; }
        /// Must not be saved or left at this instant (under water, fuse lit).
        public virtual bool Busy => false;
        public abstract string StateName { get; }
        public abstract void Step(float dt, IFindVisitor v, in FindHands h);

        public static FindSite Open(Find f, int memory)
        {
            switch (f.Kind)
            {
                case FindKind.Leavings: return new DriftSite(f, memory);
                case FindKind.Wreck: return new WreckSite(f, memory);
                case FindKind.SaintOrla: return new JamSite(f, memory);
                case FindKind.Whale: return new WhaleSite(f, memory);
                case FindKind.OtherRaft: return new OtherRaftSite(f, memory);
                case FindKind.FogBank: return new FogSite(f, memory);
                default: return null; // islands are walked: see IslandStay
            }
        }
        protected static int Bits(int m) { int n = 0; while (m != 0) { n += m & 1; m >>= 1; } return n; }
        protected float Off(IFindVisitor v) => Chart2.Dist(v.RaftAt, Find.At);
    }

    // ------------------------------------------------------------------------------------------------ what drifted off the ship

    public enum Bob { Adrift, Looped, Swimming, Aboard }

    /// <summary>
    /// Pieces of the Merry Widow, bobbing apart. Lasso: throw a loop, then haul in the slack of the swell; haul against the pull and
    /// the loop slips. Reach: bring the raft alongside. Swim: sure, but wet, slow, and loud to a shark.
    /// </summary>
    public sealed class DriftSite : FindSite
    {
        public sealed class Piece { public Bob State; public Vector2 Off; public float Line, Strain, Out; public bool Towing; public Loot Loot; }
        public readonly List<Piece> Pieces = new List<Piece>();
        float time; readonly float phase; int hand;
        public const float ThrowRange = 11f, ReachOar = 3.4f, ReachHand = 2.4f, SwellTime = 5f;
        /// True while the swell drags the piece away: ease off.
        public bool SwellPulls => (time + phase) % SwellTime > 3.1f;

        public DriftSite(Find f, int memory) : base(f)
        {
            phase = Dice.Range(0f, 5f);
            var cargo = f.Cargo ?? new[] { new Loot("drink", 2), new Loot("food", 2), new Loot("board") };
            for (int i = 0; i < cargo.Length; i++)
                Pieces.Add(new Piece { Off = Chart2.Dir(Dice.Range(0f, 360f)) * Dice.Range(1.5f, 7f), Loot = cargo[i], State = (memory >> i & 1) != 0 ? Bob.Aboard : Bob.Adrift });
            Done = Nearest(f.At) < 0;
        }

        public override int Memory { get { int m = 0; for (int i = 0; i < Pieces.Count; i++) if (Pieces[i].State == Bob.Aboard) m |= 1 << i; return m; } }
        public override string StateName => hand < Pieces.Count ? Pieces[hand].State.ToString() : "Empty";
        public override bool Busy { get { foreach (var p in Pieces) if (p.State == Bob.Swimming) return true; return false; } }
        public float Distance(int i, Vector2 raft) => Mathf.Max(0f, Chart2.Dist(Find.At + Pieces[i].Off, raft) - 1.7f);
        /// Nearest piece still out there, or -1.
        public int Nearest(Vector2 raft)
        {
            int b = -1; float bd = 1e9f;
            for (int i = 0; i < Pieces.Count; i++) if (Pieces[i].State != Bob.Aboard && Distance(i, raft) < bd) { bd = Distance(i, raft); b = i; }
            return b;
        }

        public override void Step(float dt, IFindVisitor v, in FindHands h)
        {
            time += dt; hand = h.Pick;
            for (int i = 0; i < Pieces.Count; i++) if (Pieces[i].State == Bob.Swimming && i != h.Pick) Swim(dt, v, Pieces[i], Distance(i, v.RaftAt));
            if (h.Pick < 0 || h.Pick >= Pieces.Count) return;
            var p = Pieces[h.Pick]; float d = Distance(h.Pick, v.RaftAt);
            switch (p.State)
            {
                case Bob.Adrift:
                    if (h.Way == Way.Rope && h.Strike && v.Has("rope") && d < ThrowRange)
                    {
                        if (h.Aim > 0.3f + 0.045f * d) { p.State = Bob.Looped; p.Line = d; p.Strain = 0f; v.Cue("loop_on"); } else v.Cue("loop_miss");
                    }
                    else if (h.Way == Way.Reach && h.Work && d < (v.Has("oar") ? ReachOar : ReachHand)) { p.Strain += dt; if (p.Strain > 1f) Land(v, p); }
                    else if (h.Way == Way.Swim && h.Work && d < 40f) { p.State = Bob.Swimming; p.Out = 0f; p.Towing = false; v.Soak(); v.Cue("splash_big"); }
                    break;
                case Bob.Looped:
                    p.Line = Mathf.Min(p.Line, d + 0.5f);
                    if (h.Work) { p.Line -= (SwellPulls ? 0.45f : 1.35f) * v.Vigour * dt; p.Strain += (SwellPulls ? 0.75f : -0.5f) * dt; } else p.Strain -= 1.2f * dt;
                    p.Strain = Mathf.Max(0f, p.Strain);
                    if (p.Strain > 1f) { p.State = Bob.Adrift; p.Strain = 0f; v.Cue("loop_slips"); }
                    else if (p.Line <= 0f) Land(v, p);
                    else if (d > p.Line) p.Off += (v.RaftAt - (Find.At + p.Off)).normalized * (d - p.Line);
                    break;
                case Bob.Swimming: Swim(dt, v, p, d); break;
            }
            Done = Nearest(v.RaftAt) < 0;
        }

        static void Swim(float dt, IFindVisitor v, Piece p, float d)
        {
            v.Splash(0.045f * dt);
            p.Out += (p.Towing ? -0.85f : 1.6f) * v.Vigour * dt;
            if (!p.Towing && p.Out >= d) p.Towing = true;
            else if (p.Towing && p.Out <= 0f) Land(v, p);
        }

        static void Land(IFindVisitor v, Piece p) { p.State = Bob.Aboard; v.Gain(p.Loot); v.Cue("land_raft"); }
    }

    // ------------------------------------------------------------------------------------------------ the wrecks

    public enum DiveState { Surface, Swimming, Feeling, Drowned, Gone }

    /// <summary>
    /// A flooded cabin, one breath at a time. Everything stirs up silt, and silt is what kills: it hides the way out. A rope is the
    /// way out. A lantern finds things and shows where air is trapped. She settles a little with every dive and after seven she goes.
    /// The first is the captain's own cabin, broken off with the stern: the same room as in the sixty seconds, on its side, and
    /// things are where they were left. The rest are other ships the Bell took. Each has one trouble of its own:
    /// the chair-maker's is choked with floating chairs, the hen boat has a live hen in its air pocket, and the candle ship's
    /// cargo has risen to the ceiling, so one flint lights the whole cabin, and there is a flint just inside the door.
    /// </summary>
    public sealed class WreckSite : FindSite
    {
        public DiveState State { get; private set; }
        public struct Thing { public float At; public Loot Loot; }
        public readonly Thing[] Things;
        public Ship Ship => Find.Ship;
        public float In { get; private set; }      // metres in from the open sea
        public float Air { get; private set; }     // seconds of breath left; below 0 the edges close in
        public float Silt { get; private set; }
        public int Taken { get; private set; }
        public int Dives { get; private set; }
        public const float AirAt = 5.6f; public const int LastDive = 7;
        public float Length => 9.5f + 0.6f * Dives;
        /// Lit well enough to see by.
        public bool Lit(IFindVisitor v) => v.Has("lantern") || Ship == Ship.Candles && v.Has("flint");
        /// The hen can be heard from the door; other pockets have to be seen.
        public bool KnowsAir(IFindVisitor v) => Ship == Ship.Hens || Lit(v);
        float feel; bool airUsed;

        public WreckSite(Find f, int memory) : base(f)
        {
            Taken = memory & 0xff; Dives = memory >> 8 & 0xff;
            Loot L(string id, int n = 1) => new Loot(id, n);
            // What they were carrying when they went down, nearest the door first.
            var l = Ship == Ship.Widow ? new[] { L("food", 2), L("left:stern"), L("left:stern"), L("left:stern"), L("left:stern") }
                : Ship == Ship.Chairs ? new[] { L("board", 2), L("tackle"), L("drink", 3), L("board", 3), L("left:cave") }
                : Ship == Ship.Hens ? new[] { L("food", 2), L("drink", 2), L("hen"), L("net") }
                : new[] { L("flint"), L("food", 2), L("oil", 4), L("chandelier") };
            Things = new Thing[l.Length];
            for (int i = 0; i < l.Length; i++) Things[i] = new Thing { At = l[i].Id == "hen" ? AirAt : 1.6f + 7.2f * i / (l.Length - 1), Loot = l[i] };
            Check();
        }

        public override int Memory => Taken | Dives << 8;
        public override bool Busy => State == DiveState.Swimming || State == DiveState.Feeling;
        public override string StateName => State.ToString();
        void Check() { if (Bits(Taken) >= Things.Length || Dives >= LastDive) { Done = true; State = DiveState.Gone; } }
        /// Next thing not yet taken, or -1.
        public int Next { get { for (int i = 0; i < Things.Length; i++) if ((Taken >> i & 1) == 0) return i; return -1; } }
        public float BreathFor(IFindVisitor v) => SeaTuning.Breath * v.Vigour;
        float Choked => Ship == Ship.Chairs ? 0.75f : 1f;
        public float SpeedIn(IFindVisitor v) => 1.5f * v.Vigour * Choked;
        public float SpeedOut(IFindVisitor v) => (v.Has("rope") ? 2.1f : Mathf.Lerp(1.4f, 0.7f, Silt)) * v.Vigour * Choked;
        public float FeelTime(IFindVisitor v) => (Lit(v) ? 2.2f : v.Dark ? 6.5f : Ship == Ship.Widow ? 3.2f : 4.2f) * (1f + 0.5f * Silt);

        public override void Step(float dt, IFindVisitor v, in FindHands h)
        {
            if (State == DiveState.Gone || State == DiveState.Drowned) return;
            if (State == DiveState.Surface)
            {
                Silt = Mathf.Max(0f, Silt - 0.05f * dt);
                if (h.Swim > 0.1f && Off(v) < 16f) { State = DiveState.Swimming; Air = BreathFor(v); In = 0f; airUsed = false; v.Soak(); v.Cue("dive"); }
                return;
            }
            Air -= dt; v.Splash(0.006f * dt);
            if (Mathf.Abs(h.Swim) > 0.1f) { State = DiveState.Swimming; feel = 0f; In += (h.Swim > 0f ? SpeedIn(v) : -SpeedOut(v)) * dt; }
            else if (h.Work)
            {
                State = DiveState.Feeling; int near = -1;
                for (int i = 0; i < Things.Length; i++) if ((Taken >> i & 1) == 0 && Mathf.Abs(Things[i].At - In) < 1.2f) near = i;
                feel += dt; Silt = Mathf.Min(1f, Silt + 0.09f * dt);
                if (near >= 0 && feel >= FeelTime(v)) { feel = 0f; Taken |= 1 << near; v.Gain(Things[near].Loot); v.Cue("wreck_hand_closes"); }
            }
            In = Mathf.Min(In, Length);
            if (!airUsed && KnowsAir(v) && Mathf.Abs(In - AirAt) < 0.8f && Air < 0.6f * BreathFor(v)) { airUsed = true; Air = Mathf.Min(BreathFor(v), Air + 12f); v.Cue("air_pocket"); }
            if (In <= 0f) { Surface(v); return; }
            if (Air > -SeaTuning.Blackout) return;
            // Out of air. Somebody on the end of the rope hauls the captain out; alone, the rope itself is just enough.
            if (v.Has("rope")) { v.Hurt(v.Crew > 0 ? 1f : 1.7f, "the wreck"); v.Cue("hauled_out"); Surface(v); }
            else if (In < 2f) { v.Hurt(1.5f, "the wreck"); Surface(v); }
            else { State = DiveState.Drowned; v.Drown("a dive"); }
        }

        void Surface(IFindVisitor v) { State = DiveState.Surface; In = 0f; Dives++; feel = 0f; v.Cue("surface"); Check(); if (Done) v.Cue("wreck_goes"); }
    }

    // ------------------------------------------------------------------------------------------------ Doc's door, and the rockfall

    public enum JamState { Shut, KegPlaced, FuseLit, Open }

    /// <summary>
    /// The surgery door on the Saint Orla, nailed from the inside; and the rockfall in the sea cave. Hammer: hit on the beat.
    /// Oar: heave and hold. Shoulder: quick to start, slow and sore. Keg: place it, light it, get clear, and lose whatever was glass.
    /// It stays as you leave it.
    /// </summary>
    public sealed class JamSite : FindSite
    {
        public JamState State { get; private set; }
        public float Held { get; private set; }           // what is still holding it, 0 = open
        public float Fuse { get; private set; }
        public float Beat { get; private set; }           // 0..1, hit near 1
        public readonly Loot[] Inside; readonly float full; float wait, heave; int blows; bool blown, clear;
        public const float FuseTime = 5f, BeatTime = 0.75f;

        public JamSite(Find f, int memory, bool rock = false) : base(f)
        {
            full = rock ? 170f : 140f;
            Held = full * (1f - (memory & 0x7f) / 127f); blown = (memory & 0x80) != 0;
            // Doc's surgery as he left it forty years ago; or the old hands' store behind the rocks. The breakable thing is last.
            Inside = rock ? new[] { new Loot("left:cave"), new Loot("left:cave"), new Loot("board", 3), new Loot("oil", 3), new Loot("drink", 6) }
                : new[] { new Loot("cap"), new Loot("oilskin"), new Loot("food", 3), new Loot("oil", 3), new Loot("leeches") };
            if (Held <= 0f) { State = JamState.Open; Done = true; }
        }
        /// Kept as seven bits, rounded so a shut door never reloads as an open one.
        public override int Memory => (Held <= 0f ? 127 : Mathf.Clamp(Mathf.FloorToInt((1f - Held / full) * 127f), 0, 126)) | (blown ? 0x80 : 0);
        public override bool Busy => State == JamState.KegPlaced || State == JamState.FuseLit;
        public override string StateName => State.ToString();

        public override void Step(float dt, IFindVisitor v, in FindHands h)
        {
            wait -= dt; Beat = (Beat + dt / BeatTime) % 1f;
            switch (State)
            {
                case JamState.Shut:
                    if (h.Way == Way.Keg && h.Work && v.Has("keg")) { heave += dt; if (heave > 3f) { v.Spend("keg"); State = JamState.KegPlaced; v.Cue("keg_set"); } }
                    else if (h.Way == Way.Hammer && h.Strike && v.Has("hammer") && wait <= 0f) { bool on = Beat > 0.72f || Beat < 0.1f; wait = 0.4f; v.Cue(on ? "nail_gives" : "nail_slips"); Hit(v, on ? 11f : 4f); }
                    else if (h.Way == Way.Lever && h.Work && v.Has("oar")) { heave += dt; if (heave > 1.4f) { heave = 0f; v.Cue("wood_creak"); Hit(v, 7f * v.Vigour); } }
                    else if (h.Way == Way.Force && h.Strike && wait <= 0f) { wait = 1f; if (++blows % 7 == 0) v.Hurt(0.35f, "a door"); v.Cue("shoulder_door"); Hit(v, 5f * v.Vigour); }
                    break;
                case JamState.KegPlaced: if (h.Strike) { State = JamState.FuseLit; Fuse = FuseTime; v.Cue("fuse"); } break;
                case JamState.FuseLit:
                    Fuse -= dt; clear = h.StandClear;
                    if (Fuse <= 0f) { blown = true; if (!clear) v.Hurt(2.5f, "the keg"); v.Cue("keg_blast"); v.Splash(0.4f); Hit(v, full); }
                    break;
            }
        }

        void Hit(IFindVisitor v, float by)
        {
            Held -= by; if (Held > 0f) return;
            Held = 0f; State = JamState.Open; Done = true; v.Cue("door_opens");
            for (int i = 0; i < Inside.Length - (blown ? 1 : 0); i++) v.Gain(Inside[i]);
        }
    }

    // ------------------------------------------------------------------------------------------------ the whale

    public enum WhaleState { Resting, Rolling, Free, Towing, Gone }

    /// <summary>
    /// A living whale wound three times in a whaler's line, held up by his casks. The captain climbs on and works the line off her.
    /// She breathes out, long and slow: cut then. Cut while she holds her breath and she flinches; flinch too often and she rolls.
    /// Tie on first and she tows the raft towards land. Take the casks instead and nothing holds her up.
    /// If she is freed she does not forget: see Voyage.
    /// </summary>
    public sealed class WhaleSite : FindSite
    {
        public WhaleState State { get; private set; }
        public int Turns { get; private set; } = 3;       // of line still on her
        public int Casks { get; private set; } = 3;
        public bool TiedOn { get; private set; }
        public bool Freed { get; private set; }
        public float Flinch { get; private set; }
        float breath, cut, timer, reach;
        public const float BreathTime = 7f, OutTime = 3.4f, TowTime = 95f, TowSpeed = 3.4f;
        /// She is breathing out and at ease.
        public bool Easy => breath < OutTime;
        public WhaleSite(Find f, int memory) : base(f)
        {
            if (memory != 0) { Turns = memory & 3; Casks = memory >> 2 & 3; Freed = (memory & 32) != 0; }
            if (Turns == 0 || Casks == 0) { State = WhaleState.Gone; Done = true; }
        }
        public override int Memory => 16 | Turns | Casks << 2 | (Freed ? 32 : 0);
        public override bool Busy => State == WhaleState.Towing;
        public override string StateName => State.ToString();

        public override void Step(float dt, IFindVisitor v, in FindHands h)
        {
            if (Done) return;
            float was = breath; breath = (breath + dt) % BreathTime; if (breath < was) v.Cue("whale_blow");
            bool near = Off(v) < 13f; timer -= dt; Flinch = Mathf.Max(0f, Flinch - 0.03f * dt);
            switch (State)
            {
                case WhaleState.Resting:
                    if (!near) return;
                    v.Splash(0.004f * dt);
                    if (h.Way == Way.Rope && h.Work && v.Has("rope") && !TiedOn) { reach += dt; if (reach > 2.5f) { reach = 0f; TiedOn = true; v.Cue("tied"); } }
                    else if (h.Way == Way.Reach && h.Work && Casks > 0)
                    {
                        reach += dt; if (reach < 3f) return;
                        reach = 0f; Casks--; v.Gain(Casks == 2 ? new Loot("drink", 4) : Casks == 1 ? new Loot("saltpork") : new Loot("oil", 3));
                        if (Casks == 0) { State = WhaleState.Gone; Done = true; v.Cue("whale_goes_under"); }
                    }
                    else if (h.Strike)
                    {
                        cut += v.Has("cutlass") || v.Has("saw") ? 0.34f : v.Has("hammer") ? 0.2f : 0.15f;
                        if (!Easy) { Flinch += 0.3f; v.Cue("whale_flinch"); }
                        if (Flinch >= 1f) { Flinch = 0.3f; State = WhaleState.Rolling; timer = 4f; v.Soak(); v.Splash(0.35f); v.Hurt(0.3f, "the whale"); v.Cue("whale_rolls"); }
                        else if (cut >= 1f)
                        {
                            cut = 0f; Turns--; v.Cue("line_parts");
                            if (Turns == 0) { Freed = true; State = TiedOn ? WhaleState.Towing : WhaleState.Free; timer = TiedOn ? TowTime : 25f; v.Cue(TiedOn ? "whale_tows" : "whale_free"); }
                        }
                    }
                    break;
                case WhaleState.Rolling: if (timer <= 0f) State = WhaleState.Resting; break;
                case WhaleState.Free: // the casks float off; there is time to reach one or two
                    if (h.Way == Way.Reach && h.Work && Casks > 0 && near) { reach += dt; if (reach > 3f) { reach = 0f; Casks--; v.Gain(Casks == 2 ? new Loot("drink", 4) : Casks == 1 ? new Loot("saltpork") : new Loot("oil", 3)); } }
                    if (timer <= 0f || Casks == 0) { State = WhaleState.Gone; Done = true; }
                    break;
                case WhaleState.Towing: if (timer <= 0f || h.Strike) { State = WhaleState.Gone; Done = true; v.Cue("tow_ends"); } break;
            }
        }
    }

    // ------------------------------------------------------------------------------------------------ the other raft

    public enum GhostState { Adrift, Alongside, Aboard, Fading, Gone }

    /// <summary>
    /// A raft with nobody on it, laid out exactly as yours was when you got off the ship. It has the one thing you wish you had taken.
    /// Look closely: three things on it are wrong. It is gone when the sky lightens, with you on it if you stay.
    /// </summary>
    public sealed class OtherRaftSite : FindSite
    {
        public GhostState State { get; private set; }
        public int Looked { get; private set; }     // bit each: the tally on the mast, your own hat, the fourth place laid
        public bool Took { get; private set; }
        float time, look, fade; bool aboard;
        public OtherRaftSite(Find f, int memory) : base(f) { Looked = memory & 7; Took = (memory & 8) != 0; }
        public override int Memory => Looked | (Took ? 8 : 0);
        public override string StateName => State.ToString();
        public override bool Busy => State == GhostState.Aboard || State == GhostState.Fading;
        /// Metres between the two rafts as the swell works them, when not tied.
        public float GapNow => 1.4f + 1.1f * Mathf.Sin(time * 2f * Mathf.PI / 6f);

        public override void Step(float dt, IFindVisitor v, in FindHands h)
        {
            time += dt;
            bool near = Off(v) < 7f;
            if (!v.Dark && State < GhostState.Fading) { aboard = State == GhostState.Aboard; fade = aboard ? 8f : 3f; State = GhostState.Fading; v.Cue("ghost_lantern_out"); }
            switch (State)
            {
                case GhostState.Adrift: if (near) State = GhostState.Alongside; break;
                case GhostState.Alongside:
                    if (!near) State = GhostState.Adrift;
                    else if (h.Way == Way.Rope && v.Has("rope") && h.Work) { look += dt; if (look > 2f) { look = 0f; State = GhostState.Aboard; v.Cue("tied"); } }
                    else if (h.Way == Way.Jump && h.Strike) { look = 0f; if (GapNow < 1.3f) State = GhostState.Aboard; else { v.Soak(); v.Splash(0.25f); v.Cue("splash_big"); } }
                    if (Took && Looked == 7) Done = true;
                    break;
                case GhostState.Aboard:
                    if (h.Swim < -0.1f) { State = GhostState.Alongside; break; }
                    if (h.Work) look += dt; else look = 0f;
                    if (look <= 3f) break;
                    look = 0f;
                    if (h.Pick >= 0 && h.Pick < 3) { if ((Looked >> h.Pick & 1) == 0) { Looked |= 1 << h.Pick; v.Cue("ghost_look_" + h.Pick); } }
                    else if (!Took) { Took = true; v.Gain(new Loot("left:ghost")); }
                    break;
                case GhostState.Fading:
                    fade -= dt;
                    if (h.Swim < -0.1f) aboard = false;                       // stepped back in time
                    if (fade > 0f) break;
                    if (aboard) { v.Soak(); v.Splash(0.3f); }
                    State = GhostState.Gone; Done = true;
                    break;
            }
        }
    }

    // ------------------------------------------------------------------------------------------------ the fog

    public enum FogState { Outside, Lost, Answered, Heart }

    /// <summary>
    /// Fog with a bell somewhere in it. Without the Drowned Bell the sound comes from the wrong side and the water turns you round;
    /// you come out where you did not mean to. Ring your own and the other answers truly for ten seconds.
    /// </summary>
    public sealed class FogSite : FindSite
    {
        public FogState State { get; private set; }
        /// Where the bell seems to be, as a heading; NaN until it has tolled.
        public float Heard { get; private set; } = float.NaN;
        public float Twist { get; private set; }      // degrees per second the water turns the raft
        public Vector2 Push { get; private set; }     // m/s
        public bool Passed { get; private set; }
        public bool HeartFound { get; private set; }
        float toll, clear, inside;
        public FogSite(Find f, int memory) : base(f) { Passed = (memory & 1) != 0; HeartFound = (memory & 2) != 0; Done = HeartFound; if (Done) State = FogState.Heart; }
        public override int Memory => (Passed ? 1 : 0) | (HeartFound ? 2 : 0);
        public override string StateName => State.ToString();

        public override void Step(float dt, IFindVisitor v, in FindHands h)
        {
            Twist = 0f; Push = Vector2.zero;
            var to = Find.At - v.RaftAt; float d = to.magnitude, truth = Chart2.Heading(to);
            if (d > Find.Radius) { if (State != FogState.Outside) { Passed = true; v.Cue("out_of_fog"); } State = FogState.Outside; inside = 0f; return; }
            if (State == FogState.Outside) { State = FogState.Lost; toll = 3f; v.Cue("into_fog"); }
            inside += dt; toll -= dt; clear -= dt;
            if (h.Way == Way.Bell && h.Strike && v.Has("bell") && clear <= 0f) { clear = 10f; Heard = truth; State = FogState.Answered; v.Cue("bell_answers"); }
            if (clear > 0f)
            {
                if (d < 12f) { State = FogState.Heart; HeartFound = Done = true; v.Cue("fog_heart"); }
                return;
            }
            if (State == FogState.Answered) State = FogState.Lost;
            if (toll <= 0f) { toll = 9f; Heard = truth + Dice.Range(-60f, 60f); v.Cue("bell_far"); }
            Twist = 5f * Mathf.Sin(inside * 0.4f);
            if (d < 24f) Push = to.normalized * -1.1f;                              // the middle will not have you
        }
    }
}
