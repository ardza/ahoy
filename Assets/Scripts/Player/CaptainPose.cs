using UnityEngine;

namespace Ahoy
{
    /// Whole-body things the captain can be doing, most of them one clip each.
    public enum BodyAct { Move, Fall, Slide, Swim, Stumble, Brace, Climb, Cheer, /* kneeling at the edge of the raft: ActTime is how far through the stroke, 0..1, ActLength 0 to port, 1 to starboard */ Paddle, /* up on the friend's shoulders, the seat where the feet would be */ Ride, /* on one knee at an edge, drawing the friend up */ Pull, /* a hand to something and to the mouth: ActLength says what, see EatPose */ Eat, Drink, /* a spyglass at the eye */ Spy, /* a swing with whatever is in the hands: ActLength says how, see SwingKind */ Strike, /* two things held together, and worked at: ActLength 1 when the other is on the ground or the boards */ Make, /* the notebook open in both hands, standing or walking */ Read,
        /* lying there, and getting up again: LegBody says which and how far */ Down, WakeWet, WakeDry, PulledUp, WakeAlone, /* a leak, and the end of one */ Pee, PeeEnd, /* waking the friend */ ShakeSlap, PullUp, /* one of the emotes: Emote says which, ActTime how far into its clip */ Emote }

    /// <summary>What the captain's body should show this frame. Filled by Captain, read by whichever body is in use.</summary>
    public struct CaptainPose
    {
        public BodyAct Act;
        public EmoteDef Emote;
        /// Speed over the deck, m/s.
        public float Speed;
        /// Seconds since Act began.
        public float ActTime;
        /// How long a stumble lasts, to fit the clip to it.
        public float ActLength; // for Down: 1, out of a fall
        public bool TwoHanded, Aiming;
        /// Hurt. Standing and running are done with a limp.
        public bool Limps;
        /// Holding on to the friend who sits on their shoulders. TwoHanded is set as well.
        public bool Lifting;
        /// Running phase 0..1; the feet land at 0 and 0.5.
        public float Stride;
    }

    /// The clips made for fishing, in the order the body keeps them. Pull and Give go in step, and are mixed.
    public enum FishClip { None = -1, Draw, Hold, Cast, Wait, Strike, Pull, Give, Show, ShowBig }

    /// A body with clips of its own for fishing. Its carry bone then lies on the pole: at the right hand's grip, forward towards the tip.
    public interface IAngler
    {
        bool Fishes { get; }
        /// Told every frame, after the body has moved; None when the pole is away. pulls: 0 giving line .. 1 pulling, for Pull.
        void Fish(FishClip clip, float time, float pulls);
    }

    /// <summary>Something that can act out a CaptainPose: the finished model, or the stand-in.</summary>
    public interface ICaptainBody
    {
        Transform Root { get; }
        Transform HandL { get; }
        Transform HandR { get; }
        Transform Carry { get; }
        Transform Head { get; }
        void Tick(in CaptainPose pose, float dt);
        void Throw(float releaseIn);
        void Grab();
        /// Back to standing still, at once.
        void Snap();
        void Dispose();
    }
}
