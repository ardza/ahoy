using UnityEngine;
using Ahoy.AtSea;

namespace Ahoy.Net
{
    /// <summary>
    /// What the rest of the game asks and tells about playing together. Alone, every question here answers as if there were nobody
    /// else and every report goes nowhere, so the callers need no other way of playing.
    /// </summary>
    public static class Duo
    {
        internal static DuoRig Rig;
        static Session S => Rig.S;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Rig = null;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Listen() => Together.Opened += DuoRig.Open;

        /// A run for two is on. Stays true for a host whose friend has left, until they are back at the menu.
        public static bool On => Rig != null && Rig.InRun;
        public static bool Guest => On && !S.IsHost;
        public static bool Host => On && S.IsHost;
        /// Somebody else's minute is running too, so nothing here may stop the clock.
        public static bool Live => On && (Guest || S.FriendHere && S.World.Fates[S.Them] != Fate.Watching);
        /// 0 for the host or a lone captain, 1 for the guest.
        public static int Me => Rig != null ? S.Me : 0;
        public static World World => S.World;
        /// The number of the run, the same on both PCs: the host's.
        public static int Attempt => Guest ? S.World.Attempt : Run.Attempt & 0xffff;
        /// Seconds on a clock both PCs share, to within a few hundredths. Alone, this PC's own.
        public static double SharedTime => On ? S.SharedTime : Time.timeAsDouble;
        /// How many captains the run about to begin is for. A host whose friend has left is alone again.
        public static int Captains => On && (Guest || S.FriendHere) ? 2 : 1;
        /// The guest's Run.Elapsed.
        public static float Clock => S.Clock;
        /// The friend's captain, while there is one to see. Otherwise null.
        public static FriendCaptain Friend => On && Rig.Friend != null && Rig.Friend.Shown ? Rig.Friend : null;
        /// Anyone is still trying to get off the ship.
        public static bool Playing => On && S.World.Underway && S.World.Stage != Stage.Prelude && !S.World.AllDone;
        public static bool FriendPlaying => On && S.World.Fates[S.Them] == Fate.Playing;
        /// This captain is lost, the friend isn't, and it's time to look at them instead.
        public static bool Watching => On && Rig.Watching;

        /// The friend gave a name. If not, FriendName is what to call them at the start of a sentence, and Together.FriendName is "".
        public static bool FriendNamed => Together.FriendName.Length > 0;
        public static string FriendName => FriendNamed ? Together.FriendName : "Your friend";

        /// Side by side at the start, not inside each other.
        public static Vector3 StartSpot => Me == 0 ? ShipLayout.PlayerStart : ShipLayout.PlayerStart + new Vector3(0.9f, 0f, 0f);

        // ------------------------------------------------------------------ the run

        /// Host, at the menu: may a run for two begin?
        public static bool Ready => Rig != null && S.IsHost && S.FriendHere;
        /// Host, at the menu: this next run is for two.
        public static void Gather() => Rig.Gather();
        /// Host: it begins now, with things where they are lying at this moment.
        public static void Begin(int variant) => Rig.Begin(variant);
        /// Guest: true once when the host has begun a run. The scene is then to be built afresh from World.
        public static bool Called() => Rig != null && Rig.TakeCall();
        /// Guest: and now it has been.
        public static void Built() => Rig.Count();
        /// This captain is off the ship, or lost.
        public static void Finished(Ending how) { if (On) Rig.Finished(how); }
        /// Time for the haul: both stories are told. The host works it out, the guest is told.
        public static bool Over(bool crewComing) => Rig.Over(crewComing);
        /// Guest: the host is showing the haul.
        public static bool HaulCalled => Guest && S.World.Stage >= Stage.Haul;
        /// Host: the haul begins, and nothing changes any more. Guest: everything as it was in the end.
        public static void Close() { if (On) Rig.CloseRun(); }
        /// Host: from the haul out to sea, and the friend with them.
        public static void SetSail() { if (Host) S.SetSail(); }
        /// Guest: the host has set sail, or was at sea already when this PC joined.
        public static bool SailCalled => Guest && S.World.Stage == Stage.Sea;
        /// The friend is on the voyage too. Alone, or once they've left, false.
        public static bool FriendAtSea => On && S.FriendHere && S.World.Stage == Stage.Sea && FriendPlaying;
        /// Back at the menu. The line stays open.
        public static void ToTitle() { if (Rig != null) Rig.ToTitle(); }

