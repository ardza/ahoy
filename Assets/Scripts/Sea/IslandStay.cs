using UnityEngine;

namespace Ahoy.AtSea
{
    public enum CrabState { Buried, Stirring, Raiding, Driven }
    public enum BoarState { None, Asleep, Woken, Pawing, Charging, Winded, Lured, Out }

    /// <summary>
    /// Everything that can be done ashore on one island: what is left at each spot, and who lives there. The captain's place is given
    /// in the island's own space, so the same code serves the real captain and the test voyages.
    /// </summary>
    public sealed class IslandStay
    {
        public readonly Find Find; public readonly IslandShape Shape;
        public readonly int[] Left;                 // visits left at each spot
        public readonly JamSite Blocked;            // the rockfall in the sea cave
        public bool Fire; public float FireFuel;    // seconds of light
        public int BeaconWood; public bool BeaconLit;
        public const int BeaconNeeds = 6;
        float work; int at = -1;

        // Crabs come in threes, for the cargo rather than the captain. What they take goes on their pile, and can be taken back.
        public CrabState Crabs; public readonly float[] Crab = new float[3]; readonly bool[] booted = new bool[3]; public int SeenOff, Stolen; float crabTimer;
        public const float CrabWalk = 11f, CrabAway = 9f;
        /// The boar has moved into the hut. He charges what he sees in the doorway, in a straight line, and he is not clever.
        public BoarState Boar; float boarTimer; public int Dodged;

        public IslandStay(Find f, IslandShape shape, int[] memory)
        {
            Find = f; Shape = shape; Left = new int[shape.Spots.Count]; bool crabs = false; int blocked = 0;
            for (int i = 0; i < Left.Length; i++)
            {
                var k = shape.Spots[i].Kind;
                Left[i] = k == SpotKind.Fruit ? 2 : k == SpotKind.Wood || k == SpotKind.Timber || k == SpotKind.CrabPile ? 3 : k == SpotKind.Hut || k == SpotKind.View || k == SpotKind.Climb ? 1 : k == SpotKind.Spring ? 99 : 0;
                if (k == SpotKind.Boar) Boar = BoarState.Asleep; crabs |= k == SpotKind.Crabs;
            }
            crabTimer = f.Island == IslandKind.CrabBeach ? 30f : 60f;
            if (memory != null && memory.Length == Left.Length + 4)
            {
                int n = Left.Length; for (int i = 0; i < n; i++) Left[i] = memory[i];
                BeaconWood = memory[n] & 0xff; BeaconLit = (memory[n] & 0x100) != 0; blocked = memory[n + 1]; SeenOff = memory[n + 2] & 0xff; Stolen = memory[n + 2] >> 8;
                if (memory[n + 3] != 0) Boar = BoarState.None;
            }
            if (!crabs || SeenOff >= 3) Crabs = CrabState.Driven;
            if (shape.IsLarge) Blocked = new JamSite(new Find { Kind = FindKind.SaintOrla, Seed = Hash.Mix(f.Seed, 5u) }, blocked, true);
        }

        public int[] Memory()
        {
            int n = Left.Length; var m = new int[n + 4];
            for (int i = 0; i < n; i++) m[i] = Left[i];
            m[n] = BeaconWood | (BeaconLit ? 0x100 : 0); m[n + 1] = Blocked?.Memory ?? 0; m[n + 2] = SeenOff | Stolen << 8; m[n + 3] = Boar == BoarState.None ? 1 : 0;
            return m;
        }

        /// The spot within arm's reach, or -1.
        public int SpotNear(Vector2 p) { for (int i = 1; i < Shape.Spots.Count; i++) { var s = Shape.Spots[i].At; float x = s.x - p.x, z = s.z - p.y; if (Shape.Spots[i].Kind != SpotKind.Boar && Shape.Spots[i].Kind != SpotKind.Crabs && x * x + z * z < 6.5f) return i; } return -1; }
        public bool HutClear => Boar == BoarState.None || Boar == BoarState.Lured || Boar == BoarState.Out;

