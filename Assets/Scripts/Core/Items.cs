using System.Collections.Generic;
using UnityEngine;

namespace Ahoy
{
    public enum ItemSize { Pocket, Small, Big, Heavy }

    public sealed class ItemDef
    {
        public string Id;
        public string Name;
        public ItemSize Size;
        public Zone Zone;
        public bool Sinks;
        /// Box used for the collider and for the grey-box stand-in, metres.
        public Vector3 Bounds;
        public Color Tint;
        /// The model to use while there is none of its own, by its whole name.
        public string Model;
        /// One short line for the haul screen: what it will let you do.
        public string Use;

        public int Hands => Size == ItemSize.Pocket ? 0 : Size == ItemSize.Small ? 1 : 2;
        public int Load => Size == ItemSize.Pocket ? 0 : Size == ItemSize.Small ? 1 : Size == ItemSize.Big ? 2 : 4;
        public float Speed => Size == ItemSize.Big ? 0.7f : Size == ItemSize.Heavy ? 0.45f : 1f;
        public float ThrowRange => Size == ItemSize.Big ? 6f : Size == ItemSize.Heavy ? 2f : 12f;
        public float Mass => Size == ItemSize.Pocket ? 0.5f : Size == ItemSize.Small ? 2f : Size == ItemSize.Big ? 12f : 45f;
    }

    /// What is aboard the ship every run: 27 things, more than anyone can save in a minute. Model for each is Resources/Models/item_{Id}.
    public enum ShellKind : byte { Oysters, Mussels, Crab }

    public static class ItemCatalog
    {
        /// How many pieces of driftwood there can be. They aren't from the ship, and their numbers follow on from All.
        public const int Driftwood = 5;
        public static readonly ItemDef Log = I("driftwood", "Driftwood", ItemSize.Big, Zone.Deck, false, 1.6f, 0.4f, 0.5f, "a08a70", "");
        /// Old things somebody left in a hut ashore. They do what the ship's own do, so they share their ids; their numbers follow on from the driftwood.
        public static readonly ItemDef[] Old =
        {
            I("rope", "Old rope", ItemSize.Small, Zone.Deck, false, 0.5f, 0.22f, 0.5f, "a58d68", ""), I("saw", "Rusty saw", ItemSize.Small, Zone.Hold, true, 0.2f, 0.08f, 0.78f, "8a6a52", ""),
            I("pot", "Dented pot", ItemSize.Small, Zone.Galley, true, 0.48f, 0.34f, 0.42f, "3f4347", ""), I("blanket", "Threadbare blanket", ItemSize.Small, Zone.Berth, false, 0.5f, 0.2f, 0.4f, "7d8a5c", ""),
            I("rum", "Rum jug", ItemSize.Small, Zone.Galley, false, 0.3f, 0.4f, 0.3f, "a8692f", ""),
        };
        // For fishing: docs/fishing.md. Their numbers follow on from the old things, and none of them is about unless Fishing is on. The hooks lie on
        // the ship or the beach, the branches under the trees; the pole and the fish are made as they are wanted, so many of each kind at a time.
        public static readonly ItemDef Hooks = I("hooks", "Hooks and line", ItemSize.Pocket, Zone.Deck, false, 0.16f, 0.08f, 0.16f, "c8bfa2", "Half a fishing pole");
        static readonly ItemDef Branch = I("branch", "Long branch", ItemSize.Small, Zone.Deck, false, 0.12f, 0.1f, 1.9f, "7a5a3c", ""), PoleDef = I("pole", "Fishing pole", ItemSize.Small, Zone.Deck, false, 0.08f, 0.08f, 2.1f, "73502f", ""),
            Silver = I("fish_silver", "Silver fish", ItemSize.Small, Zone.Deck, false, 0.08f, 0.12f, 0.32f, "9eadb8", ""), Snapper = I("fish_snapper", "Red snapper", ItemSize.Small, Zone.Deck, false, 0.13f, 0.24f, 0.5f, "b84d3d", ""),
            Tunny = I("fish_tunny", "Tunny", ItemSize.Big, Zone.Deck, false, 0.3f, 0.4f, 1.3f, "293a4d", "");
        public static readonly ItemDef[] Tackle = { Hooks, Branch, Branch, Branch, PoleDef, Silver, Silver, Silver, Snapper, Snapper, Tunny };
        // From the shore: docs/island-life.md. Two of each may be about at a time, and none is unless the fire is on.
        static readonly ItemDef Oysters = I("oysters", "Oysters", ItemSize.Small, Zone.Deck, false, 0.24f, 0.12f, 0.2f, "6f7480", ""), Mussels = I("mussels", "Mussels", ItemSize.Small, Zone.Deck, false, 0.24f, 0.12f, 0.2f, "2f3a55", ""), Crab = I("crab", "Crab", ItemSize.Small, Zone.Deck, false, 0.34f, 0.14f, 0.24f, "8a5a3c", "");
        public static readonly ItemDef[] Shellfish = { Oysters, Oysters, Mussels, Mussels, Crab, Crab };
        // Made by hand, and what for: Sea/Making/Crafts.cs. None is unless LegMore.Making is on. The rope is as good as the ship's, so it shares its id.
        static readonly ItemDef Vine = I("vine", "Vines", ItemSize.Small, Zone.Deck, false, 0.42f, 0.16f, 0.42f, "5f7a35", "", "item_rope"), Twisted = I("rope", "Vine rope", ItemSize.Small, Zone.Deck, false, 0.5f, 0.22f, 0.5f, "8a8a52", ""),
            Spear = I("spear", "Spear", ItemSize.Small, Zone.Deck, false, 0.1f, 0.1f, 1.8f, "8a6a48", "", "item_branch"), Torch = I("torch", "Torch", ItemSize.Small, Zone.Deck, false, 0.12f, 0.7f, 0.12f, "6a4a2c", "");
        public static readonly ItemDef[] Made = { Vine, Vine, Twisted, Spear, Torch };
        public const int Vines = 2;
        public static int FirstVine => FirstShell + Shellfish.Length;
        /// Gives light, once it burns.
        public static bool Burns(string id) => id == "lantern" || id == "torch";
        // The map one draws oneself: docs/island-life.md. One of each, made as they are wanted.
        static readonly ItemDef Charcoal = I("charcoal", "Charcoal", ItemSize.Small, Zone.Deck, false, 0.12f, 0.06f, 0.22f, "26221f", ""), Bark = I("bark", "Sheet of bark", ItemSize.Small, Zone.Deck, false, 0.6f, 0.07f, 0.46f, "a5794f", ""), MapDef = I("map", "Map", ItemSize.Pocket, Zone.Deck, false, 0.54f, 0.03f, 0.52f, "e0cda2", "");
        public static readonly ItemDef[] Drawing = { Charcoal, Bark, MapDef };
        static int FirstDrawing => FirstVine + Made.Length;
        public static int CharcoalNumber => FirstDrawing; public static int BarkNumber => FirstDrawing + 1; public static int MapNumber => FirstDrawing + 2;
        public static int FirstShell => FirstTackle + Tackle.Length;
        /// Which of the places for shellfish this number is, or -1 if it isn't one. Two places for each kind.
        public static int ShellSlot(int number) => number >= FirstShell && number < FirstShell + Shellfish.Length ? number - FirstShell : -1;
        public static ShellKind ShellKindOf(int slot) => (ShellKind)(slot / 2);