        /// How it went for the two of them together: getting one captain off is enough.
        public static Ending Shared(Ending own)
        {
            if (!On || own == Ending.Aboard || own == Ending.Swam) return own;
            var f = S.World.Fates[S.Them];
            return f == Fate.Aboard ? Ending.Aboard : f == Fate.Swam ? Ending.Swam : own;
        }

        // ------------------------------------------------------------------ at sea

        /// Host: how it all stands, each frame after stepping it.
        public static void ShowLeg(in LegState s) { if (Host) S.ShowLeg(s); }
        /// Guest: how to show it, each frame before the raft is placed. Smooth already, with this captain's own strokes in it. False before
        /// the first word. into: one made with LegState.New.
        public static bool Leg(ref LegState into) => Guest && S.Leg(ref into);
        /// Both, every frame at sea: what this captain is doing. The guest's deeds go to the host, once each; the host does its own itself.
        public static void Ask(in LegAsk a) { if (On) S.Ask(a); }
        /// Host: the next thing the friend has asked for once. Call until it's false.
        public static bool FriendDeed(out LegAsk a) { a = default; return Host && S.FriendDeed(out a); }
        /// Host: the friend has this thing in their hands or a pocket.
        internal static bool FriendHolds(int number) { if (!Host || number < 0 || number >= S.World.Things.Length) return false; var t = S.World.Things[number]; return t.Place == Place.Held && t.Who == 1; }
        /// Host: what the friend is doing now. Nothing if there is no friend.
        public static LegAsk FriendRow => Host && FriendAtSea ? S.FriendRow : default;
        /// Host, ashore. Lies here now, whether it had sunk, was carried off or rode the raft.
        public static void WashUp(int number, Vector3 pos, Quaternion rot) { if (Host) S.WashUp(number, pos, rot); }
        /// Host, at sea: hauled in over the side and stowed, from wherever it was. The host has it on its own raft in the same frame. False: somebody has hold of it. Always true alone.
        public static bool Haul(int number) => !On || Host && S.Haul(number);
        /// Host: off the raft and out of everyone's reach until it is washed up again. False: the friend has just taken it off the raft, though it still lies there on this PC. Always true alone.
        public static bool Snatch(int number) => !On || Host && S.Snatch(number);
        /// Host: used up, straight out of the hands if need be.
        public static void Burn(int number) { if (Host) S.Burn(number); }
        /// Host: out of somebody's hands, and out of reach until it is given, washed up or hauled aboard. False: nobody has hold of it. Always true alone.
        public static bool Hang(int number, Vector3 pos, Quaternion rot) => !On || Host && S.Hang(number, pos, rot);
        /// In nobody's hands and out of everyone's reach: whoever of the crew has it in their arms may move it. Always true alone.
        internal static bool Tied(int number) => !On || number >= 0 && number < S.World.Things.Length && S.World.Things[number].Place == Place.Lashed;

        /// Host: made there and then in this captain's hands. Always true alone.
        internal static bool Give(int number, int who) => !On || Host && S.Give(number, who);

        /// Guest: the float is out, the line is in or the fish is. / The host's answer to that cast, once it is here.
        internal static void AskFish(in FishAsk a) { if (Guest) S.AskFish(a); }
        internal static bool FishTold(byte cast, out FishWord f) { f = default; return Guest && S.FishTold(cast, out f); }
        /// Host: the next thing the friend says of their fishing, until it's false. / What will bite.
        internal static bool FriendFish(out FishAsk a) { a = default; return Host && S.FriendFish(out a); }
        internal static void TellFish(in FishWord f) { if (Host) S.TellFish(f); }

        /// Host: how much of the map there is. / Guest: what the host has said of it, or null.
        internal static void ShowChart(IslandChart c) { if (Host) S.ShowChart(c); }
        internal static IslandChart Chart => Guest ? S.Chart : null;

        /// Which captain has the other on their shoulders or is pulling them up, if either.
        public static LiftNow Lift => On ? S.Lift : default;
        /// The last one was ended by this PC, not the friend's.
        internal static bool LiftEndedHere => On && S.LiftEndedHere;
        public static void AskLift(LiftKind kind, Vector3 to) { if (On) S.AskLift(kind, to); }
        public static void EndLift() { if (On) S.EndLift(); }

        // ------------------------------------------------------------------ things

