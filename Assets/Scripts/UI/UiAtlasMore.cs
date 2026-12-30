// Written by tools/ui/sprites.py. Do not edit by hand.
using System.Collections.Generic;

namespace Ahoy.UI
{
    /// Where each sprite sits in Resources/UI/atlas2.png: x, y (from the top), width, height, then slice borders left, bottom, right, top.
    public static class UiAtlasMore
    {
        public const int Width = 1024, Height = 512;
        public static readonly Dictionary<string, int[]> Rects = new Dictionary<string, int[]>
        {
            ["item_shovel"] = new[] { 6, 6, 240, 240, 0, 0, 0, 0 },
            ["item_driftwood"] = new[] { 252, 6, 240, 240, 0, 0, 0, 0 },
            ["kind_tools"] = new[] { 498, 6, 160, 160, 0, 0, 0, 0 },
            ["kind_weapons"] = new[] { 664, 6, 160, 160, 0, 0, 0, 0 },
            ["kind_keepsakes"] = new[] { 830, 6, 160, 160, 0, 0, 0, 0 },
            ["kind_food"] = new[] { 6, 252, 160, 160, 0, 0, 0, 0 },
            ["kind_building"] = new[] { 172, 252, 160, 160, 0, 0, 0, 0 },
            ["pad_down"] = new[] { 338, 252, 112, 112, 0, 0, 0, 0 },
        };
    }
}
