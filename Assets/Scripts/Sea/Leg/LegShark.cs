using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// What it is about. Goes on the wire: new ones at the end.
    public enum SharkPhase : byte { None, Fin, Under, Bump, Rush, Hold, Turn, Swimmer, Leaving, Dead }

    /// What it is hit with. A shove sends it off, a wound stays.
    public enum SharkHit : byte { Boot, Thing, Shovel, Oar, Cutlass, Harpoon }

    /// What it has just done, for whoever leads to carry out.
    public enum SharkDid : byte { None, KnockedIn, Took, Cracked, Hauled }

    /// <summary>The shark as everybody sees it. Its marks are its own and outlast the visit.</summary>
    public struct SharkState
    {
        public SharkPhase Phase;
        /// On the chart, and which way it swims. During Bump, Rush and Hold every PC works out the place from its own raft: SharkRules.Coming.
        public Vector2 At; public float Heading;
        /// The side of the raft it comes at: 0 bow, 1 starboard, 2 stern, 3 port.
        public byte Edge;
        /// When its jaws close, on the voyage's clock. Told with the bump, 2.3 s ahead.
        public float BiteAt;
        /// Counts the goes, so that a blow meant for one can't land on the next.
        public byte Go;
        /// Who it is after in the water: 0 nobody, 1 the host or a lone captain, 2 the guest.
        public byte Prey;
        /// 0 .. 3. The third is its last.
        public byte Wounds;
        /// A bit for each scrape. Fresh: the first two bits for the wounds, the rest for the scrapes; what isn't fresh has healed to a scar.
        public byte Scrapes, Fresh;
        /// How far it is hauled in, once dead, 0 .. 1.
        public float Hauled;
        /// What came of the last go, and whom or what it was: the captain for KnockedIn, the thing's number for Took, the side for Cracked. Stays until the next go,
        /// so that no PC can miss it. And how many boards are cracked.
        public SharkDid Did; public byte Whom, Cracks;
        /// Between the bump and the end of the bite.
        public bool Comes => Phase == SharkPhase.Bump || Phase == SharkPhase.Rush || Phase == SharkPhase.Hold;
    }

    /// <summary>What outlasts a crossing: it is always the same shark, until it is killed.</summary>
    public struct SharkLife
    {
        /// Crossings begun, and how many running it has stayed away from.
        public int Crossings, Without;
        public byte Wounds, Scrapes;
        /// Islands still to go before another one comes, and how many there have been before this one.
        public int Gone, Before;
    }

    /// <summary>The numbers, and what every PC works out alike.</summary>
    public static class SharkRules
    {
        // ---- how often. One number each, to change as one likes.
        public const float EachCrossing = 2f / 3f, PushingOff = 1f / 3f;
        public const int GoneFor = 3, VisitsALeg = 2, VisitsWounded = 3, Goes = 2, Deadly = 3, MostScrapes = 6, Meals = 6;
        public const float NotBefore = 40f, NotNearer = 40f, Apart = 240f, ApartWounded = 120f, SwimsTooLong = 40f;

        // ---- one go
        public const float BumpSeconds = 1.5f, RushSeconds = 0.8f, HoldSeconds = 0.4f, Told = BumpSeconds + RushSeconds;
        /// Right at the edge: within reach of being knocked in.
        public const float AtTheEdge = 0.9f;
        const float RushFrom = 13f, Facing = 60f;

        // ---- in the water
        public const float Deep = 1.6f, Chase = 5.5f, FirstFrom = 20f, Soonest = 5f, Jaws = 1.1f, GivesUp = 25f;

        // ---- dead
        public const float Floats = 60f, HaulAlone = 6f, HaulTogether = 2f;

        public static bool Wounds(SharkHit h) => h >= SharkHit.Cutlass;
        /// How far from the edge it still reaches; how long before the jaws close it counts; and how soon one can swing again, after a miss.
        public static float Reach(SharkHit h) => h == SharkHit.Harpoon ? 1.6f : h == SharkHit.Oar ? 1.3f : h == SharkHit.Shovel ? 1.1f : 0.9f;
        public static float Moment(SharkHit h) => h == SharkHit.Oar ? 0.8f : h == SharkHit.Shovel ? 0.7f : h >= SharkHit.Cutlass ? 0.6f : h == SharkHit.Thing ? 0.45f : 0.35f;
        /// Each blow struck too early in a go leaves less of the moment for the next: it has seen them coming. Hammering away doesn't help.
        public const float Shies = 0.4f;
        /// With the harpoon there is one try in a go.
        public static float Moment(SharkHit h, int early) => early > 0 && h == SharkHit.Harpoon ? -1f : Moment(h) * Mathf.Pow(Shies, early);
        public static float Again(SharkHit h) => h == SharkHit.Harpoon ? 1.8f : h == SharkHit.Cutlass ? 0.35f : 0.5f;

        public static SharkHit With(string id) => id == null ? SharkHit.Boot : id == "harpoon" ? SharkHit.Harpoon : id == "cutlass" ? SharkHit.Cutlass : id == "oar" ? SharkHit.Oar : id == "shovel" ? SharkHit.Shovel : SharkHit.Thing;

        /// Outwards from the middle of the raft, x to starboard and y to the bow.
        public static Vector2 Out(int edge) => edge == 0 ? new Vector2(0f, 1f) : edge == 1 ? new Vector2(1f, 0f) : edge == 2 ? new Vector2(0f, -1f) : new Vector2(-1f, 0f);
        static float Half(int edge) => ((edge & 1) == 0 ? ShipLayout.RaftSize.y : ShipLayout.RaftSize.x) * 0.5f;
        /// How far somebody on the raft is from that side of it.
        public static float FromEdge(Vector2 onRaft, int edge) => Half(edge) - Chart2.Dot(onRaft, Out(edge));

        /// Where its nose is, seen from the raft, this long before the jaws close.
        public static Vector2 Coming(int edge, float before) => Out(edge) * (Half(edge) + RushFrom * Mathf.Clamp01(before / RushSeconds));

        /// Where it is and what it is about between the bump and the bite, reckoned from this PC's own raft and clock.
        public static void Place(ref SharkState s, float time, Vector2 raft, float heading)
        {
            float before = s.BiteAt - time; var at = Coming(s.Edge, before); var d = Chart2.Dir(heading);
            s.At = raft + d * at.y + new Vector2(d.y, -d.x) * at.x; s.Heading = heading + s.Edge * 90f + 180f; s.Heading -= 360f * (float)System.Math.Floor(s.Heading / 360f); s.Phase = before > RushSeconds ? SharkPhase.Bump : before > 0f ? SharkPhase.Rush : SharkPhase.Hold;
        }

        /// A blow and the go it was meant for, in the one byte of an ask.
        public static byte Blow(SharkHit with, int go) => (byte)((int)with | (go & 31) << 3);
        public static SharkHit BlowWith(byte b) => (SharkHit)Mathf.Min(b & 7, (int)SharkHit.Harpoon);
        public static int BlowGo(byte b) => b >> 3;

        /// Does a blow land? Judged on the PC of whoever strikes. before: seconds until the jaws close, as that PC sees it. looks: which way they face, seen from the raft.
        /// early: how often this captain has struck too soon in this go.
        public static bool Lands(SharkHit with, in SharkState s, float before, Vector2 onRaft, Vector2 looks, int early = 0)
        {
            if (!s.Comes || before > Moment(with, early) || before < 0f) return false;
            if (FromEdge(onRaft, s.Edge) > Reach(with)) return false;
            return looks.sqrMagnitude < 1e-4f || Mathf.Abs(Chart2.Turn(Chart2.Heading(looks), s.Edge * 90f)) <= Facing;
        }

        /// And while it is after somebody in the water and comes past: as far as the arm and the thing in it go. Both places on the chart.
        public static bool Passes(SharkHit with, in SharkState s, Vector2 striker) => s.Phase == SharkPhase.Swimmer && (s.At - striker).magnitude <= Reach(with) + 1.2f;

        /// Has it got them? Judged on the swimmer's PC, which says so once for each Go and no more.
        public static bool Bites(in SharkState s, int who, Vector2 swimmer) => s.Phase == SharkPhase.Swimmer && s.Prey == who + 1 && (s.At - swimmer).magnitude <= Jaws;
    }

    /// One captain, as far as it cares.
    public struct SharkCaptain
    {
        public bool Here, Aboard;
        /// In water deeper than SharkRules.Deep.
        public bool Swims;
        /// On the chart, and seen from the raft.
        public Vector2 At, OnRaft;
        /// Hauling at it.
        public bool Hauls;
    }

    /// Something on the raft it could drag off. Kept: the oar, the Bell and the last of the food and water.
    public struct SharkLoot { public int Number; public Vector2 OnRaft; public bool Kept; }

    /// <summary>
    /// Its mind, for whoever leads. A visit: a fin that comes closer, then nothing, a bump that tells which side, the rush, the bite. It goes by
    /// when it has had two goes, has been beaten off or has nobody to come for, and as long as it lives it comes back another time.
    /// </summary>
    public sealed class LegShark
    {
        public SharkState State; public SharkLife Life;
        /// What it leaves for others to do, until taken with Did.
        SharkDid did; int whom;
        /// Boards it has cracked. Only to look at.
        public int Cracks { get; private set; }
        public int Visits { get; private set; }

        readonly SharkCaptain[] c = new SharkCaptain[2]; readonly List<SharkLoot> loot = new List<SharkLoot>();
        Rng r; float now, left, next = float.PositiveInfinity, since, round, side, spin, radius, soaked, empty = Hop; const float Hop = 1.2f; int goes, beaten, missed, first; bool struck, cut, wide, pushed;

        /// life: what it brought along. met: this player has made a crossing before.
        public LegShark(uint seed, SharkLife life)
        {
            r = new Rng(Hash.Mix(seed, 0x5A4Bu)); Life = life; State.Wounds = life.Wounds; State.Scrapes = life.Scrapes; since = -SharkRules.Apart;
            bool comes = life.Gone <= 0 && life.Crossings > 0 && (life.Without > 0 || r.Chance(SharkRules.EachCrossing)); float when = r.Range(0f, 6f);
            if (comes) next = SharkRules.NotBefore + when;
            Life.Crossings++; Life.Without = comes ? 0 : life.Without + 1; if (life.Gone > 0) Life.Gone--;
        }

        public ref SharkCaptain Captain(int who) => ref c[who];
        /// What is on the raft now. Fill it anew before each Step.
        public List<SharkLoot> Loot => loot;

        /// Something it did. who: the captain for KnockedIn, the thing's number for Took, the meals for Hauled.
        public SharkDid Did(out int who) { var d = did; who = whom; did = SharkDid.None; return d; }

        bool Living => State.Phase != SharkPhase.Dead;
        bool About => State.Phase != SharkPhase.None && Living;
        int Most => State.Wounds > 0 ? SharkRules.VisitsWounded : SharkRules.VisitsALeg;
        bool Due => Life.Gone <= 0 && Living && Visits < Most && now - since > (State.Wounds > 0 ? SharkRules.ApartWounded : SharkRules.Apart);

        /// They push off again after having been ashore. Wounded, it has been waiting.
        public void PushedOff() { if (Life.Crossings > 1 && !pushed && Due && (State.Wounds > 0 || r.Chance(SharkRules.PushingOff))) { pushed = true; next = now + r.Range(3f, 12f); } }

        /// time: the voyage's clock. beach: metres to the nearest sand.
        public void Step(float time, float dt, Vector2 raft, float heading, bool aground, float beach)
        {
            now = time; if (dt <= 0f) return;
            // A jump on the boards doesn't leave the raft empty, nor does a wave that lifts somebody for a moment make them dry.
            empty = c[0].Here && c[0].Aboard || c[1].Here && c[1].Aboard ? 0f : empty + dt; bool manned = empty < Hop; int prey = Swimmer();
            soaked = prey >= 0 ? soaked + dt : Mathf.Max(0f, soaked - 4f * dt);
            if (State.Phase == SharkPhase.None)
            {
                bool called = soaked > SharkRules.SwimsTooLong && Life.Crossings > 1;
                if (!Due) { if (now > next) next = float.PositiveInfinity; return; }
                if (!called && (now < next || !manned || aground)) return;
                // Too near the sand by the time it would come: another time. Pushing off, it waits until they are far enough out.
                if (!called && beach < SharkRules.NotNearer) { if (!pushed) next = float.PositiveInfinity; return; }
                Begin(raft, prey >= 0 && called ? c[prey].At : raft); if (called) After(prey);
                return;
            }
            if (!Living) { Float(raft, heading, dt); return; }
            left -= dt;
            if (State.Phase != SharkPhase.Swimmer && State.Phase != SharkPhase.Leaving)
            {
                bool mid = State.Comes;
                if (aground || !manned && prey < 0) { Leave(); return; }
                if (prey >= 0 && !mid) { After(prey); return; }
            }
            switch (State.Phase)
            {
                case SharkPhase.Fin:
                {
                    // Round and round, a little closer each time.
                    radius = Mathf.MoveTowards(radius, 6.5f, dt * 1.7f); spin += side * dt * Mathf.Min(70f, 3.4f / radius * 57.3f); To(raft + Chart2.Dir(spin) * radius, dt, 9f);
                    if (left <= 0f) { State.Phase = SharkPhase.Under; left = r.Range(3f, 5f); }
                    break;
                }
                case SharkPhase.Under:
                    To(raft + Chart2.Dir(spin + 180f) * (radius * (1f - 2f * Mathf.Clamp01(left / 4f))), dt, 7f); // beneath the boards, and out on the other side
                    if (left <= 0f) { if (beach < SharkRules.NotNearer * 0.5f) Leave(); else Bump(); }
                    break;
                case SharkPhase.Bump: case SharkPhase.Rush: case SharkPhase.Hold:
                {
                    SharkRules.Place(ref State, now, raft, heading);
                    if (State.BiteAt - now <= -SharkRules.HoldSeconds) { missed++; Bite(); Next(false); }
                    break;
                }
                case SharkPhase.Turn:
                    To(raft + Chart2.Dir(spin) * 14f, dt, 6f); if (left <= 0f) { if (beach < SharkRules.NotNearer * 0.5f) Leave(); else Bump(); }
                    break;
                case SharkPhase.Swimmer: Hunt(prey, manned, aground, dt); break;
                case SharkPhase.Leaving: To(State.At + Chart2.Dir(State.Heading) * 9f, dt, 6f); if (left <= 0f) { State.Phase = SharkPhase.None; State.Fresh = 0; since = now; } break;
            }
        }

        int Swimmer()
        {
            bool a = c[0].Here && c[0].Swims, b = c[1].Here && c[1].Swims; if (!a || !b) return a ? 0 : b ? 1 : -1;
            return State.Prey > 0 ? State.Prey - 1 : (c[0].At - State.At).sqrMagnitude <= (c[1].At - State.At).sqrMagnitude ? 0 : 1;
        }

        void To(Vector2 to, float dt, float speed)
        {
            var by = to - State.At; float far = by.magnitude; if (far < 1e-3f) return;
            State.Heading = Chart2.Heading(by); State.At += by * Mathf.Min(1f, speed * dt / far);
        }

        void Begin(Vector2 raft, Vector2 about)
        {
            Visits++; next = float.PositiveInfinity; pushed = false; goes = beaten = missed = 0; Life.Without = 0; State.Fresh = 0; State.Prey = 0;
            side = r.Sign; spin = r.Range(0f, 360f); radius = 25f; State.At = about + Chart2.Dir(spin) * 27f; State.Phase = SharkPhase.Fin; left = r.Range(8f, 12f);
        }

        void Bump()
        {
            // With two captains the second go comes at the other side, so that each has one to hold.
            bool two = c[0].Here && c[0].Aboard && c[1].Here && c[1].Aboard; State.Edge = (byte)(goes == 0 || !two ? r.Range(0, 4) : first + 2 & 3); if (goes == 0) first = State.Edge;
            goes++; State.Go++; State.Did = SharkDid.None; struck = cut = false; State.Phase = SharkPhase.Bump; State.BiteAt = now + SharkRules.Told;
        }

        /// A blow that landed, on the striker's own word. True: it counts, once in a go.
        public bool Struck(SharkHit with, int go)
        {
            if ((go & 31) != (State.Go & 31)) return false; bool swims = State.Phase == SharkPhase.Swimmer, wounds = SharkRules.Wounds(with), here = swims || State.Comes;
            // A friend's oar in the same moment doesn't take the wound from whoever has the blade.
            if (here ? struck : !(struck && !cut && wounds && Living && now < State.BiteAt + SharkRules.HoldSeconds)) return false;
            if (!struck) beaten++; struck = true;
            if (wounds)
            {
                cut = true;
                State.Fresh |= (byte)(1 << State.Wounds); State.Wounds++; Life.Wounds = State.Wounds;
                if (State.Wounds >= SharkRules.Deadly) { State.Phase = SharkPhase.Dead; State.Prey = 0; State.Hauled = 0f; left = SharkRules.Floats; Life = new SharkLife { Crossings = Life.Crossings, Gone = SharkRules.GoneFor, Before = Life.Before + 1 }; return true; }
                if (swims || r.Chance(0.75f)) Leave(); else Next(true);
                return true;
            }
            int bare = 0; for (int i = 0; i < SharkRules.MostScrapes; i++) if ((State.Scrapes >> i & 1) == 0) bare++;
            if (bare > 0) { int pick = r.Range(0, bare); for (int i = 0; i < SharkRules.MostScrapes; i++) if ((State.Scrapes >> i & 1) == 0 && pick-- == 0) { State.Scrapes |= (byte)(1 << i); State.Fresh |= (byte)(1 << i + 2); break; } Life.Scrapes = State.Scrapes; }
            if (swims || r.Chance(0.5f)) Leave(); else Next(true);
            return true;
        }

        void Next(bool thrown)
        {
            if (goes >= SharkRules.Goes || beaten >= 2 || missed >= 2) { Leave(); return; }
            bool two = c[0].Here && c[0].Aboard && c[1].Here && c[1].Aboard;
            State.Phase = SharkPhase.Turn; spin = State.Heading + 180f + r.Range(-50f, 50f); left = two ? 3f : r.Range(5f, 7f);
        }

        void Leave() { State.Phase = SharkPhase.Leaving; State.Prey = 0; State.Heading += r.Range(120f, 240f); left = 4f; }

        /// Nobody struck it: somebody goes in, or something is dragged off, or a board cracks.
        void Bite()
        {
            int near = -1; float best = SharkRules.AtTheEdge;
            for (int i = 0; i < 2; i++) { if (!c[i].Here || !c[i].Aboard) continue; float d = SharkRules.FromEdge(c[i].OnRaft, State.Edge); if (d <= best) { best = d; near = i; } }
            if (near >= 0) { Tell(SharkDid.KnockedIn, near); return; }
            int take = -1; float edge = 1.3f; foreach (var l in loot) { if (l.Kept) continue; float d = SharkRules.FromEdge(l.OnRaft, State.Edge); if (d < edge) { edge = d; take = l.Number; } }
            if (take >= 0) { Tell(SharkDid.Took, take); return; }
            if (Cracks < 3) { State.Cracks = (byte)++Cracks; Tell(SharkDid.Cracked, State.Edge); }
        }
        void Tell(SharkDid d, int who) { did = State.Did = d; whom = who; State.Whom = (byte)who; }

        void After(int who) { State.Phase = SharkPhase.Swimmer; State.Prey = (byte)(who + 1); State.Go++; State.Did = SharkDid.None; struck = cut = false; State.BiteAt = 0f; round = now; left = SharkRules.GivesUp; wide = (State.At - c[who].At).magnitude < SharkRules.FirstFrom; }

        void Hunt(int prey, bool manned, bool aground, float dt)
        {
            if (prey != State.Prey - 1 || left <= 0f)
            {
                // Out of the water again, or it has had enough. The raft may still be worth a go.
                State.Prey = 0; if (prey >= 0 && left > 0f) { After(prey); return; }
                if (left <= 0f || !manned || aground || goes >= SharkRules.Goes || missed >= 2) Leave(); else { State.Phase = SharkPhase.Turn; spin = State.Heading; this.left = 5f; }
                return;
            }
            var p = c[prey].At; var off = State.At - p; float far = off.magnitude;
            // It never comes from close by: first out, and then round.
            if (wide) { To(p + (far > 0.1f ? off / far : Chart2.Dir(spin)) * (SharkRules.FirstFrom + 2f), dt, 9f); if (far >= SharkRules.FirstFrom) wide = false; return; }
            float speed = SharkRules.Chase, spare = SharkRules.Soonest - (now - round); if (spare > 0f && far > 1f) speed = Mathf.Min(speed, (far - 1f) / spare);
            To(p, dt, speed);
        }

        /// The swimmer's word that it has them. One bite, and it goes.
        public bool Bitten(int who) { if (State.Phase != SharkPhase.Swimmer || State.Prey != who + 1 || (State.At - c[who].At).magnitude > 6f) return false; Leave(); return true; }

        /// Dead: it lies beside the raft for a while, for whoever wants the meat.
        void Float(Vector2 raft, float heading, float dt)
        {
            var d = Chart2.Dir(heading); var by = raft + new Vector2(d.y, -d.x) * (ShipLayout.RaftSize.x * 0.5f + 1.6f); State.At += (by - State.At) * (1f - Mathf.Exp(-0.6f * dt));
            bool a = c[0].Here && c[0].Hauls, b = c[1].Here && c[1].Hauls;
            if (a || b) { State.Hauled += dt / (a && b ? SharkRules.HaulTogether : SharkRules.HaulAlone); left = Mathf.Max(left, 5f); } else left -= dt;
            bool got = State.Hauled >= 1f; if (!got && left > 0f) return;
            // Sunk or eaten. The next one, if there is one, has no marks.
            byte go = State.Go; State = default; State.Go = go; State.Cracks = (byte)Cracks; since = now; if (got) Tell(SharkDid.Hauled, SharkRules.Meals);
        }
    }
}
