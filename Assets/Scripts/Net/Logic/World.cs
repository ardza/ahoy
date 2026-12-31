using System;
using UnityEngine;

namespace Ahoy.Net
{
    /// Lashed: tied down. Loose: lying, sliding or floating, moved by the host. Held: in Who's hands or pockets.
    /// Flying: thrown and still in the air, moved by Who. Aboard: on the raft, in the order they came. Sunk: gone.
    public enum Place : byte { Lashed, Loose, Held, Flying, Aboard, Sunk }

    public enum Stage : byte { Lobby, Prelude, Scramble, Leap, Haul, Sea }

    /// Watching: came in after the run began, and plays from the next one. Playing, at sea: on the voyage.
    public enum Fate : byte { Absent, Watching, Playing, Aboard, Swam, Lost }

    public enum MatePhase : byte { Waiting, Going, Aboard, Lost }

    /// <summary>One item, as far as the two PCs must agree on it.</summary>
    public struct Thing
    {
        public const byte Nobody = 15;

        public Place Place;
        /// 0 the host, 1 the guest, or Nobody.
        public byte Who;
        /// Counts up as things come aboard. The raft packs them in this order, so both rafts look the same.
        public byte Order;
        /// Goes up on every change, so that word of where it was before can't be mistaken for where it is now.
        public byte Turn;
        /// Where it was, and how it was moving, when it last changed. Only while Lashed, Loose or Flying.
        public Vector3 Pos, Vel; public Quaternion Rot;

        public static Thing At(Vector3 pos, Quaternion rot, bool lashed) => new Thing { Place = lashed ? Place.Lashed : Place.Loose, Who = Nobody, Pos = pos, Rot = rot };

        internal void Set(Place place, byte who) { Place = place; Who = who; Turn++; }

        internal void Write(Writer w)
        {
            w.Byte((byte)((int)Place | Who << 4)); w.Byte(Turn);
            if (Place == Place.Aboard) w.Byte(Order);
            if (Place == Place.Lashed || Place == Place.Loose || Place == Place.Flying) { w.Far(Pos); w.Rot(Rot); }
            if (Place == Place.Loose || Place == Place.Flying) w.Vel(Vel);
        }

        internal int Bytes => 2 + (Place == Place.Aboard ? 1 : Place == Place.Lashed ? 13 : Place == Place.Loose || Place == Place.Flying ? 19 : 0);

        internal static Thing Read(Reader r)
        {
            byte b = r.Byte(); int place = b & 15, who = b >> 4;
            var t = new Thing { Place = (Place)place, Who = (byte)who, Rot = new Quaternion(0f, 0f, 0f, 1f) };
            bool owned = t.Place == Place.Held || t.Place == Place.Flying;
            if (place > (int)Place.Sunk || (owned ? who > 1 : who != Nobody)) { r.Fail(); return default; }
            t.Turn = r.Byte();
            if (t.Place == Place.Aboard) t.Order = r.Byte();
            if (t.Place == Place.Lashed || t.Place == Place.Loose || t.Place == Place.Flying) { t.Pos = r.Far(); t.Rot = r.Rot(); }
            if (t.Place == Place.Loose || t.Place == Place.Flying) t.Vel = r.Vel();
            return t;
        }
    }

    public struct Mate { public MatePhase Phase; /* who sent them off */ public byte By; }

    public enum OpKind : byte { Untie, Claim, Throw, PutDown, Stow, Land, Sink, SendMate, Finish }

    /// <summary>Something a captain does to the shared world. The host's word on it is final.</summary>
    public struct Op
    {
        public OpKind Kind;
        /// Which item, or which crew member.
        public byte Index;
        public Vector3 Pos, Vel; public Quaternion Rot;
        /// For Finish.
        public Fate Fate;
        internal uint Id;

        internal void Write(Writer w, byte run) { w.Begin(Msg.Op); w.Byte(run); w.UInt(Id); w.Byte((byte)Kind); w.Byte(Index); w.Byte((byte)Fate); w.Far(Pos); w.Vel(Vel); w.Rot(Rot); }
        internal static bool Read(Reader r, out byte run, out Op o)
        {
            o = default; run = r.Byte(); o.Id = r.UInt(); o.Kind = (OpKind)r.Byte((int)OpKind.Finish); o.Index = r.Byte(); o.Fate = (Fate)r.Byte((int)Fate.Lost);
            o.Pos = r.Far(); o.Vel = r.Vel(); o.Rot = r.Rot();
            return r.Done;
        }
    }

