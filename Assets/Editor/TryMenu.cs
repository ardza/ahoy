using UnityEditor;

namespace Ahoy.EditorTools
{
    /// <summary>Ahoy > Try. Ticks for a quicker way in and for leaving things out, in place of -try on the command line. They count from the next Play and are gone when Unity is closed.</summary>
    static class TryMenu
    {
        const string AtSea = "Ahoy/Try/Start at sea", Ashore = "Ahoy/Try/Start at the island", Shark = "Ahoy/Try/Shark in every crossing", W = "Ahoy/Try/Without/";
        static bool Has(Trial t) => ((uint)SessionState.GetInt(Trying.Ticks, 0) & (uint)t) != 0;
        static void Flip(Trial t) => SessionState.SetInt(Trying.Ticks, (int)((uint)SessionState.GetInt(Trying.Ticks, 0) ^ (uint)t));
        static bool Show(string item, Trial t) { Menu.SetChecked(item, Has(t)); return !EditorApplication.isPlayingOrWillChangePlaymode; }

        [MenuItem(Ashore, priority = 20)] static void FlipAshore() => Flip(Trial.Ashore);
        [MenuItem(Ashore, true)] static bool ShowAshore() => Show(Ashore, Trial.Ashore);
        [MenuItem(AtSea, priority = 21)] static void FlipAtSea() => Flip(Trial.AtSea);
        [MenuItem(AtSea, true)] static bool ShowAtSea() => Show(AtSea, Trial.AtSea);
        [MenuItem(Shark, priority = 22)] static void FlipShark() => Flip(Trial.Shark);
        [MenuItem(Shark, true)] static bool ShowShark() => Show(Shark, Trial.Shark);

        [MenuItem(W + "Fishing", priority = 40)] static void OutFishing() => Flip(Trying.Off(Trial.Fishing));
        [MenuItem(W + "Fishing", true)] static bool IsOutFishing() => Show(W + "Fishing", Trying.Off(Trial.Fishing));
        [MenuItem(W + "Shark", priority = 41)] static void OutShark() => Flip(Trying.Off(Trial.Shark));
        [MenuItem(W + "Shark", true)] static bool IsOutShark() => Show(W + "Shark", Trying.Off(Trial.Shark));
        [MenuItem(W + "The bigger island", priority = 42)] static void OutIsland() => Flip(Trying.Off(Trial.Island));
        [MenuItem(W + "The bigger island", true)] static bool IsOutIsland() => Show(W + "The bigger island", Trying.Off(Trial.Island));
        [MenuItem(W + "The cave", priority = 43)] static void OutCave() => Flip(Trying.Off(Trial.Cave));
        [MenuItem(W + "The cave", true)] static bool IsOutCave() => Show(W + "The cave", Trying.Off(Trial.Cave));
        [MenuItem(W + "Fire, crabs and the map", priority = 44)] static void OutFire() => Flip(Trying.Off(Trial.Fire));
        [MenuItem(W + "Fire, crabs and the map", true)] static bool IsOutFire() => Show(W + "Fire, crabs and the map", Trying.Off(Trial.Fire));
        [MenuItem(W + "Crabs", priority = 45)] static void OutCrabs() => Flip(Trying.Off(Trial.Crabs));
        [MenuItem(W + "Crabs", true)] static bool IsOutCrabs() => Show(W + "Crabs", Trying.Off(Trial.Crabs));
        [MenuItem(W + "Making things, the map and wear", priority = 46)] static void OutMaking() => Flip(Trying.Off(Trial.Making));
        [MenuItem(W + "Making things, the map and wear", true)] static bool IsOutMaking() => Show(W + "Making things, the map and wear", Trying.Off(Trial.Making));
        [MenuItem(W + "The map", priority = 47)] static void OutMap() => Flip(Trying.Off(Trial.Map));
        [MenuItem(W + "The map", true)] static bool IsOutMap() => Show(W + "The map", Trying.Off(Trial.Map));
        [MenuItem(W + "Wear, mending, losing and building the raft", priority = 48)] static void OutWear() => Flip(Trying.Off(Trial.Wear));
        [MenuItem(W + "Wear, mending, losing and building the raft", true)] static bool IsOutWear() => Show(W + "Wear and mending of the raft", Trying.Off(Trial.Wear));
        [MenuItem(W + "The second island", priority = 49)] static void OutSailOn() => Flip(Trying.Off(Trial.SailOn));
        [MenuItem(W + "The second island", true)] static bool IsOutSailOn() => Show(W + "The second island", Trying.Off(Trial.SailOn));
        [MenuItem(W + "Hunger, falls and going down", priority = 50)] static void OutHurt() => Flip(Trying.Off(Trial.Hurt));
        [MenuItem(W + "Hunger, falls and going down", true)] static bool IsOutHurt() => Show(W + "Hunger, falls and going down", Trying.Off(Trial.Hurt));
    }
}
