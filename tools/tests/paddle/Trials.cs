// "-try" switches on what it says for this run and nothing else. "PaddleTests try".
using System;
using System.Linq;
using System.Reflection;
using Ahoy;
using Ahoy.AtSea;
using UnityEngine;

static partial class Program
{
    static string Switches() => $"fishing {Fishing.Enabled} bare {Fishing.Bare} swings {Swing.Enabled} alone {OpenSea.Alone} two {OpenSea.ForTwo} always {SharkMemory.Always} bigger {IslandShape.Bigger} caves {IslandShape.Caves} using {Using.Enabled} {Using.Cargo} emotes {Emotes.Enabled} lifting {Lifting.Enabled} sea {OpenSea.Enabled}";
    /// What Unity does when the game starts, up to the point where the switches stand.
    static void Boot()
    {
        foreach (var when in new[] { RuntimeInitializeLoadType.SubsystemRegistration, RuntimeInitializeLoadType.AfterAssembliesLoaded })
            foreach (var t in new[] { typeof(Fishing), typeof(Swing), typeof(OpenSea), typeof(SharkMemory), typeof(Using), typeof(Emotes), typeof(Lifting), typeof(Trying) })
                foreach (var m in t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)) foreach (var a in m.GetCustomAttributes<RuntimeInitializeOnLoadMethodAttribute>()) if (a.When == when) m.Invoke(null, null);
    }

    static void Trials()
    {
        IslandShape.Bigger = IslandShape.Caves = false; Boot(); string plain = Switches(); Console.WriteLine("no flag: " + plain);
        Check(Trying.Now == Trial.None && Trying.Words == "", "without the flag nothing is tried"); Check(Fishing.Enabled && Swing.Enabled && !SharkMemory.Always && (OpenSea.Alone & OpenSea.ForTwo & (LegMore.Shark | LegMore.Fire | LegMore.Crabs | LegMore.Making | LegMore.NoMap | LegMore.NoWear)) == (LegMore.Shark | LegMore.Fire | LegMore.Crabs | LegMore.Making), "without the flag all that is finished is in, and the shark keeps away the first time");
        for (int k = 0; k < 64; k++)
        {
            Boot(); var t = (Trial)k; Trying.Turn(t); bool s = (k & 2) != 0, c = (k & 8) != 0, i = c || (k & 4) != 0;
            string want = plain; if (i) want = want.Replace("bigger False", "bigger True"); if (c) want = want.Replace("caves False", "caves True"); if (s) want = want.Replace("always False", "always True");
            Check(Switches() == want, $"{t}: {Switches()}\n   wanted {want}"); Console.WriteLine($"{t}: \"{Trying.Words}\"");
        }
        Boot(); Check(Switches() == plain, "and the next run is as it always was: " + Switches());
        // Each of them left out: only that, and what can't be without it. The big island and its cave are on, as they are in the game.
        IslandShape.Bigger = IslandShape.Caves = true; Boot(); string game = Switches(); LegMore all = OpenSea.Alone;
        foreach (var (t, more, want) in new (Trial, LegMore, Func<string, string>)[] {
            (Trial.Fishing, all, w => w.Replace("fishing True", "fishing False")), (Trial.Shark, all & ~LegMore.Shark, w => w), (Trial.Fire, all & ~(LegMore.Fire | LegMore.Crabs), w => w), (Trial.Crabs, all & ~LegMore.Crabs, w => w), (Trial.Making, all & ~LegMore.Making, w => w),
            (Trial.Map, all | LegMore.NoMap, w => w), (Trial.Wear, all | LegMore.NoWear, w => w), (Trial.Island, all, w => w.Replace("bigger True caves True", "bigger False caves False")), (Trial.Cave, all, w => w.Replace("caves True", "caves False")) })
        {
            Boot(); Trying.Turn(Trying.Off(t)); string expect = want(game).Replace($"alone {all} two {all}", $"alone {more} two {more}"); Check(Switches() == expect, $"without {t}: {Switches()}\n   wanted {expect}"); Check(Trying.Words == "trying: no " + t.ToString().ToLowerInvariant(), "the words: " + Trying.Words); Check(Trying.Differs != 0, "and a friend with it doesn't meet them");
            Boot(); Trying.Turn(Trying.Off(t) | t); Check(OpenSea.Alone == more, $"without {t} wins over with it"); Trying.Turn(Trial.None); Check(IslandShape.Bigger && IslandShape.Caves, "the island is back");
            if (t == Trial.Map || t == Trial.Wear || t == Trial.Making || t == Trial.Fire)
            {
                Boot(); Trying.Turn(Trying.Off(t)); if (Run.State != RunState.Title) { Run.RequestTitle(); Rest(2); } var none = new string[0]; typeof(RunDirector).GetMethod("Cast", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(RunDirector.Current, new object[] { LegSea.Lead(4, none, none, none, OpenSea.Alone) }); Rest(5);
                Check(Sea.Chart != null == (t == Trial.Wear), $"without {t}: the map is there: {Sea.Chart != null}"); Check(Sea.State.Wears == (t == Trial.Map || t == Trial.Fire), $"without {t}: she wears: {Sea.State.Wears}"); Check(Sea.Making != null == (t != Trial.Making), $"without {t}: making is there: {Sea.Making != null}");
            }
        }
        Boot(); Trying.Turn(Trial.Fishing | Trial.Fire | Trial.Making | Trial.Map | Trial.Wear | Trial.Island | Trial.Cave | Trial.Crabs); Check(Trying.Differs == 0, "asking for what is in the game is the game"); IslandShape.Bigger = IslandShape.Caves = false; Boot(); Trying.Turn(Trial.None);
        void Reads(string line, Trial want, string not = "") { var got = Trying.Read(line.Split(' '), out var un); Check(got == want && un == not, $"\"{line}\" reads as {got}, unknown \"{un}\""); }
        Reads("Ahoy.exe", Trial.None); Reads("Ahoy.exe -host 7000", Trial.None); Reads("Ahoy.exe -try", Trial.None); Reads("Ahoy.exe fishing", Trial.None); Reads("Ahoy.exe -try fishing", Trial.Fishing); Reads("Ahoy.exe -try island,fishing", Trial.Fishing | Trial.Island); Reads("Ahoy.exe -try shark, ISLAND -host", Trial.Shark | Trial.Island);
        Reads("Ahoy.exe -try cave", Trial.Cave); Reads("Ahoy.exe -try nofire,NoMap ashore", Trying.Off(Trial.Fire) | Trying.Off(Trial.Map) | Trial.Ashore); Reads("Ahoy.exe -try noashore", Trial.None, "noashore"); Reads("Ahoy.exe -host -try fishing shark island", Trial.Fishing | Trial.Shark | Trial.Island); Reads("Ahoy.exe -try fishing -join shark", Trial.Fishing); Reads("Ahoy.exe -try shrak,none,3", Trial.None, "shrak, none, 3");
        // All of it at once in one crossing: the wider island ahead, the shark about, and the pole in hand.
        Trying.Turn(Trial.Fishing | Trial.Shark | Trial.Island | Trial.Cave); if (Run.State != RunState.Title) { Run.RequestTitle(); Rest(2); }
        var haul = new[] { "water", "hardtack", "cutlass" }; foreach (var id in haul) Raft.Current.Take(ItemSpawner.Live.First(x => x != null && x.Def.Id == id)); var left = ItemCatalog.All.Select(d => d.Id).Where(n => !haul.Contains(n));
        typeof(RunDirector).GetMethod("Cast", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(RunDirector.Current, new object[] { LegSea.Lead(4, haul, left, new string[0], OpenSea.Alone) }); Ground.Boards = Raft.Current.GetComponentInChildren<BoxCollider>(); Rest(40);
        Check(Sea.Plan.Shape.Kind == IslandKind.Wild, "the island ahead is " + Sea.Plan.Shape.Kind); Stand(0f, 1f, 0f); Check(!Fishing.Bare && Me.UseWords != "Hold to cast", "no pole, no cast: " + Me.UseWords); Fishing.Bare = true; Rest(3); Check(Me.UseWords == "Hold to cast", "with a pole: " + Me.UseWords); bool came = false; for (int n = 0; n < 60 * 130 && !came; n++) { Press(false); came = Sea.State.Shark.Phase != SharkPhase.None; } Check(came, "the shark comes"); Run.RequestTitle(); Rest(5);
        Boot(); Check(Switches() == plain, "and all is off again");
        // The shark that is tried out leaves the real one's scars alone.
        SharkMemory.Always = false; SharkMemory.Save(new SharkLife { Crossings = 5, Wounds = 1 }); SharkMemory.Always = true; SharkMemory.Save(new SharkLife { Crossings = 9, Wounds = 2 }); Check(SharkMemory.Load().Wounds == 2, "it keeps its own scars"); SharkMemory.Always = false; Check(SharkMemory.Load().Wounds == 1 && SharkMemory.Load().Crossings == 5, "and the real one's are as they were");
    }
}
