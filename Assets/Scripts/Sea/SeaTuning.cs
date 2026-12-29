namespace Ahoy.AtSea
{
    /// <summary>Every number worth turning, in one place. docs/open-sea.md explains them. Metres and seconds.</summary>
    public static class SeaTuning
    {
        // ---- The day
        public const float DayLength = 600f;
        public const float DawnEnds = 40f, DuskStarts = 425f, NightStarts = 465f;   // night lasts 135 s
        public const float TideRange = 0.6f;          // up and down from the middle
        public const float HighTide = 520f;           // time of day: rises from noon into the night

        // ---- Weather
        public const float StormLength = 75f, StormWarning = 45f;
        public const float SetGap = 25f, WaveGap = 5f; // three waves, then a lull
        public const float CalmWind = 3f, BreezeWind = 6f, SquallWind = 9f, StormWind = 11f;

        // ---- The chart
        public const float Chunk = 430f;              // one possible find in each
        public const float EmptyChunk = 0.15f;        // share left as open water
        public const int LargeEvery = 4;              // one large island in each 4 x 4 block of chunks
        public const float TierLength = 700f;         // things get richer and rougher every 700 m from the start
        public const float FirstBeacon = 1050f;       // how far to the first large island
        public const float CurrentSpeed = 0.42f;
        public const float LongestQuiet = 160f;       // then something drifts past
        public const float ShortestQuiet = 70f;       // never bring a drifter sooner than this after a sight

        // ---- The raft
        public const int FullBoards = 12, FounderBelow = 4, MaxBoards = 16;
        public const float EvenLoad = 10f;              // on twelve boards: neither light nor heavy
        public const float SailForce = 0.46f, SailTidy = 0.55f;
        public const float PaddleOar = 0.46f, PaddleHands = 0.27f, StrokeGap = 0.75f;
        public const float Leeway = 0.0055f;            // push of the wind on hull and crew: bare hands must still win against a breeze
        public const float DragSmooth = 0.16f, DragRough = 0.20f, SideDrag = 4f;
        public const float SteerStill = 13f, SteerMoving = 28f, TurnDamp = 1.7f;  // degrees
        public const float Draught = 0.19f, DraughtPerRide = 0.2f;

        // ---- The body
        public const float ThirstEmpties = 300f, HungerEmpties = 480f, WarmthEmpties = 200f;
        public const float Worn = 0.5f, Desperate = 0.18f, CriticalSeconds = 20f;
        public const float DrinkFills = 0.7f, MealFills = 0.75f;
        public const float HealSeconds = 200f;

        // ---- Trouble
        public const float SharkFirst = 430f, SharkGap = 175f;
        public const float LungeWarning = 1.5f, LungeTell = 0.8f;
        public const float WaveBreaks = 1f;          // chance a full wave broadside costs a board, for each half of its force
        public const float FishNet = 38f, FishHook = 48f, FishHands = 95f;  // seconds a fish
        public const float Breath = 24f, Blackout = 4f;
    }
}