    /// <summary>
    /// Everything the two PCs must agree on, and the rules for changing it. The host's copy is the truth. The guest keeps the
    /// last truth it was told, plus what it has done since, worked out by these same rules.
    /// </summary>
    public sealed class World
    {
        /// Things and crew this can hold. All of it fits two messages with room to spare; a bit for each thing has to fit 64.
        public const int MostThings = 63, MostMates = 8;
        /// Crew the raft takes, and what one captain can carry: two hands and three pockets.
        public const int MateSeats = 2, Hands = 5;

        public byte Run;
        public ushort Attempt; public int Seed; public byte Variant;
        public Stage Stage;
        public readonly Fate[] Fates = new Fate[2];
        public readonly Mate[] Mates;
        public readonly Thing[] Things;
        /// One bit for each line of the clock's list of hazards that has happened.
        public uint Hazards;
        /// The raft comes a little way to meet swimmers; the raft has left.
        public bool RaftCloser, RaftAway;
        public byte NextOrder;
        public uint Revision;

        public World(int things, int mates)
        {
            Things = new Thing[Mathf.Clamp(things, 0, MostThings)]; Mates = new Mate[Mathf.Clamp(mates, 0, MostMates)];
            for (int i = 0; i < Things.Length; i++) Things[i] = Thing.At(Vector3.zero, new Quaternion(0f, 0f, 0f, 1f), false);
        }

        public void CopyFrom(World o)
        {
            Run = o.Run; Attempt = o.Attempt; Seed = o.Seed; Variant = o.Variant; Stage = o.Stage; Hazards = o.Hazards;
            RaftCloser = o.RaftCloser; RaftAway = o.RaftAway; NextOrder = o.NextOrder; Revision = o.Revision;
            Array.Copy(o.Fates, Fates, 2); Array.Copy(o.Mates, Mates, Mates.Length); Array.Copy(o.Things, Things, Things.Length);
        }

        // ------------------------------------------------------------------ what it adds up to

        public bool Underway => Stage == Stage.Prelude || Stage == Stage.Scramble || Stage == Stage.Leap;
        /// Things can be picked up, thrown and stowed: on the ship, and again ashore.
        public bool InPlay => Underway || Stage == Stage.Sea;
        public static bool Made(Fate f) => f == Fate.Aboard || f == Fate.Swam;
        public bool AnyoneMade => Made(Fates[0]) || Made(Fates[1]);
        /// Nobody is still at it: time to show the haul.
        public bool AllDone => Fates[0] != Fate.Playing && Fates[1] != Fate.Playing;
        public int Saved { get { int n = 0; foreach (var t in Things) if (t.Place == Place.Aboard) n++; return n; } }
        public int MatesSaved { get { int n = 0; foreach (var m in Mates) if (m.Phase == MatePhase.Aboard) n++; return n; } }
        /// One for each thing and each person, if either captain is there to tell of it.
        public int Score => AnyoneMade ? Saved + MatesSaved : 0;
        /// Four people fit on the raft, so a friend can only come along if no more than two of the crew have.
        public bool RoomForFriend => MatesSaved <= MateSeats;
        public int Carrying(int who) { int n = 0; foreach (var t in Things) if (t.Place == Place.Held && t.Who == who) n++; return n; }

        // ------------------------------------------------------------------ the rules

        /// Does it if it's allowed, and says whether it was. changed: which things are now different, a bit each.
        /// Must depend on nothing but the world and the op: both PCs run it and must get the same answer.
        public bool Apply(byte who, in Op op, ref ulong changed)
        {
            if (!InPlay || who > 1) return false;
            if (op.Kind == OpKind.Finish) return Underway && Finish(who, op, ref changed);
            if (op.Kind == OpKind.SendMate) return Underway && SendMate(who, op.Index);
            if (op.Index >= Things.Length) return false;

            ref var t = ref Things[op.Index];
            bool playing = Fates[who] == Fate.Playing, held = t.Place == Place.Held && t.Who == who, flying = t.Place == Place.Flying && t.Who == who;
            switch (op.Kind)
            {
                case OpKind.Untie:
                    if (!playing) return false;
                    if (t.Place == Place.Loose) return true; // both had a hand on the same knot: no harm done
                    if (t.Place != Place.Lashed) return false;
                    t.Set(Place.Loose, Thing.Nobody); t.Vel = Vector3.zero;
                    break;
                case OpKind.Claim:
                    if (!playing || !Takeable(t) || Carrying(who) >= Hands) return false;
                    t.Set(Place.Held, who);
                    break;
                case OpKind.Throw:
                    if (!held) return false;
                    t.Set(Place.Flying, who); Put(ref t, op);
                    break;
                case OpKind.PutDown:
                    if (!held) return false;
                    t.Set(Place.Loose, Thing.Nobody); Put(ref t, op);
                    break;
                case OpKind.Land:
                    if (!flying) return false;
                    t.Set(Place.Loose, Thing.Nobody); Put(ref t, op);
                    break;
                case OpKind.Stow:
                    if (!held && !flying) return false;
                    Stow(op.Index, ref changed);
                    break;
                case OpKind.Sink:
                    if (!flying) return false;
                    t.Set(Place.Sunk, Thing.Nobody);
                    break;
                default: return false;
            }
            changed |= 1UL << op.Index;
            return true;
        }

