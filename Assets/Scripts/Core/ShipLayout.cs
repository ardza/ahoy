using UnityEngine;

namespace Ahoy
{
    public enum Zone { Deck, Mast, Galley, Stern, Hold, Berth, Store }

    /// <summary>
    /// The one place ship measurements live. Metres, ship space: +Z bow, +X starboard, +Y up,
    /// origin on the main deck. The ship never moves; the world tilts around it (see ShipMotion).
    /// The tables in docs/build-contract.md and docs/ship-v2.md mirror these numbers for the model scripts.
    /// </summary>
    /// <summary>
    /// The size of the raft they have now. The ship's own is ShipLayout.RaftSize; one built ashore is as wide as it has logs. Every rule that asks how far her edge
    /// is asks here, on every PC. Set from RaftFrame alone.
    /// </summary>
    public static class RaftNow
    {
        /// A piece of driftwood, lying along her. / The size of the ship's raft over this one.
        public const float LogWide = 0.5f, LogLong = 1.6f;
        /// Of how many logs she is, or 0 for the ship's raft.
        public static int Logs { get; private set; }
        public static Vector2 Deck { get; private set; } = new Vector2(3.6f, 3.0f);
        public static Vector2 Scale => new Vector2(Deck.x / ShipLayout.RaftSize.x, Deck.y / ShipLayout.RaftSize.y);
        public static void Set(int logs) { if (logs == Logs) return; Logs = logs; Deck = logs == 0 ? ShipLayout.RaftSize : new Vector2(logs * LogWide, LogLong); }
    }

    public static class ShipLayout
    {
        // Main deck, y = 0
        public const float DeckHalfWidth = 4f;
        public const float DeckAft = -9f;
        public const float DeckFore = 7f;
        public const float RailHeight = 1f;

        // Stern: cabin at deck level, quarterdeck on its roof
        public const float SternAft = -17f;
        public const float QuarterdeckY = 2.8f;
        public const float DoorWidth = 1.5f;
        public const float DoorHeight = 2.2f;
        /// Stairs up the starboard side from the main deck to the quarterdeck.
        public static readonly Vector3 SternStairsBottom = new Vector3(3.2f, 0f, -5.2f);
        public static readonly Vector3 SternStairsTop = new Vector3(3.2f, QuarterdeckY, -9f);
        public const float StairsWidth = 1.3f;

        // Galley under the foredeck, door at z = DeckFore
        public const float GalleyFore = 11.5f;
        public const float BowTip = 14f;
        public const float ForedeckY = 2.5f;
        public const float GalleyHalfWidthAft = 3.8f;
        public const float GalleyHalfWidthFore = 2.2f;

        // Below deck, bow to stern: berth, hold, store. One floor, and a bulkhead with an opening between each.
        public const float HoldFloorY = -2.8f;
        public const float HoldAft = -3.6f;
        public const float HoldFore = 6.5f;
        public const float HoldHalfWidth = 3.4f;
        public const float BerthAft = 6.7f;
        public const float BerthFore = 11f;
        public const float BerthHalfWidthAft = 3f;
        public const float BerthHalfWidthFore = 1.8f;
        public const float StoreAft = -8.5f;
        public const float StoreFore = -3.8f;
        public const float BerthDoorWidth = 1.5f;
        /// Wide enough to pass either side of the mast's foot.
        public const float StoreDoorWidth = 3f;
        public const float BulkheadDoorHeight = 2.1f;
        /// Hatch opening in the main deck.
        public static readonly Rect Hatch = Rect.MinMaxRect(-1.1f, 0f, 1.1f, 3.6f); // x, z
        /// Steep stairs: top at the fore end of the hatch, bottom at its aft end.
        public static readonly Vector3 HoldStairsTop = new Vector3(0f, 0f, 3.6f);
        public static readonly Vector3 HoldStairsBottom = new Vector3(0f, HoldFloorY, 0.2f);

