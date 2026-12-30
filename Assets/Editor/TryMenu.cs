using UnityEditor;

namespace Ahoy.EditorTools
{
    /// <summary>Ahoy > Try. Ticks for what isn't finished, in place of -try on the command line. They count from the next Play and are gone when Unity is closed.</summary>
    static class TryMenu
    {
        const string AtSea = "Ahoy/Try/Start at sea", Ashore = "Ahoy/Try/Start at the island";
        const string Fishing = "Ahoy/Try/Fishing", Shark = "Ahoy/Try/Shark", Cave = "Ahoy/Try/Cave on the island", Fire = "Ahoy/Try/Fire and cooking", Crabs = "Ahoy/Try/Crabs and the fire", Making = "Ahoy/Try/Making things by hand", SailOn = "Ahoy/Try/Sail on to a second island";
        static bool Has(Trial t) => (SessionState.GetInt(Trying.Ticks, 0) & (int)t) != 0;
        static void Flip(Trial t) => SessionState.SetInt(Trying.Ticks, SessionState.GetInt(Trying.Ticks, 0) ^ (int)t);
        static bool Show(string item, Trial t) { Menu.SetChecked(item, Has(t)); return !EditorApplication.isPlayingOrWillChangePlaymode; }

        [MenuItem(Ashore, priority = 20)] static void FlipAshore() => Flip(Trial.Ashore);
        [MenuItem(Ashore, true)] static bool ShowAshore() => Show(Ashore, Trial.Ashore);
        [MenuItem(AtSea, priority = 21)] static void FlipAtSea() => Flip(Trial.AtSea);
        [MenuItem(AtSea, true)] static bool ShowAtSea() => Show(AtSea, Trial.AtSea);
        [MenuItem(Fishing, priority = 40)] static void FlipFishing() => Flip(Trial.Fishing);
        [MenuItem(Fishing, true)] static bool ShowFishing() => Show(Fishing, Trial.Fishing);
        [MenuItem(Shark, priority = 41)] static void FlipShark() => Flip(Trial.Shark);
        [MenuItem(Shark, true)] static bool ShowShark() => Show(Shark, Trial.Shark);
        [MenuItem(Cave, priority = 43)] static void FlipCave() => Flip(Trial.Cave);
        [MenuItem(Cave, true)] static bool ShowCave() => Show(Cave, Trial.Cave);
        [MenuItem(Fire, priority = 44)] static void FlipFire() => Flip(Trial.Fire);
        [MenuItem(Fire, true)] static bool ShowFire() => Show(Fire, Trial.Fire);
        [MenuItem(Crabs, priority = 45)] static void FlipCrabs() => Flip(Trial.Crabs);
        [MenuItem(Crabs, true)] static bool ShowCrabs() => Show(Crabs, Trial.Crabs);
        [MenuItem(Making, priority = 46)] static void FlipMaking() => Flip(Trial.Making);
        [MenuItem(Making, true)] static bool ShowMaking() => Show(Making, Trial.Making);
        [MenuItem(SailOn, priority = 47)] static void FlipSailOn() => Flip(Trial.SailOn);
        [MenuItem(SailOn, true)] static bool ShowSailOn() => Show(SailOn, Trial.SailOn);
    }
}