        static void Put(ref Thing t, in Op op) { t.Pos = op.Pos; t.Vel = op.Vel; t.Rot = op.Rot; }
        /// There for whoever is first. What the raft carries can be taken off it again, but only once the ship is behind them.
        public bool Takeable(in Thing t) => t.Place == Place.Loose || t.Place == Place.Aboard && Stage == Stage.Sea;

        void Stow(int i, ref ulong changed)
        {
            if (NextOrder == byte.MaxValue) CountAgain(ref changed);
            Things[i].Set(Place.Aboard, Thing.Nobody); Things[i].Order = NextOrder++; changed |= 1UL << i;
        }

        /// On and off the raft all day, the numbers would run out: count what is aboard from nought again, in the same order.
        void CountAgain(ref ulong changed)
        {
            for (NextOrder = 0; ; NextOrder++)
            {
                int next = -1; // no two have the same number, so whatever is still to come has at least this one
                for (int i = 0; i < Things.Length; i++) if (Things[i].Place == Place.Aboard && Things[i].Order >= NextOrder && (next < 0 || Things[i].Order < Things[next].Order)) next = i;
                if (next < 0) return;
                if (Things[next].Order != NextOrder) { Things[next].Order = NextOrder; changed |= 1UL << next; }
            }
        }

        bool Finish(byte who, in Op op, ref ulong changed)
        {
            if (Fates[who] != Fate.Playing || Stage == Stage.Prelude || !Made(op.Fate) && op.Fate != Fate.Lost) return false;
            Fates[who] = op.Fate;
            for (int i = 0; i < Things.Length; i++)
            {
                ref var t = ref Things[i];
                if (t.Place != Place.Held || t.Who != who) continue;
                if (Made(op.Fate)) Stow(i, ref changed); else { t.Set(Place.Loose, Thing.Nobody); t.Pos = op.Pos; t.Vel = Vector3.zero; t.Rot = op.Rot; }
                changed |= 1UL << i;
            }
            return true;
        }

        bool SendMate(byte who, int i)
        {
            if (i >= Mates.Length || Fates[who] != Fate.Playing || Mates[i].Phase != MatePhase.Waiting) return false;
            int taken = 0;
            foreach (var m in Mates) if (m.Phase == MatePhase.Going || m.Phase == MatePhase.Aboard) taken++;
            if (taken >= MateSeats) return false;
            Mates[i] = new Mate { Phase = MatePhase.Going, By = who };
            return true;
        }

        // Only the host's PC may do these.

        internal bool HostStow(int i, ref ulong changed) { ref var t = ref Things[i]; if (!InPlay || t.Place != Place.Loose && t.Place != Place.Flying) return false; Stow(i, ref changed); return true; }
        /// Lies here now, wherever it was, unless somebody has hold of it.
        internal bool HostWash(int i, Vector3 at, Quaternion rot) { ref var t = ref Things[i]; if (Stage != Stage.Sea || t.Place == Place.Held || t.Place == Place.Flying) return false; t.Set(Place.Loose, Thing.Nobody); t.Pos = at; t.Vel = Vector3.zero; t.Rot = Pack.Sound(rot); return true; }
        /// Hauled aboard from wherever it was, sunk or not, unless somebody has hold of it.
        internal bool HostHaul(int i, ref ulong changed) { ref var t = ref Things[i]; if (Stage != Stage.Sea || t.Place == Place.Held || t.Place == Place.Flying || t.Place == Place.Aboard) return false; Stow(i, ref changed); return true; }
        /// Off the raft and out of everyone's reach until it is washed up again.
        internal bool HostSnatch(int i) { ref var t = ref Things[i]; if (Stage != Stage.Sea || t.Place != Place.Aboard) return false; t.Set(Place.Lashed, Thing.Nobody); return true; }
        /// Out of the hands and tied up here, until it is washed up again.
        internal bool HostHang(int i, Vector3 at, Quaternion rot) { ref var t = ref Things[i]; if (Stage != Stage.Sea || t.Place != Place.Held) return false; t.Set(Place.Lashed, Thing.Nobody); t.Pos = at; t.Rot = Pack.Sound(rot); return true; }
        /// Into this captain's hands, out of nowhere: a fish off the hook, or something just made. Not out of anybody's hands, and not off the raft.
        internal bool HostGive(int i, byte who) { ref var t = ref Things[i]; if (Stage != Stage.Sea || who > 1 || Fates[who] != Fate.Playing || t.Place != Place.Sunk && t.Place != Place.Lashed) return false; t.Set(Place.Held, who); return true; }
        /// Used up, straight out of the hands if need be.
        internal bool HostBurn(int i) { ref var t = ref Things[i]; if (Stage != Stage.Sea || t.Place != Place.Held && t.Place != Place.Loose && t.Place != Place.Lashed) return false; t.Set(Place.Sunk, Thing.Nobody); return true; }
        internal bool HostSink(int i) { ref var t = ref Things[i]; if (!InPlay || t.Place != Place.Loose && t.Place != Place.Flying) return false; t.Set(Place.Sunk, Thing.Nobody); return true; }
        internal void HostTake(int i, Vector3 pos, Vector3 vel, Quaternion rot) { ref var t = ref Things[i]; t.Set(Place.Loose, Thing.Nobody); t.Pos = pos; t.Vel = vel; t.Rot = rot; }