        public static float WorkTime(SpotKind k, IFindVisitor v) => k == SpotKind.Spring ? 1.6f : k == SpotKind.Fruit ? 4f : k == SpotKind.Wood ? (v.Has("saw") ? 3f : 5.5f) : k == SpotKind.Timber ? (v.Has("hammer") || v.Has("saw") ? 5f : 9f) : k == SpotKind.CrabPile ? 4f : k == SpotKind.Hut ? 5f : k == SpotKind.Climb ? (v.Has("rope") ? 4f : 9f) : k == SpotKind.Beacon ? (v.Has("hammer") ? 2f : 4f) : 2f;

        public void Step(float dt, IFindVisitor v, Vector2 captain, in FindHands h, float raftDistance, bool dark, bool raftAshore)
        {
            if (Fire) { FireFuel -= dt; if (FireFuel <= 0f) Fire = false; }
            int s = SpotNear(captain);
            if (s != at) { at = s; work = 0f; }
            if (s > 0)
            {
                var kind = Shape.Spots[s].Kind;
                if (kind == SpotKind.BlockedCave) Blocked.Step(dt, v, h);
                else if (h.Work && (kind == SpotKind.Beacon || kind == SpotKind.CrabPile && Stolen > 0 || Left[s] > 0) && (kind != SpotKind.Hut || HutClear))
                {
                    work += dt * v.Vigour;
                    if (work >= WorkTime(kind, v)) { work = 0f; Take(kind, s, v); }
                }
            }
            CrabStep(dt, v, h, raftDistance, dark, raftAshore);
            if (Boar != BoarState.None) BoarStep(dt, v, captain, h, dark);
        }

        void Take(SpotKind k, int s, IFindVisitor v)
        {
            if (k == SpotKind.CrabPile && Stolen > 0) { Stolen--; v.Gain(new Loot("left:crabs")); return; }
            if (k != SpotKind.Spring && k != SpotKind.Beacon) Left[s]--;
            switch (k)
            {
                case SpotKind.Spring: v.Gain(new Loot("drink", v.Has("water") || v.Has("barrel") || v.Has("pot") ? 3 : 1)); break;
                case SpotKind.Fruit: v.Gain(new Loot("food")); v.Gain(new Loot("drink")); break;
                case SpotKind.Wood: v.Gain(new Loot("wood", v.Has("saw") ? 3 : 2)); if (v.Has("saw")) v.Gain(new Loot("board")); break;
                case SpotKind.Timber: v.Gain(new Loot("board", 2)); break;
                case SpotKind.CrabPile: v.Gain(new Loot("left:crabs")); break;
                case SpotKind.Hut: v.Gain(new Loot("hooks")); v.Gain(new Loot("food", 2)); v.Gain(new Loot("left:hut")); break;
                case SpotKind.View: v.Cue("view"); break;
                case SpotKind.Climb: v.Gain(new Loot("food", 1)); break;   // gulls' eggs in the chimney of the sea cave
                case SpotKind.Beacon: if (!BeaconLit && v.Spend("wood")) { BeaconWood++; v.Cue("beacon_stack"); if (BeaconWood >= BeaconNeeds) { BeaconLit = true; v.Cue("beacon_lit"); } } break;
            }
        }

        /// Light a fire on the sand: one flask of oil or one armful of wood. It slows the crabs and warms you through.
        public bool LightFire(IFindVisitor v)
        {
            if (v.Spend("wood")) FireFuel += 60f; else if (v.Spend("oil")) FireFuel += 90f; else return false;
            Fire = true; return true;
        }