        static int FirstTackle => All.Count + Driftwood + Old.Length;
        public static int HooksNumber => FirstTackle;
        public static int FirstBranch => FirstTackle + 1;
        public const int Branches = 3, Fishes = 6;
        public static int PoleNumber => FirstBranch + Branches;
        public static int FirstFish => PoleNumber + 1;
        /// Which of the places for fish this number is, or -1 if it isn't one.
        public static int FishSlot(int number) => number >= FirstFish && number < FirstFish + Fishes ? number - FirstFish : -1;
        public static bool IsFish(string id) => id != null && id.StartsWith("fish_", System.StringComparison.Ordinal);

        /// How many numbers there are.
        public static int Numbers => FirstDrawing + Drawing.Length;
        /// What a number stands for, for every number two PCs can speak of.
        public static ItemDef Numbered(int n) => n < 0 || n >= Numbers ? null : n < All.Count ? All[n] : n < All.Count + Driftwood ? Log : n < FirstTackle ? Old[n - All.Count - Driftwood] : n < FirstShell ? Tackle[n - FirstTackle] : n < FirstVine ? Shellfish[n - FirstShell] : n < FirstDrawing ? Made[n - FirstVine] : Drawing[n - FirstDrawing];
        /// Of something that lies on the ship.
        public static int NumberOf(ItemDef d) => d == Hooks ? HooksNumber : All.IndexOf(d);
        static List<ItemDef> _withHooks;
        /// What this run's ship carries.
        public static List<ItemDef> Cargo(bool fishing) { if (!fishing) return All; return _withHooks ??= new List<ItemDef>(All) { Hooks }; }