        // ------------------------------------------------------------------ on the wire

        /// things: which to include, a bit each. The rest of the world is small and always goes. Gives back the things there was no
        /// room for: those go in a second message, by WriteThings.
        internal ulong Write(Writer w, ulong things)
        {
            w.Byte(Run); w.UInt(Revision); w.UShort(Attempt); w.Int(Seed); w.Byte(Variant); w.Byte((byte)Stage);
            w.Byte((byte)((int)Fates[0] | (int)Fates[1] << 4)); w.UInt(Hazards); w.Byte((byte)((RaftCloser ? 1 : 0) | (RaftAway ? 2 : 0))); w.Byte(NextOrder);
            foreach (var m in Mates) w.Byte((byte)((int)m.Phase | m.By << 4));
            return WriteThings(w, things);
        }

        internal ulong WriteThings(Writer w, ulong things)
        {
            int room = w.Data.Length - w.Length - 8; ulong here = 0;
            for (int i = 0; i < Things.Length; i++) if ((things >> i & 1) != 0) { int b = Things[i].Bytes; if (b > room) break; room -= b; here |= 1UL << i; }
            w.ULong(here);
            for (int i = 0; i < Things.Length; i++) if ((here >> i & 1) != 0) Things[i].Write(w);
            return things & ~here;
        }

        /// Reads over the top of this copy, so read into a spare one and keep it only if the reader says all was well.
        /// Gives back which things it told of.
        internal ulong Read(Reader r)
        {
            Run = r.Byte(); Revision = r.UInt(); Attempt = r.UShort(); Seed = r.Int(); Variant = r.Byte(); Stage = (Stage)r.Byte((int)Stage.Sea);
            int f = r.Byte(); if ((f & 15) > (int)Fate.Lost || f >> 4 > (int)Fate.Lost) { r.Fail(); return 0; }
            Fates[0] = (Fate)(f & 15); Fates[1] = (Fate)(f >> 4);
            Hazards = r.UInt(); int raft = r.Byte(3); RaftCloser = (raft & 1) != 0; RaftAway = (raft & 2) != 0; NextOrder = r.Byte();
            for (int i = 0; i < Mates.Length; i++)
            {
                int m = r.Byte(); if ((m & 15) > (int)MatePhase.Lost || m >> 4 > 1) { r.Fail(); return 0; }
                Mates[i] = new Mate { Phase = (MatePhase)(m & 15), By = (byte)(m >> 4) };
            }
            return ReadThings(r);
        }

        internal ulong ReadThings(Reader r)
        {
            ulong things = r.ULong(); if ((things & ~AllThings) != 0) { r.Fail(); return 0; }
            for (int i = 0; i < Things.Length && r.Ok; i++) if ((things >> i & 1) != 0) Things[i] = Thing.Read(r);
            return things;
        }

        public ulong AllThings => (1UL << Things.Length) - 1; // so MostThings can't be more than 63

        /// The same on both PCs whenever they agree on everything that counts. Exact positions are left out: they are in motion.
        public uint Hash()
        {
            uint h = 2166136261;
            void Add(uint v) { for (int i = 0; i < 4; i++) { h = (h ^ (v & 255)) * 16777619; v >>= 8; } }
            Add(Run | (uint)Attempt << 8 | (uint)Stage << 24); Add((uint)Seed); Add(Variant | (uint)Fates[0] << 8 | (uint)Fates[1] << 12 | (RaftCloser ? 1u : 0u) << 16 | (RaftAway ? 1u : 0u) << 17 | (uint)NextOrder << 24);
            Add(Hazards);
            foreach (var m in Mates) Add((uint)m.Phase | (uint)m.By << 8);
            foreach (var t in Things) Add((uint)t.Place | (uint)t.Who << 8 | (uint)(t.Place == Place.Aboard ? t.Order : 0) << 16 | (uint)t.Turn << 24);
            return h;
        }
    }
}
