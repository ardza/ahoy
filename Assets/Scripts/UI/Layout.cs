namespace Ahoy.UI
{
    /// <summary>
    /// Every UI measurement, in design pixels on a 1920 x 1080 canvas. tools/ui/mock.py reads this file, so the mock and the
    /// game use the same numbers. Keep each line as "public const float Name = number;".
    /// </summary>
    public static class Layout
    {
        public const float RefWidth = 1920f;
        public const float RefHeight = 1080f;
        /// On very wide screens the HUD stays inside this shape instead of hiding in the far corners.
        public const float MaxAspect = 2.4f;
        public const float Edge = 44f;

        // Countdown watch, hanging from the top of the screen
        public const float WatchWidth = 179.8f;
        public const float WatchHeight = 212.4f;
        public const float WatchTop = 4f;
        /// Dial centre below the top of the sprite.
        public const float WatchCentre = 113.7f;
        public const float DialSize = 129.4f;
        public const float DigitWidth = 67.2f;
        public const float DigitHeight = 84.0f;
        public const float DigitStep = 42.0f;
        public const float WaterWidth = 215.0f;
        public const float WaterHeight = 134.4f;
        /// Distance from the top of the water sprite to the average wave line.
        public const float WaterLine = 20.2f;
        public const float HandWidth = 26.9f;
        public const float HandHeight = 107.5f;

        // Hands and pockets, bottom left
        public const float HandSlot = 128f;
        public const float HandGap = 10f;
        public const float HandIcon = 98f;
        public const float BigSlot = 148f;
        public const float BigIcon = 120f;
        public const float PocketSlot = 92f;
        public const float PocketGap = 6f;
        public const float PocketIcon = 72f;
        public const float PocketRise = 31f;
        public const float PocketsX = -9f;
        public const float PocketsY = 153f;

        // Raft tally, top right
        public const float TallyBadge = 92f;
        public const float TallyDigitWidth = 50f;
        public const float TallyDigitHeight = 62f;
        public const float TallyDigitStep = 31f;

        // World prompt
        public const float PromptHeight = 66f;
        public const float PromptGlyph = 50f;
        public const float PromptText = 30f;
        public const float PromptPad = 9f;
        public const float PromptGap = 12f;
        public const float PromptEnd = 28f;
        public const float HoldRing = 74f;

        // Button hints, shown until the player has done the thing
        public const float HintY = 186f;
        public const float SkipText = 26f;
        public const float NameText = 34f;
        public const float NameX = 48f;
        public const float NameY = 352f; // over the pockets: a long line of speech reaches the hands' own level

        // A friend's name over their head
        public const float NameTagText = 27f;
        public const float NameTagEdge = 2.4f;
        public const float NameTagShade = 0.62f;
        public const float NameTagRise = 20f;
        // The page where you type your own
        public const float NameSize = 66f;
        public const float NameWidest = 640f;
        public const float NameKey = 62f;
        public const float NameKeyStep = 66f;

        // The wheel of emotes
        public const float EmoteRadius = 236f;
        public const float EmotePlate = 136f;
        public const float EmotePicture = 104f;
        public const float EmoteRise = 24f;
        public const float EmoteArrow = 30f;
        public const float EmoteNameHeight = 56f;
        public const float EmoteNameText = 32f;

        // Raft pointer
        public const float MarkerBadge = 78f;
        public const float MarkerArrow = 34f;
        public const float MarkerArrowOut = 54f;
        public const float MarkerMargin = 96f;

        // Subtitles
        public const float SubtitleY = 56f;
        public const float SubtitleText = 32f;
        public const float SubtitleMaxWidth = 900f;
        public const float SubtitlePortrait = 104f;
        public const float SubtitlePadX = 34f;
        public const float SubtitlePadY = 17f;

        // Title
        /// The words keep to the left; the ship has the rest. Measured from the left edge to the logo's middle and the menu's.
        public const float LogoWidth = 860f;
        public const float LogoHeight = 344f;
        public const float LogoX = 474f;
        public const float LogoY = 306f;
        public const float MenuX = 318f;
        public const float MenuWidth = 420f;
        public const float MenuRow = 84f;
        public const float MenuTop = 430f;
        public const float MenuPlate = 78f;
        public const float MenuText = 44f;
        public const float MenuTextX = 104f;
        public const float MenuGlyph = 54f;
        public const float MenuBest = 26f;
        public const float MenuBestY = 78f;

        // Pause menu
        public const float PanelWidth = 760f;
        public const float PanelBottom = 34f;
        public const float PanelTitle = 60f;
        public const float PanelTitleY = 66f;
        public const float RowsTop = 130f;
        public const float RowHeight = 56f;
        public const float RowInset = 40f;
        public const float RowText = 28f;
        public const float RowLabelX = 34f;
        public const float SliderWidth = 250f;
        public const float SliderHeight = 18f;
        public const float SliderRight = 40f;
        public const float SliderKnob = 38f;
        public const float ButtonsGlyph = 42f;
        public const float ButtonsRow = 52f;

        // Haul screen
        public const float ShelfY = 150f;
        public const float ShelfIcon = 92f;
        public const float ShelfStep = 96f;
        public const float ShelfCrew = 104f;
        public const float TagHeight = 74f;
        public const float TagText = 32f;
        public const float TagIcon = 104f;
        public const float CountTop = 40f;
        public const float OverY = 90f;
        public const float OverText = 150f;
        public const float OverSmallText = 40f;
        public const float CountDigitWidth = 108f;
        public const float CountDigitHeight = 135f;
        public const float CountDigitStep = 68f;
        public const float BestText = 32f;
        public const float BestHeight = 52f;
        public const float AgainY = 36f;
        public const float AgainHeight = 76f;
        public const float AgainText = 36f;
        public const float AgainGlyph = 54f;
    }
}