        void CrabStep(float dt, IFindVisitor v, in FindHands h, float raftDistance, bool dark, bool raftAshore)
        {
            crabTimer -= dt;
            switch (Crabs)
            {
                case CrabState.Buried:
                    if (!raftAshore) crabTimer = Mathf.Max(crabTimer, 5f);
                    else if (crabTimer <= 0f && (dark || Find.Island == IslandKind.CrabBeach)) { Crabs = CrabState.Stirring; crabTimer = 5f; v.Cue("crabs_stir"); }
                    break;
                case CrabState.Stirring: if (crabTimer <= 0f) { Crabs = CrabState.Raiding; for (int i = 0; i < 3; i++) { Crab[i] = -2.5f * i; booted[i] = false; } } break;
                case CrabState.Raiding:
                    bool busy = false, hit = h.Strike && raftDistance < 7f, flips = v.Has("oar") || v.Has("net");
                    for (int i = 0; i < 3; i++)
                    {
                        if (Crab[i] >= 90f) continue;
                        busy = true; Crab[i] += dt * (Fire && Crab[i] < CrabWalk ? 0.35f : 1f);
                        // An oar flips one on its back for good. A boot only sends it back down the beach; the second boot does it.
                        if (hit && Crab[i] > CrabWalk * 0.5f) { hit = false; if (flips || booted[i]) { Crab[i] = 100f; SeenOff++; } else { Crab[i] = 0f; booted[i] = true; } v.Cue("crab_off"); }
                        else if (Crab[i] > CrabWalk + CrabAway) { Crab[i] = 100f; Stolen++; v.Cue("crab_theft"); }
                    }
                    if (!busy) { Crabs = SeenOff >= 3 ? CrabState.Driven : CrabState.Buried; crabTimer = 70f; }
                    break;
            }
        }

        void BoarStep(float dt, IFindVisitor v, Vector2 captain, in FindHands h, bool dark)
        {
            float d = 99f; foreach (var s in Shape.Spots) if (s.Kind == SpotKind.Boar) d = Chart2.Dist(new Vector2(s.At.x, s.At.z), captain);
            boarTimer -= dt;
            if (dark && (Boar == BoarState.Asleep || Boar == BoarState.Woken)) { Boar = BoarState.Out; return; }   // he roots about on the far side at night
            // Food left on the path, or the captain's portrait propped in front of him.
            if (h.Work && h.Way == Way.Reach && d < 9f && Boar != BoarState.Lured && Boar != BoarState.Out && (v.Has("portrait") || v.Spend("hardtack") || v.Spend("limes") || v.Spend("saltpork") || v.Spend("food"))) { Boar = BoarState.Lured; boarTimer = 45f; v.Cue("boar_lured"); return; }
            switch (Boar)
            {
                case BoarState.Asleep: if (d < 7f) { Boar = BoarState.Woken; boarTimer = 2.5f; v.Cue("boar_wakes"); } break;
                case BoarState.Woken: if (d > 16f) Boar = BoarState.Asleep; else if (boarTimer <= 0f) { Boar = BoarState.Pawing; boarTimer = 1.1f; v.Cue("boar_paws"); } break;
                case BoarState.Pawing: if (boarTimer <= 0f) { Boar = BoarState.Charging; boarTimer = 0.7f; } break;
                case BoarState.Charging:
                    if (h.Strike) { Dodged++; Boar = Dodged >= 3 ? BoarState.None : BoarState.Winded; boarTimer = 2.5f; v.Cue(Dodged >= 3 ? "boar_leaves" : "boar_misses"); }
                    else if (boarTimer <= 0f) { v.Hurt(0.8f, "a boar"); Boar = BoarState.Winded; boarTimer = 4f; }
                    break;
                case BoarState.Winded: case BoarState.Lured: if (boarTimer <= 0f) { Boar = d < 16f ? BoarState.Woken : BoarState.Asleep; boarTimer = 1.5f; } break;
                case BoarState.Out: if (!dark) Boar = BoarState.Asleep; break;
            }
        }
    }
}
