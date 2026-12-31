using UnityEngine;

namespace Ahoy.AtSea
{
    /// How hard something was on them. Nick: three of them in a short while make a limp.
    public enum Blow : byte { None, Nick, Stagger, Limp, Down }
    /// What did it. Goes on the wire: new ones at the end.
    public enum HurtBy : byte { Need, Fall, Shark, Crab, Struck, Wreck, Cold }
    /// On their feet, lying there, or on the way up.
    public enum DownPhase : byte { Up, Down, Rising }
    /// What got them up, or is about to. Goes on the wire: new ones at the end.
    public enum HowUp : byte { None, Wet, Dry, Salts, Doc, Alone }
    /// Who has been at their things while they lay there. Goes on the wire: new ones at the end.
    public enum Thief : byte { None, Tide, Gulls, Crabs, Pig, Monkey, Rats, Rolled, Wind }

    /// <summary>How one captain is, as both PCs know it. Whoever leads says so; numbers only.</summary>
    public struct BodyNow
    {
        /// 1 full .. 0 empty. SeaBody.Stage says when it matters. Warmth stays at 1 until there are nights.
        public float Food, Water, Warmth;
        /// Seconds of limp left, and seconds until they are over the last time they lay there: both come down faster with food, drink and rest.
        public float Limp, Weak;
        /// How much there is to get rid of, 0 .. 1.
        public float Full;
        public DownPhase Phase; public HurtBy By;
        /// Rising: what got them up. Down: what somebody is trying just now, and how far that is, 0 .. 1.
        public HowUp How; public float Got;
        /// Seconds since Phase began. / One more each time Phase changes.
        public float Time; public byte Turn;
        /// There is no getting up from this one.
        public bool Last;

        public bool Limps => Limp > 0f || Weak > 0f;
        /// What hunger and thirst come to together: 0 nothing .. 4 both at their worst.
        public int Need => (int)SeaBody.Stage(Food) + (int)SeaBody.Stage(Water);
        public bool Up => Phase == DownPhase.Up;
        internal static BodyNow Sound => new BodyNow { Food = 1f, Water = 1f, Warmth = 1f };
    }

    /// The last thing that went while somebody lay there: what took it, and from where to where. In the island's own space.
    public struct ThiefMark { public Thief Who; public byte Turn; public Vector3 From, To; }

    /// <summary>Both captains. A lone one is the first. No arrays, so that it is copied like a number.</summary>
    public struct BodiesNow
    {
        public BodyNow One, Two; public ThiefMark Mark;
        /// Nobody is left to get anybody up: the run is over.
        public bool Over;
        public BodyNow Of(int who) => who == 1 ? Two : One;
        internal static BodiesNow New => new BodiesNow { One = BodyNow.Sound, Two = BodyNow.Sound };
    }

    /// <summary>What it takes, in numbers. Everything to be tuned about hunger, thirst, falls and lying there is here.</summary>
    public static class BodyRules
    {
        /// Seconds from full to nothing. Whoever sets out and touches nothing first feels it after about five minutes: the ship and the first crossing come first.
        public const float WaterLasts = 840f, FoodLasts = 1250f;
        /// Both at their worst for so long, and they go down. After the last time they get longer to find something.
        public const float FaintSeconds = 20f, Reprieve = 150f;
        /// Until there are nights nobody gets cold. Set to true to let Chill count: how fast warmth goes, whole bodies a second.
        public const bool Cold = false;

        // ---- hurt
        /// A limp left alone lasts this long, and a meal is worth so much of it. / After getting up by oneself. / A friend's help leaves this much, Doc's bag this much, Doc nothing.
        public const float Limps = 240f, Meal = 30f, Alone = 240f, Helped = 120f, Salted = 30f;
        /// How much faster it mends: after rum, after a bandage from Doc's bag, with Doc beside them.
        public const float Rum = 2f, Bandage = 4f, DocBy = 4f;
        const float NickHeals = 60f, NickCounts = 0.34f; internal static float NickLeft(float nicks, float dt) => Mathf.Max(0f, nicks - dt * NickCounts / NickHeals); internal static float Nicked(float nicks) => nicks + NickCounts;

        // ---- falls, in metres from the highest point to where they come down
        public const float Hard = 3.2f, Lames = 5f, Fells = 8f, /* what sand takes off it, and what each metre of water does */ Sand = 1.2f, Wet = 4f, /* water this deep takes all of it */ Saves = 0.95f;
        public static Blow Fall(float fell, bool sand, float water)
        {
            if (water >= Saves) return Blow.None; fell -= (sand ? Sand : 0f) + Mathf.Max(0f, water) * Wet;
            return fell >= Fells ? Blow.Down : fell >= Lames ? Blow.Limp : fell >= Hard ? Blow.Stagger : Blow.None;
        }
        /// How far one falls to come down this fast. Sliding down a slope on one's heels is no fall, however long it is.
        public static float Height(float speed) => speed * speed / 36f; // twice ShipMotion.GravityStrength

