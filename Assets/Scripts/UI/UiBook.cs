// Written by tools/ui/sprites.py. Do not edit by hand.
using System.Collections.Generic;

namespace Ahoy.UI
{
    /// Where each sprite sits in Resources/UI/book.png: x, y (from the top), width, height, then slice borders left, bottom, right, top.
    public static class UiBook
    {
        public const int Width = 2048, Height = 1024;
        public static readonly Dictionary<string, int[]> Rects = new Dictionary<string, int[]>
        {
            ["book"] = new[] { 6, 6, 1000, 640, 0, 0, 0, 0 },
            ["book_corner"] = new[] { 1012, 6, 300, 300, 0, 0, 0, 0 },
            ["sketch_branch"] = new[] { 1318, 6, 128, 128, 0, 0, 0, 0 },
            ["sketch_hooks"] = new[] { 1318, 140, 128, 128, 0, 0, 0, 0 },
            ["sketch_pole"] = new[] { 1452, 6, 128, 128, 0, 0, 0, 0 },
            ["sketch_driftwood"] = new[] { 1452, 140, 128, 128, 0, 0, 0, 0 },
            ["sketch_fire"] = new[] { 1586, 6, 128, 128, 0, 0, 0, 0 },
            ["sketch_pot"] = new[] { 1586, 140, 128, 128, 0, 0, 0, 0 },
            ["sketch_fish_silver"] = new[] { 1720, 6, 128, 128, 0, 0, 0, 0 },
            ["sketch_limes"] = new[] { 1720, 140, 128, 128, 0, 0, 0, 0 },
            ["sketch_stew"] = new[] { 1854, 6, 128, 128, 0, 0, 0, 0 },
            ["sketch_vine"] = new[] { 1854, 140, 128, 128, 0, 0, 0, 0 },
            ["sketch_rope"] = new[] { 6, 652, 128, 128, 0, 0, 0, 0 },
            ["sketch_sailcloth"] = new[] { 140, 652, 128, 128, 0, 0, 0, 0 },
            ["sketch_barrel"] = new[] { 274, 652, 128, 128, 0, 0, 0, 0 },
            ["sketch_rain_catcher"] = new[] { 408, 652, 128, 128, 0, 0, 0, 0 },
            ["sketch_tar"] = new[] { 542, 652, 128, 128, 0, 0, 0, 0 },
            ["sketch_tarred_patch"] = new[] { 676, 652, 128, 128, 0, 0, 0, 0 },
            ["sketch_float"] = new[] { 810, 652, 128, 128, 0, 0, 0, 0 },
            ["sketch_oar"] = new[] { 944, 652, 128, 128, 0, 0, 0, 0 },
            ["sketch_blanket"] = new[] { 1078, 652, 128, 128, 0, 0, 0, 0 },
            ["sketch_blanket_sail"] = new[] { 1212, 652, 128, 128, 0, 0, 0, 0 },
            ["sketch_shark_lure"] = new[] { 1346, 652, 128, 128, 0, 0, 0, 0 },
            ["sketch_cutlass"] = new[] { 1480, 652, 128, 128, 0, 0, 0, 0 },
            ["sketch_spear"] = new[] { 1614, 652, 128, 128, 0, 0, 0, 0 },
            ["sketch_torch"] = new[] { 1748, 652, 128, 128, 0, 0, 0, 0 },
            ["sketch_hammer"] = new[] { 1882, 652, 128, 128, 0, 0, 0, 0 },
            ["sketch_pillow"] = new[] { 6, 786, 128, 128, 0, 0, 0, 0 },
            ["sketch_lashing"] = new[] { 140, 786, 128, 128, 0, 0, 0, 0 },
            ["sketch_lashed_log"] = new[] { 274, 786, 128, 128, 0, 0, 0, 0 },
            ["sketch_nailed_board"] = new[] { 408, 786, 128, 128, 0, 0, 0, 0 },
            ["sketch_nailed_plank"] = new[] { 542, 786, 128, 128, 0, 0, 0, 0 },
            ["sketch_tarred_seam"] = new[] { 676, 786, 128, 128, 0, 0, 0, 0 },
            ["sketch_stuffed_leak"] = new[] { 810, 786, 128, 128, 0, 0, 0, 0 },
            ["sketch_pillow_leak"] = new[] { 944, 786, 128, 128, 0, 0, 0, 0 },
            ["sketch_fresh_log"] = new[] { 1078, 786, 128, 128, 0, 0, 0, 0 },
            ["sketch_laid_log"] = new[] { 1212, 786, 128, 128, 0, 0, 0, 0 },
            ["sketch_tied_logs"] = new[] { 1346, 786, 128, 128, 0, 0, 0, 0 },
            ["sketch_bailing"] = new[] { 1480, 786, 128, 128, 0, 0, 0, 0 },
            ["sketch_bailing_hands"] = new[] { 1614, 786, 128, 128, 0, 0, 0, 0 },
            ["book_plus"] = new[] { 1268, 312, 44, 44, 0, 0, 0, 0 },
            ["book_to"] = new[] { 1186, 312, 76, 44, 0, 0, 0, 0 },
            ["book_ring"] = new[] { 1012, 312, 168, 156, 0, 0, 0, 0 },
        };
    }
}
