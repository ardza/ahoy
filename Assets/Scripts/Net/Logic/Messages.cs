using UnityEngine;

namespace Ahoy.Net
{
    /// First byte of every message. Never renumber Hello and Refuse: old and new copies must still be able to turn each other away.
    public enum Msg : byte { Hello = 1, Refuse = 2, Welcome = 3, State = 4, Op = 5, Shot = 6, Bye = 7, Again = 8, Ping = 9, Pong = 10, Pulse = 11, Captain = 12, Bodies = 13, Leg = 14, Row = 15, Deed = 16, Lift = 17, Hand = 18, Rest = 19, Fish = 20,
        /* what is new on the map somebody draws: SessionChart */ Chart = 22, /* how worn the raft is */ Raft = 23, /* how the captains are: SessionBody */ Body = 24 }

    /// <summary>What both ends must agree on before anything else, and the opening messages, whose shape can never change.</summary>
    public static class Protocol
    {
        /// Raise this whenever any message changes shape or meaning.
        public const ushort Version = 13;
        public const uint Mark = 0x594F4841; // "AHOY"
        /// No message is longer. Small enough to cross any network in one piece, with room for the relay's own wrapping.
        public const int MaxMessage = 1100;

        /// A number that differs if the two copies have different lists of things, however alike their versions look.
        public static uint Rules(params string[] names)
        {
            uint h = 2166136261;
            foreach (var n in names) { foreach (char c in n ?? "") h = (h ^ c) * 16777619; h = (h ^ '|') * 16777619; }
            return h;
        }

        /// The lowest bits of the rules say what is being tried out: only those differ, and it is the same game otherwise.
        const uint Trials = 0xFFFF;
        public static uint Rules(uint rules, ushort trials) => rules ^ trials;

        public static void Hello(Writer w, uint rules, string name = "") { w.Begin(Msg.Hello); w.UInt(Mark); w.UShort(Version); w.UInt(rules); Names.Write(w, name); }

        /// Later versions may add to the end of a Hello, so extra bytes are fine here and only here. The name comes after this and is read on its own.
        public static Fault ReadHello(Reader r, uint rules)
        {
            uint mark = r.UInt(); ushort version = r.UShort();
            if (!r.Ok || mark != Mark) return Fault.BadData;
            if (version != Version) return Fault.Version;
            uint theirs = r.UInt();
            return !r.Ok ? Fault.BadData : theirs == rules ? Fault.None : (theirs ^ rules) <= Trials ? Fault.Trying : Fault.Version;
        }

        public static void Refuse(Writer w, Fault why) { w.Begin(Msg.Refuse); w.Byte((byte)why); }

        public static Fault ReadFault(Reader r) { byte b = r.Byte(); return r.Ok && b > 0 && b <= (byte)Fault.Trying ? (Fault)b : Fault.Unknown; }

        static readonly byte[] FullReply = { (byte)Msg.Refuse, (byte)Fault.Full };
        /// Ready made, for links to send a third person before hanging up on them.
        public static byte[] Full => FullReply;
    }

    /// <summary>
    /// Everything one PC needs to show the other's captain. Positions are in ship space, or the chart's at sea, for the game; on the wire they ride
    /// and turn with the raft when the captain does, so the two PCs' slightly different rafts don't matter.
    /// </summary>
    public struct CaptainState
    {
        public Vector3 Pos, Vel;
        /// Degrees. Yaw is the body, Look where the camera points.
        public float Yaw, LookYaw, LookPitch;
        /// What the body is doing (BodyAct as a number), how long it has been doing it and how long it takes.
        public byte Act; public float ActTime, ActLength;
        public float Speed, Stride;
        public bool OnRaft, InWater, Aiming, TwoHanded, Hidden;
        /// The lantern in their hands burns.
        public bool Lit;
        /// Hurt: they limp.
        public bool Limps;
        /// Item numbers plus one, 0 for empty. With both hands on one thing it is Right, and TwoHanded is set.
        public byte Right, Left, Pocket1, Pocket2, Pocket3;