        /// Could it be picked up, as far as the friend and the raft are concerned? What is aboard stays there until they are at sea.
        public static bool Free(ItemObject i) => On ? Rig.Free(i) : !i.Aboard || Run.State == RunState.Sea;
        /// Picking it up. False: the friend was first.
        public static bool Claim(ItemObject i) => !On || Rig.Claim(i);
        public static bool Untie(ItemObject i) => !On || i.Number < 0 || S.Untie(i.Number);
        /// Just after it left the hands, moving as it now does.
        public static void Thrown(ItemObject i) { if (On) Rig.Out(i, true); }
        public static void PutDown(ItemObject i) { if (On) Rig.Out(i, false); }
        /// Straight from the hands onto the raft. False: it was never theirs to give.
        public static bool Stow(ItemObject i) => !On || i.Number >= 0 && S.Stow(i.Number);
        /// The raft has it within reach. False: that's for the other PC to say.
        public static bool Catches(ItemObject i) => !On || Rig.Catches(i);
        /// It's on its way to the bottom. False: that's for the other PC to say.
        public static bool Sinks(ItemObject i) => !On || Rig.Sinks(i);
        /// A thing the other PC moves: held still here by the physics, but not a wall.
        public static bool Carried(Rigidbody b) => On && Rig.Carried(b);
        /// It touched something.
        public static void Bumped(ItemObject i, Collision c) { if (On) Rig.Bumped(i, c); }
        /// Walked into a thing the other PC moves.
        public static void Shove(Rigidbody b, Vector3 push) { if (Guest) Rig.Shove(b, push); }
        /// The thing with this number, or null.
        public static ItemObject Item(int number) => On ? Rig.Item(number) : null;

        // ------------------------------------------------------------------ the ship and the crew

        /// Metres the raft has come to meet them. The host's number, on both.
        public static float RaftCloser => S.RaftNudge.x;
        public static void ShowRaft(float closer) { if (Host) S.SetRaftState(closer > 0f, false, new Vector2(closer, 0f)); }

        public static void ShowProp(int i, Vector3 pos, Quaternion rot, int act, bool resting) { if (Host) S.SetBody(Session.FirstProp + i, new BodyPose { Pos = pos, Rot = rot, Act = (byte)act, Resting = resting }); }
        public static bool Prop(int i, out BodyPose pose) => S.Body(Session.FirstProp + i, out pose);

        public static void ShowMate(int i, in CrewState s, bool aboard, bool coming)
        {
            if (!Host) return;
            S.SetBody(Session.FirstMate + i, new BodyPose { Pos = s.At, Rot = Quaternion.Euler(0f, s.Yaw, 0f), Act = MateAct(s), Resting = s.Speed < 0.01f });
            S.SetMate(i, aboard ? MatePhase.Aboard : coming ? MatePhase.Going : s.Phase == CrewPhase.Gone ? MatePhase.Lost : MatePhase.Waiting);
        }

        public static bool Mate(int i, out CrewState s)
        {
            if (S.Body(Session.FirstMate + i, out var b)) { s = MateState(b); return true; }
            s = default; return false;
        }

        /// What one of the crew is doing, and which seat is theirs, in the six bits there are for it.
        public static byte MateAct(in CrewState s) => (byte)((int)s.Phase | (s.Seat == 1 ? 32 : 0));
        public static CrewState MateState(in BodyPose b)
        {
            var phase = (CrewPhase)Mathf.Min(b.Act & 31, (int)CrewPhase.Gone); var q = b.Rot;
            float yaw = Mathf.Atan2(2f * (q.w * q.y + q.x * q.z), 1f - 2f * (q.x * q.x + q.y * q.y)) * Mathf.Rad2Deg;
            return new CrewState { Phase = phase, At = b.Pos, Yaw = yaw, Seat = (sbyte)(!HasSeat(phase) ? -1 : (b.Act & 32) != 0 ? 1 : 0) };
        }
        /// Those who have set off have a seat; nobody else does.
        static bool HasSeat(CrewPhase p) => p == CrewPhase.Turning || p == CrewPhase.Dropping || p == CrewPhase.Caught || p == CrewPhase.Heap || p >= CrewPhase.Running && p <= CrewPhase.Seated;

        // ------------------------------------------------------------------ things that happen once

        /// These numbers go on the wire, so new ones go at the end.
        internal enum Shout : byte { None, Whistle, Door, Ask, Shove, Bounce }

        /// The jammed door gave way here.
        public static void DoorBurst() { if (On) Rig.Say(Shout.Door, 0); }
        /// The guest calls or sends one of the crew. The host's PC does it.
        public static void Ask(int mate) { if (On) Rig.Say(Shout.Ask, mate); }
        /// A barrel ran into the guest and rolls back.
        public static void Bounce(int piece) { if (On) Rig.Say(Shout.Bounce, piece); }
        public static void Whistle() { if (On) Rig.Say(Shout.Whistle, 0); }
    }
}
