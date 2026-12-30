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
        Check(Trying.Now == Trial.None && Trying.Words == "", "without the flag nothing is tried"); Check(!Fishing.Enabled && !Swing.Enabled && !SharkMemory.Always && !IslandShape.Bigger && !IslandShape.Caves && ((OpenSea.Alone | OpenSea.ForTwo) & LegMore.Shark) == 0, "without the flag all is off");
        for (int k = 0; k < 16; k++)
        {
            Boot(); var t = (Trial)k; Trying.Turn(t); bool f = (k & 1) != 0, s = (k & 2) != 0, c = (k & 8) != 0, i = c || (k & 4) != 0;
            string want = plain; if (f) want = want.Replace("fishing False", "fishing True"); if (i) want = want.Replace("bigger False", "bigger True"); if (c) want = want.Replace("caves False", "caves True"); if (s) want = want.Replace("swings False", "swings True").Replace("always False", "always True").Replace($"alone {LegMore.WashedUp | LegMore.Cairns | LegMore.Crew}", $"alone {LegMore.WashedUp | LegMore.Cairns | LegMore.Crew | LegMore.Shark}").Replace($"two {LegMore.WashedUp | LegMore.Cairns | LegMore.Crew}", $"two {LegMore.WashedUp | LegMore.Cairns | LegMore.Crew | LegMore.Shark}");
            Check(Switches() == want, $"{t}: {Switches()}\n   wanted {want}"); Console.WriteLine($"{t}: \"{Trying.Words}\"");
        }
        Boot(); Check(Switches() == plain, "and the next run is as it always was: " + Switches());
        void Reads(string line, Trial want, string not = "") { var got = Trying.Read(line.Split(' '), out var un); Check(got == want && un == not, $"\"{line}\" reads as {got}, unknown \"{un}\""); }
        Reads("Ahoy.exe", Trial.None); Reads("Ahoy.exe -host 7000", Trial.None); Reads("Ahoy.exe -try", Trial.None); Reads("Ahoy.exe fishing", Trial.None); Reads("Ahoy.exe -try fishing", Trial.Fishing); Reads("Ahoy.exe -try island,fishing", Trial.Fishing | Trial.Island); Reads("Ahoy.exe -try shark, ISLAND -host", Trial.Shark | Trial.Island);
        Reads("Ahoy.exe -try cave", Trial.Cave); Reads("Ahoy.exe -host -try fishing shark island", Trial.Fishing | Trial.Shark | Trial.Island); Reads("Ahoy.exe -try fishing -join shark", Trial.Fishing); Reads("Ahoy.exe -try shrak,none,3", Trial.None, "shrak, none, 3");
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
