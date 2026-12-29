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
        /// One short line for the haul screen: what it will let you do.
        public string Use;

        public int Hands => Size == ItemSize.Pocket ? 0 : Size == ItemSize.Small ? 1 : 2;
        public int Load => Size == ItemSize.Pocket ? 0 : Size == ItemSize.Small ? 1 : Size == ItemSize.Big ? 2 : 4;
        public float Speed => Size == ItemSize.Big ? 0.7f : Size == ItemSize.Heavy ? 0.45f : 1f;
        public float ThrowRange => Size == ItemSize.Big ? 6f : Size == ItemSize.Heavy ? 2f : 12f;
        public float Mass => Size == ItemSize.Pocket ? 0.5f : Size == ItemSize.Small ? 2f : Size == ItemSize.Big ? 12f : 45f;
    }

    /// The first playable's items. Model for each is Resources/Models/item_{Id}.
    public static class ItemCatalog
    {
        public static readonly List<ItemDef> All = new List<ItemDef>
        {
            I("water", "Water cask", ItemSize.Big, Zone.Galley, false, 0.6f, 0.8f, 0.6f, "8c5630", "Fresh water for the raft"),
            I("hardtack", "Hardtack tin", ItemSize.Small, Zone.Galley, true, 0.35f, 0.25f, 0.35f, "b9a16b", "Food, and bait"),
            I("limes", "Net of limes", ItemSize.Pocket, Zone.Galley, false, 0.28f, 0.28f, 0.28f, "8fbf3f", "Perks a tired crew up"),
            I("hammer", "Hammer and nails", ItemSize.Small, Zone.Hold, true, 0.45f, 0.2f, 0.25f, "7d858c", "Repairs that stay repaired"),
            I("lantern", "Lantern", ItemSize.Small, Zone.Hold, true, 0.3f, 0.45f, 0.3f, "ffb347", "See the waves, draw the fish"),
            I("rope", "Rope coil", ItemSize.Small, Zone.Deck, false, 0.5f, 0.22f, 0.5f, "c9a878", "Lash cargo, reach swimmers"),
            I("sailcloth", "Sailcloth", ItemSize.Big, Zone.Hold, false, 1.1f, 0.35f, 0.4f, "e6d3ae", "A sail, or shade"),
            I("oar", "Oar", ItemSize.Big, Zone.Deck, false, 0.25f, 0.12f, 2.2f, "c08a4a", "Steer, and discourage sharks"),
            I("keg", "Powder keg", ItemSize.Heavy, Zone.Hold, true, 0.65f, 0.75f, 0.65f, "5d3622", "One very big bang"),
            I("pillow", "Pip's pillow", ItemSize.Small, Zone.Mast, false, 0.5f, 0.2f, 0.35f, "f0e6d2", "Plugs a leak. Matters to Pip"),
            I("portrait", "Portrait of the captain", ItemSize.Big, Zone.Stern, false, 0.9f, 1.15f, 0.1f, "d9921f", "A perfect raft board"),
            I("bell", "The Drowned Bell", ItemSize.Heavy, Zone.Hold, true, 0.8f, 0.85f, 0.8f, "4f8f7a", "Better left alone"),
        };

        public static ItemDef Get(string id) => All.Find(d => d.Id == id);

        static ItemDef I(string id, string name, ItemSize s, Zone z, bool sinks, float x, float y, float d, string hex, string use)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return new ItemDef { Id = id, Name = name, Size = s, Zone = z, Sinks = sinks, Bounds = new Vector3(x, y, d), Tint = c, Use = use };
        }
    }
}
