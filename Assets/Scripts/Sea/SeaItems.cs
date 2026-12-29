using System.Collections.Generic;

namespace Ahoy.AtSea
{
    /// <summary>
    /// What an item means at sea. The ship's own, in Core's ItemCatalog, keep their size and name there. The rest of docs/gameplay.md's
    /// list is here: things that were never aboard, and are only met on other ships, on the whale's line or ashore.
    /// </summary>
    public static class SeaItems
    {
        static readonly Dictionary<string, (string name, int load)> rest = new Dictionary<string, (string, int)>
        {
            ["saltpork"] = ("Salt pork leg", 1), ["hen"] = ("Hen in a coop", 2), ["flint"] = ("Flint and steel", 0), ["shovel"] = ("Shovel", 1), ["tackle"] = ("Block and tackle", 2),
            ["hatchboards"] = ("Hatch boards", 2), ["net"] = ("Casting net", 1), ["hooks"] = ("Hooks and line", 0), ["pistol"] = ("Signal pistol", 1), ["oilskin"] = ("Oilskin coat", 1),
            ["cap"] = ("Saint Orla cap", 0), ["chandelier"] = ("Chandelier", 2), ["anchor"] = ("Anchor", 4), ["stool"] = ("Piano stool", 1), ["leeches"] = ("Jar of leeches", 0),
        };
        public static IEnumerable<string> Others => rest.Keys;
        public static bool Known(string id) => rest.ContainsKey(id) || ItemCatalog.Get(id) != null;
        /// By size alone: pocket 0, small 1, big 2, heavy 4. Looked up once each, because the raft asks every step.
        public static int Load(string id)
        {
            if (!loads.TryGetValue(id, out int l)) loads[id] = l = ItemCatalog.Get(id)?.Load ?? (rest.TryGetValue(id, out var r) ? r.load : 1);
            return l;
        }
        static readonly Dictionary<string, int> loads = new Dictionary<string, int>();
        public static string Name(string id) => ItemCatalog.Get(id)?.Name ?? (rest.TryGetValue(id, out var r) ? r.name : id);

        // How useful tools are, best first. Everything has a worse substitute; nothing here is a key.
        public static readonly string[] Bait = { "leeches", "saltpork", "hardtack" };
        public static readonly string[] Fenders = { "oar", "harpoon", "cutlass", "shovel" };
    }

    /// <summary>
    /// Everything left on the ship is still out there: what floats drifts by, what sinks is in the cabin that broke away, and the rest
    /// has been found by crabs, by whoever lived in the hut, or by the other raft. What was never aboard comes from somebody else's ship.
    /// So a thing you ran past in the sixty seconds may be the thing you spend an hour chasing.
    /// </summary>
    public sealed class Leavings
    {
        public static readonly string[] Places = { "drift", "stern", "crabs", "hut", "cave", "ghost" };
        public readonly Dictionary<string, List<string>> At = new Dictionary<string, List<string>>();
        /// Worth most to someone short of everything, best first. The other raft carries the best of what you missed.
        static readonly string[] Missed = { "rope", "sailcloth", "oar", "hammer", "water", "hooks", "lantern", "docbag" };
        static readonly HashSet<string> Sinks = new HashSet<string> { "saw", "pot", "flint", "shovel", "tackle", "cutlass", "pistol", "candlestick", "chandelier", "anchor", "spoon", "spyglass", "leeches" };

        public Leavings() { foreach (var p in Places) At[p] = new List<string>(); }
        public void Share(IEnumerable<string> left, uint seed)
        {
            var r = new Rng(seed ^ 0x1EF7u); var l = new List<string>();
            foreach (var i in left) if (i != "bell") l.Insert(r.Range(0, l.Count + 1), i);
            foreach (var m in Missed) if (l.Remove(m)) { At["ghost"].Add(m); break; }
            foreach (var i in l)
            {
                bool sinks = IsSinker(i);
                string to = sinks ? (At["stern"].Count < 4 ? "stern" : At["cave"].Count < 2 ? "cave" : At["crabs"].Count < 3 ? "crabs" : "hut")
                    : At["hut"].Count < 1 ? "hut" : At["crabs"].Count < 2 ? "crabs" : "drift";
                At[to].Add(i);
            }
        }
        public static bool IsSinker(string id) => ItemCatalog.Get(id)?.Sinks ?? Sinks.Contains(id);
        public string Peek(string place) => At[place].Count > 0 ? At[place][0] : null;
        public string Take(string place) { var l = At[place]; if (l.Count == 0) return null; var i = l[0]; l.RemoveAt(0); return i; }
    }