        /// What is to be seen of their fishing, while they are at it.
        public FishSight Fish;

        public const byte MostActs = 63;

        /// place: Pos as it goes on the wire. turned: which way the raft they ride on faces. Cut goes up when they were moved rather than walked, number with every message.
        public void Write(Writer w, byte run, uint time, byte cut, Vector3 place, Vector3 speed, float turned = 0f, byte number = 0)
        {
            w.Begin(Msg.Captain); w.Byte(run); w.UInt(time); w.Byte(cut);
            w.Byte((byte)((OnRaft ? 1 : 0) | (InWater ? 2 : 0) | (Aiming ? 4 : 0) | (TwoHanded ? 8 : 0) | (Hidden ? 16 : 0) | (Lit ? 32 : 0) | (Limps ? 64 : 0) | (Fish.On ? 128 : 0)));
            w.Far(place); w.Vel(speed); w.Turn(Yaw - turned); w.Turn(LookYaw - turned); w.Part(LookPitch / 180f + 0.5f);
            w.Byte(Act > MostActs ? (byte)0 : Act); w.Part(ActLength / 5f); w.Part(Speed / 20f); w.Part(Pack.Wrap(Stride, 1f));
            w.Byte(Right); w.Byte(Left); w.Byte(Pocket1); w.Byte(Pocket2); w.Byte(Pocket3); w.Byte(number);
            if (Fish.On) Fish.Write(w);
        }

        public static bool Read(Reader r, int things, out byte run, out uint time, out byte cut, out byte number, out CaptainState s)
        {
            s = default;
            run = r.Byte(); time = r.UInt(); cut = r.Byte();
            int f = r.Byte();
            s.OnRaft = (f & 1) != 0; s.InWater = (f & 2) != 0; s.Aiming = (f & 4) != 0; s.TwoHanded = (f & 8) != 0; s.Hidden = (f & 16) != 0; s.Lit = (f & 32) != 0; s.Limps = (f & 64) != 0;
            s.Pos = r.Far(); s.Vel = r.Vel(); s.Yaw = r.Turn(); s.LookYaw = r.Turn(); s.LookPitch = (r.Part() - 0.5f) * 180f;
            s.Act = r.Byte(MostActs); s.ActLength = r.Part() * 5f; s.Speed = r.Part() * 20f; s.Stride = r.Part();
            s.Right = r.Byte(things); s.Left = r.Byte(things); s.Pocket1 = r.Byte(things); s.Pocket2 = r.Byte(things); s.Pocket3 = r.Byte(things); number = r.Byte();
            if ((f & 128) != 0) s.Fish = FishSight.Read(r);
            return r.Done;
        }
    }

