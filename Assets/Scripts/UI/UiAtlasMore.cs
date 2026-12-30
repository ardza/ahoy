// Written by tools/ui/sprites.py. Do not edit by hand.
using System.Collections.Generic;

namespace Ahoy.UI
{
    /// Where each sprite sits in Resources/UI/atlas2.png: x, y (from the top), width, height, then slice borders left, bottom, right, top.
    public static class UiAtlasMore
    {
        public const int Width = 1024, Height = 2048;
        public static readonly Dictionary<string, int[]> Rects = new Dictionary<string, int[]>
        {
            ["item_shovel"] = new[] { 6, 6, 240, 240, 0, 0, 0, 0 },
            ["item_driftwood"] = new[] { 252, 6, 240, 240, 0, 0, 0, 0 },
            ["item_oysters"] = new[] { 498, 6, 240, 240, 0, 0, 0, 0 },
            ["item_mussels"] = new[] { 744, 6, 240, 240, 0, 0, 0, 0 },
            ["item_crab"] = new[] { 6, 252, 240, 240, 0, 0, 0, 0 },
            ["item_hooks"] = new[] { 252, 252, 240, 240, 0, 0, 0, 0 },
            ["item_branch"] = new[] { 498, 252, 240, 240, 0, 0, 0, 0 },
            ["item_pole"] = new[] { 744, 252, 240, 240, 0, 0, 0, 0 },
            ["item_charcoal"] = new[] { 6, 498, 240, 240, 0, 0, 0, 0 },
            ["item_bark"] = new[] { 252, 498, 240, 240, 0, 0, 0, 0 },
            ["item_map"] = new[] { 498, 498, 240, 240, 0, 0, 0, 0 },
            ["item_fish_silver"] = new[] { 744, 498, 240, 240, 0, 0, 0, 0 },
            ["item_fish_snapper"] = new[] { 6, 744, 240, 240, 0, 0, 0, 0 },
            ["item_fish_tunny"] = new[] { 252, 744, 240, 240, 0, 0, 0, 0 },
            ["kind_tools"] = new[] { 498, 744, 160, 160, 0, 0, 0, 0 },
            ["kind_weapons"] = new[] { 664, 744, 160, 160, 0, 0, 0, 0 },
            ["kind_keepsakes"] = new[] { 830, 744, 160, 160, 0, 0, 0, 0 },
            ["kind_food"] = new[] { 6, 990, 160, 160, 0, 0, 0, 0 },
            ["kind_building"] = new[] { 172, 990, 160, 160, 0, 0, 0, 0 },
            ["pad_down"] = new[] { 338, 990, 112, 112, 0, 0, 0, 0 },
        };
    }
}