    /// Something gained. Id is an item id, one of the plain stores (drink, food, board, wood, oil), or left:place for the next thing left there.
    public struct Loot
    {
        public string Id; public int N;
        public Loot(string id, int n = 1) { Id = id; N = n; }
        public override string ToString() => N > 1 ? N + " " + Id : Id;
    }

    /// Everything saved, found and not yet used. On the raft these are real objects; this is the count behind them.
    public sealed class Stores
    {
        public float Drinks; public int Food, Boards, Wood, Oil;
        public readonly List<string> Items = new List<string>();
        /// Kegs and pistols are used up; hardtack and limes empty.
        public int Hardtack, Limes, Shots, Pork;

        public bool Has(string id) => id == "hardtack" ? Hardtack > 0 && Items.Contains(id) : Items.Contains(id);
        public string FirstOf(string[] ids) { foreach (var i in ids) if (Has(i)) return i; return null; }
        /// How much water can be kept: cask 8, barrel 6, pot 3, and coconut shells that are always about.
        public float Room => 3f + (Has("water") ? 8f : 0f) + (Has("barrel") ? 6f : 0f) + (Has("pot") ? 3f : 0f) + (Has("cap") ? 0.5f : 0f);
        public int Meals => Food + Hardtack;
        public int Load { get { int l = 0; foreach (var i in Items) l += SeaItems.Load(i); return l + Boards / 4 + Wood / 6; } }

        public void Add(Loot l)
        {
            switch (l.Id)
            {
                case "drink": Drinks = System.Math.Min(Room, Drinks + l.N); break;
                case "food": Food += l.N; break;
                case "board": Boards += l.N; break;
                case "wood": Wood += l.N; break;
                case "oil": Oil += l.N; break;
                default:
                    if (l.Id == "hardtack") Hardtack += 6; else if (l.Id == "limes") Limes += 4; else if (l.Id == "pistol") Shots += 2;
                    else if (l.Id == "saltpork") Pork += 3; else if (l.Id == "hatchboards") { Boards += 2; return; } else if (l.Id == "portrait") { Boards += 1; }
                    if (!Items.Contains(l.Id) || l.Id == "keg") Items.Add(l.Id);
                    if (l.Id == "water") Drinks = System.Math.Min(Room, Drinks + 8f);
                    break;
            }
        }

        /// Over the side, with everything in it.
        public void Drop(string id)
        {
            Items.Remove(id); if (id == "hardtack") Hardtack = 0; else if (id == "limes") Limes = 0; else if (id == "pistol") Shots = 0; else if (id == "saltpork") Pork = 0;
            Drinks = System.Math.Min(Room, Drinks);
        }

        public bool Spend(string id)
        {
            switch (id)
            {
                case "drink": if (Drinks < 1f) return false; Drinks -= 1f; return true;
                case "food": if (Food > 0) { Food--; return true; } if (Hardtack > 0) return Spend("hardtack"); return false;
                case "board": if (Boards <= 0) return false; Boards--; return true;
                case "wood": if (Wood > 0) { Wood--; return true; } return false;
                case "oil": if (Oil <= 0) return false; Oil--; return true;
                case "hardtack": if (Hardtack <= 0) return false; if (--Hardtack == 0) Items.Remove(id); return true;
                case "limes": if (Limes <= 0) return false; if (--Limes == 0) Items.Remove(id); return true;
                case "saltpork": if (Pork <= 0) return false; if (--Pork == 0) Items.Remove(id); return true;
                case "pistol": if (Shots <= 0) return false; if (--Shots == 0) Items.Remove(id); return true;
                default: return Items.Remove(id);
            }
        }
    }
}
