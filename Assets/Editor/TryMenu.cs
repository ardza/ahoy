using UnityEditor;

namespace Ahoy.EditorTools
{
    /// <summary>Ahoy > Try. Ticks for what isn't finished, in place of -try on the command line. They count from the next Play and are gone when Unity is closed.</summary>
    static class TryMenu
    {
        const string Fishing = "Ahoy/Try/Fishing", Shark = "Ahoy/Try/Shark", Island = "Ahoy/Try/Bigger island", Cave = "Ahoy/Try/Bigger island with a cave";
        static bool Has(Trial t) => (SessionState.GetInt(Trying.Ticks, 0) & (int)t) != 0;
        static void Flip(Trial t) => SessionState.SetInt(Trying.Ticks, SessionState.GetInt(Trying.Ticks, 0) ^ (int)t);
        static bool Show(string item, Trial t) { Menu.SetChecked(item, Has(t)); return !EditorApplication.isPlayingOrWillChangePlaymode; }

        [MenuItem(Fishing, priority = 40)] static void FlipFishing() => Flip(Trial.Fishing);
        [MenuItem(Fishing, true)] static bool ShowFishing() => Show(Fishing, Trial.Fishing);
        [MenuItem(Shark, priority = 41)] static void FlipShark() => Flip(Trial.Shark);
        [MenuItem(Shark, true)] static bool ShowShark() => Show(Shark, Trial.Shark);
        [MenuItem(Island, priority = 42)] static void FlipIsland() => Flip(Trial.Island);
        [MenuItem(Island, true)] static bool ShowIsland() => Show(Island, Trial.Island);
        [MenuItem(Cave, priority = 43)] static void FlipCave() => Flip(Trial.Cave);
        [MenuItem(Cave, true)] static bool ShowCave() => Show(Cave, Trial.Cave);
    }
}