    /// <summary>Somebody's fishing as others see it: what FishShow asks for. Seven bytes, and none while the pole is away.</summary>
    public struct FishSight
    {
        /// Captain.RodState and FishPhase as numbers; and the kind of fish.
        public byte Rod, Phase, Kind; public bool On => Rod != 0;
        /// Left: which way it runs.
        public bool Afloat, Looked, Running, Pulls, Left;
        /// 0 .. 1. While they draw back, Tension is how far.
        public float Tension, Danger;
        /// Where the float is: its own place in the world, not how far it is from them, because the two PCs never show them in quite the same spot. x and z only
        /// say where within a square of Square metres; Near finds the right square, as the line is never half that long.
        public Vector3 Float;
        public const float Square = 64f; const int LastRod = 4; const float Grain = 4096f / Square;
        public Vector3 Near(Vector3 who) => new Vector3(who.x + Short(Float.x - who.x), Float.y, who.z + Short(Float.z - who.z));
        static float Short(float d) => d - Square * Mathf.Round(d / Square);
        /// Between two words, over the edge of a square too.
        internal static Vector3 Mix(Vector3 a, Vector3 b, float t) => new Vector3(a.x + Short(b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + Short(b.z - a.z) * t);

        public void Write(Writer w)
        {
            w.Byte((byte)(Rod | Phase << 3 | (Afloat ? 64 : 0) | (Looked ? 128 : 0))); w.Byte((byte)(Kind | (Running ? 4 : 0) | (Pulls ? 8 : 0) | (Left ? 16 : 0)));
            w.Byte((byte)(Pack.Whole(Tension * 15f, 0, 15) | Pack.Whole(Danger * 15f, 0, 15) << 4));
            int x = Pack.Whole(Pack.Wrap(Float.x, Square) * Grain, 0, 4096) & 4095, z = Pack.Whole(Pack.Wrap(Float.z, Square) * Grain, 0, 4096) & 4095; w.UShort((ushort)(x | (z & 15) << 12)); w.Byte((byte)(z >> 4)); w.Byte((byte)(Pack.Whole(Float.y * 16f, -127, 127) + 127));
        }

        public static FishSight Read(Reader r)
        {
            int a = r.Byte(), b = r.Byte(31), c = r.Byte(), x = r.UShort(), z = x >> 12 | r.Byte() << 4, y = r.Byte(254); x &= 4095; if ((a & 7) > LastRod || (a & 7) == 0) { r.Fail(); return default; }
            return new FishSight { Rod = (byte)(a & 7), Phase = (byte)(a >> 3 & 7), Afloat = (a & 64) != 0, Looked = (a & 128) != 0, Kind = (byte)(b & 3), Running = (b & 4) != 0, Pulls = (b & 8) != 0, Left = (b & 16) != 0, Tension = (c & 15) / 15f, Danger = (c >> 4) / 15f, Float = new Vector3(x / Grain, (y - 127) / 16f, z / Grain) };
        }
    }

    /// <summary>Something that happens once and leaves nothing behind: a whistle, a wind-up, a splash. The game gives the kinds their meaning.</summary>
    public struct OneShot
    {
        public byte Kind, Arg;
        public Vector3 Pos, Vel;

        public void Write(Writer w, byte run, uint time) { w.Begin(Msg.Shot); w.Byte(run); w.UInt(time); w.Byte(Kind); w.Byte(Arg); w.Far(Pos); w.Vel(Vel); }
        public static bool Read(Reader r, out byte run, out uint time, out OneShot s)
        {
            s = default; run = r.Byte(); time = r.UInt(); s.Kind = r.Byte(); s.Arg = r.Byte(); s.Pos = r.Far(); s.Vel = r.Vel();
            return r.Done;
        }
    }

    /// <summary>The host's heartbeat: its clocks, and enough about the shared state for the guest to notice having missed something.</summary>
    public struct Pulse
    {
        public byte Run;
        public uint Time; public int Clock;
        public uint Revision, Hash;
        public Vector2 RaftNudge;

        /// A day either way: longer than anyone will sail, and small enough that no sum with it can go wrong.
        public const int MostClock = 86400000;

        public void Write(Writer w) { w.Begin(Msg.Pulse); w.Byte(Run); w.UInt(Time); w.Int(Clock); w.UInt(Revision); w.UInt(Hash); w.Fixed(RaftNudge.x, 1000f); w.Fixed(RaftNudge.y, 1000f); }
        public static bool Read(Reader r, out Pulse p)
        {
            p = default; p.Run = r.Byte(); p.Time = r.UInt(); p.Clock = r.Int(); p.Revision = r.UInt(); p.Hash = r.UInt();
            float x = r.Fixed(1000f), y = r.Fixed(1000f); p.RaftNudge = new Vector2(x, y);
            return r.Done && p.Clock >= -MostClock && p.Clock <= MostClock;
        }
    }

    /// <summary>Where a moving thing is. Items, loose cargo and crew all travel like this.</summary>
    public struct BodyPose
    {
        public Vector3 Pos; public Quaternion Rot;
        /// Which animation, for crew. 0..63.
        public byte Act;
        public bool Resting;
    }
}