        public static readonly List<ItemDef> All = new List<ItemDef>
        {
            I("water", "Water cask", ItemSize.Big, Zone.Galley, false, 0.6f, 0.8f, 0.6f, "8c5630", "Fresh water for the raft"),
            I("hardtack", "Hardtack tin", ItemSize.Small, Zone.Galley, true, 0.35f, 0.25f, 0.35f, "b9a16b", "Food, and bait"),
            I("limes", "Net of limes", ItemSize.Pocket, Zone.Galley, false, 0.28f, 0.28f, 0.28f, "8fbf3f", "Perks a tired crew up"),
            I("hammer", "Hammer and nails", ItemSize.Small, Zone.Store, true, 0.45f, 0.2f, 0.25f, "7d858c", "Repairs that stay repaired"),
            I("lantern", "Lantern", ItemSize.Small, Zone.Hold, true, 0.3f, 0.45f, 0.3f, "ffb347", "See the waves, draw the fish"),
            I("rope", "Rope coil", ItemSize.Small, Zone.Deck, false, 0.5f, 0.22f, 0.5f, "c9a878", "Lash cargo, reach swimmers"),
            I("sailcloth", "Sailcloth", ItemSize.Big, Zone.Hold, false, 1.1f, 0.35f, 0.4f, "e6d3ae", "A sail, or shade"),
            I("oar", "Oar", ItemSize.Big, Zone.Deck, false, 0.25f, 0.12f, 2.2f, "c08a4a", "Steer, and discourage sharks"),
            I("keg", "Powder keg", ItemSize.Heavy, Zone.Store, true, 0.65f, 0.75f, 0.65f, "5d3622", "One very big bang"),
            I("pillow", "Pip's pillow", ItemSize.Small, Zone.Mast, false, 0.5f, 0.2f, 0.35f, "f0e6d2", "Plugs a leak. Matters to Pip"),
            I("portrait", "Portrait of the captain", ItemSize.Big, Zone.Stern, false, 0.9f, 1.15f, 0.1f, "d9921f", "A perfect raft board"),
            I("bell", "The Drowned Bell", ItemSize.Heavy, Zone.Store, true, 0.8f, 0.85f, 0.8f, "4f8f7a", "Better left alone"),
            I("spyglass", "Spyglass", ItemSize.Pocket, Zone.Mast, true, 0.12f, 0.12f, 0.5f, "b8863b", "Spot land and squalls early"),
            I("pot", "Cooking pot", ItemSize.Small, Zone.Galley, true, 0.48f, 0.34f, 0.42f, "3f4347", "Bails, boils and stews"),
            I("saw", "Saw", ItemSize.Small, Zone.Hold, true, 0.2f, 0.08f, 0.78f, "9aa1a6", "Turns flotsam into boards"),
            I("harpoon", "Harpoon", ItemSize.Big, Zone.Deck, false, 0.18f, 0.12f, 2.1f, "7c6a55", "Big fish, held at a distance"),
            I("cutlass", "Cutlass", ItemSize.Small, Zone.Stern, true, 0.18f, 0.1f, 0.9f, "c9b26a", "Cuts lines, worries sharks"),
            I("docbag", "Doc's bag", ItemSize.Small, Zone.Berth, false, 0.5f, 0.36f, 0.28f, "6e3b26", "Bandages, and what's left of the rum"),
            I("concertina", "Concertina", ItemSize.Small, Zone.Berth, false, 0.34f, 0.26f, 0.32f, "a8323a", "Crew work to a tune"),
            I("candlestick", "Silver candlestick", ItemSize.Small, Zone.Stern, true, 0.24f, 0.5f, 0.24f, "cfd6dc", "Very shiny. Lightning agrees"),
            I("hats", "Stack of four hats", ItemSize.Small, Zone.Berth, false, 0.46f, 0.46f, 0.46f, "33414f", "Sharks like hats"),
            I("spoon", "Spoon", ItemSize.Pocket, Zone.Galley, true, 0.12f, 0.06f, 0.4f, "b9bfc4", "It's a spoon"),
            I("blanket", "Wool blanket", ItemSize.Small, Zone.Berth, false, 0.5f, 0.2f, 0.4f, "7d8a5c", "Warms someone, or smothers a fire"),
            I("rum", "Rum jug", ItemSize.Small, Zone.Galley, false, 0.3f, 0.4f, 0.3f, "a8692f", "For wounds, cold nights and flames"),
            I("tar", "Tar bucket", ItemSize.Small, Zone.Store, true, 0.36f, 0.36f, 0.36f, "2a2522", "Seals cracks before they spread"),
            I("barrel", "Empty barrel", ItemSize.Big, Zone.Hold, false, 0.7f, 0.9f, 0.7f, "8f5f36", "Floats, and holds rain"),
            I("shovel", "Shovel", ItemSize.Small, Zone.Hold, true, 0.25f, 0.1f, 1.15f, "8b6a48", "Digs, and drives off sharks"),
        };

        public static ItemDef Get(string id) => All.Find(d => d.Id == id) ?? System.Array.Find(Tackle, d => d.Id == id) ?? System.Array.Find(Shellfish, d => d.Id == id) ?? System.Array.Find(Made, d => d.Id == id) ?? System.Array.Find(Drawing, d => d.Id == id);

        static ItemDef I(string id, string name, ItemSize s, Zone z, bool sinks, float x, float y, float d, string hex, string use, string model = null)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return new ItemDef { Id = id, Name = name, Size = s, Zone = z, Sinks = sinks, Bounds = new Vector3(x, y, d), Tint = c, Use = use, Model = model };
        }
    }
}
