using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>
    /// The fire, what lies on its stones, the stew, and how the shellfish are. FireWood and FireLit in LegState belong to it.
    /// No arrays, so that it is copied like a number.
    /// </summary>
    public struct FireState
    {
        /// Flat stones to lay food on. / Shellfish there can be. / Places they grow, two for each kind.
        public const int Stones = 4, Shells = 6, Beds = 4;
        /// How far a thing on the stones is: Done when it is good, Burnt when it was left too long.
        public const byte Done = 100, Burnt = 200;

        /// There is one, or what is left of it. In the island's own space, on the ground.
        public bool Laid; public Vector3 At;
        /// A byte for each stone: the thing's number plus one, and how far it is.
        public uint On, Far;
        /// The pot over the fire, its number plus one, and the pot the stew is in, wherever that is.
        public byte Pot, StewIn;
        /// Helpings of stew, or things in the pot while it isn't done. / 0 .. Done. / Of more than one thing: it lasts longer.
        public byte Stew, StewFar; public bool Rich;
        /// Four bits for each shellfish: helpings left, and 8 if it is cooked. / Burnt: a bit for each fish, then for each shellfish.
        public uint Shell; public ushort Black;
        /// What still grows on each bed, a byte each.
        public uint Grows;

        static int Get(uint v, int i) => (int)(v >> i * 8 & 255);
        static void Set(ref uint v, int i, int to) => v = v & ~(255u << i * 8) | (uint)Mathf.Clamp(to, 0, 255) << i * 8;
        /// The number of the thing on this stone, or -1.
        public int Thing(int stone) => Get(On, stone) - 1;
        public int FarOn(int stone) => Get(Far, stone);
        internal void Lay(int stone, int number, int far) { Set(ref On, stone, number + 1); Set(ref Far, stone, far); }
        public int GrowsOn(int bed) => Get(Grows, bed);
        internal void SetGrows(int bed, int n) => Set(ref Grows, bed, n);

        public int Helpings(int shell) => (int)(Shell >> shell * 4 & 7);
        public bool Cooked(int shell) => (Shell >> shell * 4 & 8) != 0;
        internal void SetShell(int shell, int helpings, bool cooked) => Shell = Shell & ~(15u << shell * 4) | (uint)(Mathf.Clamp(helpings, 0, 7) | (cooked ? 8 : 0)) << shell * 4;

        static int Bit(int number) { int f = ItemCatalog.FishSlot(number); return f >= 0 ? f : ItemCatalog.ShellSlot(number) is int s && s >= 0 ? ItemCatalog.Fishes + s : -1; }
        public bool IsBlack(int number) { int b = Bit(number); return b >= 0 && (Black >> b & 1) != 0; }
        internal void SetBlack(int number, bool on) { int b = Bit(number); if (b < 0) return; if (on) Black |= (ushort)(1 << b); else Black &= (ushort)~(1 << b); }

        /// The stew in this pot is done.
        public bool Ready(int pot) => StewIn == pot + 1 && Stew > 0 && StewFar >= Done;
        /// Helpings of this thing that can be eaten as it is, or -1 if it isn't one of these.
        public int Left(int number)
        {
            int s = ItemCatalog.ShellSlot(number); if (s >= 0) return ItemCatalog.ShellKindOf(s) == ShellKind.Oysters || Cooked(s) || IsBlack(number) ? Helpings(s) : 0;
            return ItemCatalog.Numbered(number)?.Id == "pot" ? Ready(number) ? Stew : 0 : -1;
        }
    }

    /// <summary>What the fire does, in numbers.</summary>
    public static class FireRules
    {
        /// Seconds one piece of driftwood burns, and the most there is room for.
        public const float LogBurns = 150f; public const int MostWood = 5;
        /// Good food stays good this long on the stones. / A stew takes this long, and doesn't burn.
        public const float Grace = 25f, StewSeconds = 20f;
        /// Seconds to light it: from a burning lantern, or with bare hands and two sticks.
        public const float FromLamp = 1.2f, ByHand = 5f;
        /// One helping of stew. / What several things together are worth more than one by one. / Seconds each helping of that holds hunger off, how far, and at most.
        public const float StewFeeds = 0.7f, Together = 1.3f, Holds = 240f, HoldsBack = 0.35f, HoldsMost = 900f; public const int MostStew = 8;
        /// Handfuls on a bed, and seconds until another has grown.
        public const float Regrows = 240f;
        public static int Full(ShellKind k) => k == ShellKind.Oysters ? 3 : 4;

        // Raw a little, or nothing where it needs the fire; cooked a lot more. Each has two helpings.
        public const int Helpings = 2;
        public static float Feeds(ShellKind k, bool cooked, bool black) => black ? k == ShellKind.Oysters ? 0.2f : 0.15f : k == ShellKind.Oysters ? cooked ? 0.45f : 0.2f : !cooked ? 0f : k == ShellKind.Mussels ? 0.5f : 0.8f;

        /// Seconds on the stones until it is good, or 0 if it isn't for the fire.
        public static float Cooks(string id)
        {
            switch (id) { case "fish_silver": case "mussels": return 8f; case "oysters": return 7f; case "fish_snapper": return 11f; case "crab": return 14f; case "fish_tunny": return 18f; default: return 0f; }
        }

        /// Which bed a spot of the island is, or -1: the beds are its pools and oyster rocks in the order they are in.
        public static int BedOf(IslandShape s, int spot, out ShellKind kind)
        {
            kind = s.Spots[spot].Kind == SpotKind.Pools ? ShellKind.Mussels : ShellKind.Oysters; int n = 0;
            for (int i = 0; i <= spot; i++) if (s.Spots[i].Kind == SpotKind.Pools || s.Spots[i].Kind == SpotKind.Oysters) { if (i == spot) return n < FireState.Beds ? n : -1; n++; }
            return -1;
        }

        /// Dry, level enough, and nothing growing there. at: in the island's own space, on the feet's level.
        public static bool Fits(IslandShape s, Vector3 at)
        {
            if (s.Under != null && s.Under.Holds(at, 0.6f)) return at.y > 0.5f && s.Under.Rock(new Vector3(at.x, s.Under.Floor(at.x, at.z) + 0.9f, at.z)) < -0.75f;
            float h = s.Height(at.x, at.z); if (h < 0.55f || Mathf.Abs(h - at.y) > 0.6f || s.Slope(at.x, at.z) > 17f || s.Blocks(at.x, at.z, 0.7f)) return false;
            foreach (var p in s.Props) { float t = LegShore.Thick(p); if (t > 0f && Chart2.Dist(new Vector2(p.At.x, p.At.z), new Vector2(at.x, at.z)) < t + 0.65f) return false; }
            foreach (var p in s.Spots) if (p.Kind == SpotKind.Crabbing && Chart2.Dist(new Vector2(p.At.x, p.At.z), new Vector2(at.x, at.z)) < 1.8f) return false; // the crabs were there first
            return true;
        }
        public static float Ground(IslandShape s, Vector3 at) => s.Under != null && s.Under.Holds(at, 0.6f) ? s.Under.Floor(at.x, at.z) : s.Height(at.x, at.z);

        /// Where a stone's top is, from the middle of the fire, and where the pot stands.
        public static Vector3 Stone(int i) { float a = i * 90f * Mathf.Deg2Rad; return new Vector3(Mathf.Sin(a) * 0.5f, 0.16f, Mathf.Cos(a) * 0.5f); }
        public static readonly Vector3 PotAt = new Vector3(0f, 0.23f, 0f);
    }
}