        /// The second way down, into the store: port side, aft of the mast. These stairs hold.
        public static readonly Rect AftHatch = Rect.MinMaxRect(-2.9f, -7.6f, -1.3f, -4.6f); // x, z
        public static readonly Vector3 AftStairsTop = new Vector3(-2.1f, 0f, -7.6f);
        public static readonly Vector3 AftStairsBottom = new Vector3(-2.1f, HoldFloorY, -4.9f);

        /// Inside one of the rooms below deck, seen from above. `grow` widens them, and closes the bulkheads between.
        public static bool Below(float x, float z, float grow = 0f)
        {
            if (z < StoreAft - grow || z > BerthFore + grow) return false;
            float half = z > HoldFore ? Mathf.Lerp(BerthHalfWidthAft, BerthHalfWidthFore, Mathf.InverseLerp(BerthAft, BerthFore, z)) : HoldHalfWidth;
            if (Mathf.Abs(x) > half + grow) return false;
            if (z > HoldFore + grow && z < BerthAft - grow) return Mathf.Abs(x) < BerthDoorWidth * 0.5f + grow;
            if (z > StoreFore + grow && z < HoldAft - grow) return Mathf.Abs(x) < StoreDoorWidth * 0.5f + grow;
            return true;
        }

        // Mast
        public static readonly Vector3 MastBase = new Vector3(0f, 0f, -3f);
        public const float MastHeight = 11f;
        public const float MastRadius = 0.32f;
        public static readonly Vector3 PipPerch = new Vector3(0f, 4.6f, -2.55f);
        /// Stand near here to catch Pip.
        public static readonly Vector3 PipCatchSpot = new Vector3(0f, 0f, -1.6f);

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
                case Zone.Deck: return new[] { V(-3.1f, 0, 5.6f), V(3.1f, 0, 5.2f), V(3.2f, 0, 2.2f), V(-2.6f, 0, 3.4f), V(-3.2f, 0, -2.8f), V(1.9f, 0, -7.4f), V(0.7f, 0, -5.6f) };
                case Zone.Mast: return new[] { V(-0.9f, 0, -3.3f), V(0.9f, 0, -3.4f), V(-0.7f, 0, -4.2f) };
                case Zone.Galley: return new[] { V(-2.6f, 0, 8.2f), V(2.4f, 0, 8.0f), V(-1.9f, 0, 10.2f), V(1.5f, 0, 10.3f), V(0f, 0, 10.8f), V(-1.0f, 0, 8.9f), V(1.0f, 0, 9.4f), V(0f, 0, 9.9f) };
                // The last four are up on the quarterdeck.
                case Zone.Stern: return new[] { V(-2.8f, 0, -11.1f), V(-3.0f, 0, -13.0f), V(3.0f, 0, -13.0f), V(1.6f, 0, -15.6f), V(-1.6f, 0, -15.6f), V(-2.6f, QuarterdeckY, -16f), V(2.4f, QuarterdeckY, -16f), V(-3.0f, QuarterdeckY, -12.8f), V(0f, QuarterdeckY, -16.3f) };
                case Zone.Berth: return new[] { V(-1.6f, HoldFloorY, 7.5f), V(1.35f, HoldFloorY, 7.4f), V(-1.4f, HoldFloorY, 8.8f), V(1.35f, HoldFloorY, 8.8f), V(-0.7f, HoldFloorY, 9.9f), V(0.7f, HoldFloorY, 9.8f) };
                case Zone.Store: return new[] { V(1.35f, HoldFloorY, -5.5f), V(2.3f, HoldFloorY, -6.3f), V(0.2f, HoldFloorY, -7.35f), V(0.6f, HoldFloorY, -6.0f), V(-0.7f, HoldFloorY, -7.3f) };
                default: return new[] { V(-2.6f, HoldFloorY, 5.0f), V(2.6f, HoldFloorY, 5.0f), V(-2.4f, HoldFloorY, 1.6f), V(2.5f, HoldFloorY, 1.6f), V(-2.15f, HoldFloorY, -2.2f), V(2.3f, HoldFloorY, -2.2f), V(1.5f, HoldFloorY, -1.4f) };
            }
        }

        public static readonly Vector3 BellSpot = new Vector3(1.6f, HoldFloorY, -7.4f);

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    }
}
