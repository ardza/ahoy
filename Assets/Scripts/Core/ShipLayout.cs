using UnityEngine;

namespace Ahoy
{
    public enum Zone { Deck, Mast, Galley, Stern, Hold }

    /// <summary>
    /// The one place ship measurements live. Metres, ship space: +Z bow, +X starboard, +Y up,
    /// origin on the main deck. The ship never moves; the world tilts around it (see ShipMotion).
    /// The table in docs/build-contract.md mirrors these numbers for the model scripts.
    /// </summary>
    public static class ShipLayout
    {
        // Main deck, y = 0
        public const float DeckHalfWidth = 4f;
        public const float DeckAft = -5f;
        public const float DeckFore = 7f;
        public const float RailHeight = 1f;

        // Stern: cabin at deck level, quarterdeck on its roof
        public const float SternAft = -13f;
        public const float QuarterdeckY = 2.8f;
        public const float DoorWidth = 1.5f;
        public const float DoorHeight = 2.2f;
        /// Stairs up the starboard side from the main deck to the quarterdeck.
        public static readonly Vector3 SternStairsBottom = new Vector3(3.2f, 0f, -1.2f);
        public static readonly Vector3 SternStairsTop = new Vector3(3.2f, QuarterdeckY, -5f);
        public const float StairsWidth = 1.3f;

        // Galley under the foredeck, door at z = DeckFore
        public const float GalleyFore = 11.5f;
        public const float BowTip = 14f;
        public const float ForedeckY = 2.5f;
        public const float GalleyHalfWidthAft = 3.8f;
        public const float GalleyHalfWidthFore = 2.2f;

        // Hold
        public const float HoldFloorY = -2.8f;
        public const float HoldAft = -4.5f;
        public const float HoldFore = 6.5f;
        public const float HoldHalfWidth = 3.4f;
        /// Hatch opening in the main deck.
        public static readonly Rect Hatch = Rect.MinMaxRect(-1.1f, 0f, 1.1f, 3.6f); // x, z
        /// Steep stairs: top at the fore end of the hatch, bottom at its aft end.
        public static readonly Vector3 HoldStairsTop = new Vector3(0f, 0f, 3.6f);
        public static readonly Vector3 HoldStairsBottom = new Vector3(0f, HoldFloorY, 0.2f);

        // Mast
        public static readonly Vector3 MastBase = new Vector3(0f, 0f, -2f);
        public const float MastHeight = 11f;
        public const float MastRadius = 0.32f;
        public static readonly Vector3 PipPerch = new Vector3(0f, 4.6f, -1.55f);
        /// Stand near here to catch Pip.
        public static readonly Vector3 PipCatchSpot = new Vector3(0f, 0f, -0.6f);

        // Port rail and raft
        /// Gap in the port rail where heavy things can be shoved over (x = -DeckHalfWidth).
        public const float GangwayAft = -0.6f;
        public const float GangwayFore = 1.6f;
        public static readonly Vector3 RaftStart = new Vector3(-6.4f, 0f, 0.5f);  // y comes from the sea
        public static readonly Vector3 RaftEnd = new Vector3(-13f, 0f, 2.5f);
        public static readonly Vector2 RaftSize = new Vector2(3.6f, 3.0f);        // x, z

        public static readonly Vector3 PlayerStart = new Vector3(0f, 0.05f, 5.4f);

        /// Where loose items can spawn, per zone. y is the surface they sit on.
        public static Vector3[] SpawnPoints(Zone z)
        {
            switch (z)
            {
                case Zone.Deck: return new[] { V(-3.1f, 0, 5.6f), V(3.1f, 0, 5.2f), V(3.2f, 0, 2.2f), V(-3.2f, 0, -3.4f), V(-2.6f, 0, 3.4f), V(1.9f, 0, -3.8f) };
                case Zone.Mast: return new[] { V(-0.9f, 0, -2.3f), V(0.9f, 0, -2.4f) };
                case Zone.Galley: return new[] { V(-2.6f, 0, 8.2f), V(2.6f, 0, 8.2f), V(-1.9f, 0, 10.2f), V(1.9f, 0, 10.2f), V(0f, 0, 10.8f) };
                case Zone.Stern: return new[] { V(-3.0f, 0, -6.6f), V(-3.0f, 0, -9.0f), V(3.0f, 0, -9.0f), V(1.6f, 0, -11.6f), V(-1.6f, 0, -11.6f) };
                default: return new[] { V(-2.6f, HoldFloorY, 5.2f), V(2.6f, HoldFloorY, 5.2f), V(-2.7f, HoldFloorY, 1.6f), V(2.7f, HoldFloorY, 1.6f), V(-2.4f, HoldFloorY, -3.2f), V(2.4f, HoldFloorY, -3.2f) };
            }
        }

        public static readonly Vector3 BellSpot = new Vector3(0f, HoldFloorY, -3.4f);

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    }
}