        // ---- lying there
        /// Seconds of holding: on the face, shaken and slapped (as long as the clip, and the other the same: neither is the better one), Doc's bag, and Doc.
        public static float Seconds(HowUp how) => how == HowUp.Wet || how == HowUp.Dry ? 4.8f : how == HowUp.Salts ? 2.6f : 5f;
        /// Before anyone may get up by themselves, and how long they hold the button for it. / Their eyes are shut for so long first. / How near a friend must be. / And Doc, who doesn't leave the raft.
        public const float LiesFirst = 4f, HoldAlone = 1.6f, Shut = 1.3f, Reach = 2.8f, DocReach = 4.5f, DocLooks = 2f;
        /// What waking somebody takes out of them. / Drinks go through them. / From nothing to full by itself. All it decides is how long a leak lasts.
        public const float Takes = 0.35f, FromDrink = 0.45f, FillsIn = 900f;
        /// From the end of the hold until they are on their own feet, and may walk off.
        public static float Rises(HowUp how) => how == HowUp.Alone ? Shut + 4.45f : how == HowUp.Doc ? 4.45f : 2.15f;
        /// Nothing hurts them while they get up, nor for a moment after. / After the one who was last to go down has fallen, before it says so.
        public const float Spared = 2.5f, OverAfter = 3.4f;

        /// There is always something in them, however little they drank; only somebody parched has nothing left. False: not even that stops them.
        public static bool ParchedIsDry = true;
        public static bool CanPee(float water) => !ParchedIsDry || water > SeaTuning.Desperate;
        /// Whoever helps chooses, by the button.
        public static HowUp Way(bool wet, bool bag, float water) => wet && CanPee(water) ? HowUp.Wet : bag ? HowUp.Salts : HowUp.Dry;

        // ---- what it does to them
        static readonly float[] Slow = { 1f, 1f, 0.95f, 0.87f, 0.74f }, Work = { 1f, 1f, 0.92f, 0.8f, 0.65f };
        public static float Pace(in BodyNow b) => Slow[b.Need] * (b.Weak > 0f ? 0.62f : b.Limp > 0f ? LegHurt.Pace : 1f);
        public static bool Sprints(in BodyNow b) => !b.Limps && b.Food > SeaTuning.Desperate && b.Water > SeaTuning.Desperate;
        /// For paddling and digging.
        public static float Strength(in BodyNow b) => Work[b.Need] * (b.Weak > 0f ? 0.8f : 1f);
        /// What is to be seen of it, 0 .. 1: how far they droop, and how much their hands shake.
        public static float Droops(in BodyNow b) => Mathf.Clamp01(b.Need * 0.25f + (b.Weak > 0f ? 0.4f : 0f));
        public static float Shakes(in BodyNow b) => Mathf.Clamp01((b.Need >= 3 ? 0.35f * (b.Need - 2) : 0f) + (b.Weak > 0f ? 0.3f : 0f) + (Cold ? 1f - b.Warmth : 0f));
        /// Fall, and the arm is held for as long as they limp from it.
        public static bool HoldsArm(in BodyNow b) => b.Limp > 0f && b.By == HurtBy.Fall;
        /// Seconds between two dry breaths that can be heard, or 0.
        public static float Rasps(in BodyNow b) => b.Water < SeaTuning.Desperate ? 5f : 0f;
        /// Seconds the stream lasts with this much in them.
        public static float Runs(float full) => Mathf.Lerp(2.5f, 10f, full);
        /// Wood on a fire that a stream still puts out, and how long it takes.
        public const int SmallFire = 2; public const float Douses = 1.2f;

        // ---- what a captain's PC says to whoever leads: three bits what, five bits how much
        public enum Says : byte { Hurt, WakeMyself, Peed, Doused, Washed }
        public static int Say(Says what, int much = 0) => (int)what << 5 | much & 31;
        /// Nick .. Down in the two upper bits, what did it in the three lower ones. None is never said.
        public static int Say(Blow blow, HurtBy by) => Say(Says.Hurt, (int)blow - 1 << 3 | (int)by);
        public static Blow BlowOf(byte which) => (Blow)((Much(which) >> 3) + 1);
        public static HurtBy ByOf(byte which) => (HurtBy)Mathf.Min(which & 7, (int)HurtBy.Cold);
        public static Says What(byte which) => (Says)(which >> 5);
        public static int Much(byte which) => which & 31;
    }
}
