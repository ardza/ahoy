using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    // The fire, by whoever leads: wood in, warmth out, and what becomes of the food on it. Where things lie in the world is LegFire's.
    public sealed partial class Voyage
    {
        bool Fires => (sea.More & LegMore.Fire) != 0;
        internal ref FireState FireNow => ref sea.Fire;
        internal bool FireLit => sea.FireLit; internal int FireWood => sea.FireWood;
        float burning, stewed; readonly float[] holds = new float[2]; readonly float[] onStone = new float[FireState.Stones], growing = new float[FireState.Beds];
        /// Pieces burnt away since last asked.
        int ashes; internal int Ashes() { int n = ashes; ashes = 0; return n; }

        void BeginFire()
        {
            if (!Fires) return;
            for (int i = 0; i < leg.Shape.Spots.Count; i++) if (leg.Shape.Spots[i].Kind == SpotKind.Pools || leg.Shape.Spots[i].Kind == SpotKind.Oysters) { int b = FireRules.BedOf(leg.Shape, i, out var k); if (b >= 0) sea.Fire.SetGrows(b, FireRules.Full(k)); }
        }

        /// It stays where it burns. How the food is that they have with them, and a stew in its pot, come along.
        void LeaveFire()
        {
            ref var f = ref sea.Fire; f.Laid = false; f.At = Vector3.zero; f.On = f.Far = f.Grows = 0u; f.Pot = 0; sea.FireLit = false; sea.FireWood = 0; burning = 0f; ashes = 0;
            System.Array.Clear(onStone, 0, onStone.Length); System.Array.Clear(growing, 0, growing.Length);
        }

        // ------------------------------------------------------------ wood

        /// A new one. at: in the island's own space. False while another burns.
        internal bool LayFire(Vector3 at)
        {
            if (!Fires || sea.FireLit) return false; at.y = FireRules.Ground(leg.Shape, at); ref var f = ref sea.Fire;
            f.Laid = true; f.At = at; f.On = f.Far = 0; f.Pot = 0; sea.FireWood = 1; burning = 0f; return true;
        }
        internal bool AddWood() { if (!sea.Fire.Laid || sea.FireWood >= FireRules.MostWood) return false; sea.FireWood++; return true; }
        /// Out, with the wood still in it: it can be lit again.
        internal bool Douse() { if (!sea.FireLit || sea.FireWood > BodyRules.SmallFire) return false; sea.FireLit = false; return true; }
        internal bool Kindle() { if (!sea.Fire.Laid || sea.FireLit || sea.FireWood == 0) return false; sea.FireLit = true; return true; }

        // ------------------------------------------------------------ food

        /// It isn't a shellfish until it is told which way it is: raw, and all there.
        internal void Fresh(int number) { int s = ItemCatalog.ShellSlot(number); if (s < 0) return; sea.Fire.SetShell(s, FireRules.Helpings, false); sea.Fire.SetBlack(number, false); }

        internal bool IsRaw(int number)
        {
            if (sea.Fire.IsBlack(number)) return false; int f = ItemCatalog.FishSlot(number), s = ItemCatalog.ShellSlot(number);
            return f >= 0 ? sea.Helpings(f) > 0 && !sea.Cooked(f) : s >= 0 && sea.Fire.Helpings(s) > 0 && !sea.Fire.Cooked(s);
        }

        /// How much good the whole of it does as it is.
        internal float Worth(int number)
        {
            int f = ItemCatalog.FishSlot(number), s = ItemCatalog.ShellSlot(number);
            return f >= 0 ? sea.Helpings(f) * FishRules.Feeds(KindIn(f), sea.Cooked(f)) : s >= 0 ? sea.Fire.Helpings(s) * FireRules.Feeds(ItemCatalog.ShellKindOf(s), sea.Fire.Cooked(s), sea.Fire.IsBlack(number)) : 0f;
        }

        void Good(int number) { if (Cook(number)) return; int s = ItemCatalog.ShellSlot(number); if (s >= 0) sea.Fire.SetShell(s, sea.Fire.Helpings(s), true); }

        /// Left too long: worth no more than if it had never been near the fire.
        void Burn(int number)
        {
            int f = ItemCatalog.FishSlot(number), s = ItemCatalog.ShellSlot(number);
            if (f >= 0 && sea.Cooked(f)) { var k = KindIn(f); sea.SetFish(f, Mathf.CeilToInt(sea.Helpings(f) * FishRules.Helpings(k, false) / (float)FishRules.Helpings(k, true)), false); }
            else if (s >= 0) sea.Fire.SetShell(s, sea.Fire.Helpings(s), false);
            sea.Fire.SetBlack(number, true);
        }

        /// A free stone for something raw, or -1.
        internal int FreeStone() { for (int i = 0; i < FireState.Stones; i++) if (sea.Fire.Thing(i) < 0) return i; return -1; }
        internal bool PutOn(int stone, int number) { if (!sea.Fire.Laid || stone < 0 || sea.Fire.Thing(stone) >= 0 || !IsRaw(number)) return false; sea.Fire.Lay(stone, number, 0); onStone[stone] = 0f; return true; }
        internal void TakeOff(int stone) { sea.Fire.Lay(stone, -1, 0); onStone[stone] = 0f; }

        /// A pot is put over it, or taken away. What is in it stays in it.
        internal bool PutPot(int number) { ref var f = ref sea.Fire; if (!f.Laid || f.Pot != 0) return false; f.Pot = (byte)(number + 1); return true; }
        internal void TakePot() => sea.Fire.Pot = 0;
        /// Food goes in the pot if there is one that isn't spoken for by a stew elsewhere, and room.
        internal bool PotTakes { get { ref var f = ref sea.Fire; return f.Pot != 0 && (f.StewIn == 0 || f.StewIn == f.Pot) && f.Stew < FireRules.MostStew; } }

        /// Into the pot, and gone as a thing. Raw, cooked or burnt alike: in there it cooks for as long as it needs, and what is burnt stays burnt.
        internal bool IntoPot(int number)
        {
            ref var f = ref sea.Fire; if (!PotTakes) return false; bool raw = IsRaw(number); if (raw) Good(number); float worth = Worth(number); if (worth <= 0f) return false;
            bool more = f.Stew > 0; stewed = (f.StewFar >= FireState.Done ? f.Stew * FireRules.StewFeeds : stewed) + worth;
            if (f.StewFar >= FireState.Done) things = 1; things = more ? things + 1 : 1;
            f.StewIn = f.Pot; f.Rich |= more; f.Stew = (byte)things; f.StewFar = (byte)(more ? f.StewFar / 2 : 0); boiling = f.StewFar;
            int a = ItemCatalog.FishSlot(number), s = ItemCatalog.ShellSlot(number); if (a >= 0) sea.SetFish(a, 0, false); else f.SetShell(s, 0, false); f.SetBlack(number, false);
            return true;
        }
        int things; float boiling;

        /// A lime or two into a stew that isn't done yet, once: it goes further, and it lasts.
        internal int LimesLeft => kept["limes"];
        internal bool LimesIn() { ref var f = ref sea.Fire; if (!PotTakes || f.Stew == 0 || f.Rich || f.StewFar >= FireState.Done) return false; Unstow("limes"); if (kept["limes"] <= 0) return false; kept["limes"]--; f.Rich = true; things++; f.Stew = (byte)things; stewed += 0.3f; return true; }

        /// A helping out of the pot, to whoever stands at it or holds it.
        internal bool Serve(int who)
        {
            ref var f = ref sea.Fire; if (f.Stew == 0 || f.StewFar < FireState.Done || BodyOf(who).Food > 0.98f) return false;
            Swallow(who, FireRules.StewFeeds, 0.1f); if (f.Rich) for (int i = 0; i < 2; i++) if (i == who || Bodies == null) holds[i] = Mathf.Min(FireRules.HoldsMost, holds[i] + FireRules.Holds);
            if (--f.Stew == 0) { f.StewIn = f.StewFar = 0; f.Rich = false; things = 0; stewed = 0f; } return true;
        }

        /// Use, on one of these in the hands. handled: it is one of these.
        bool UseFood(int number, int who, out bool handled)
        {
            handled = false; if (!Fires) return false; int s = ItemCatalog.ShellSlot(number);
            if (s < 0) { if (ItemCatalog.Numbered(number)?.Id != "pot") return false; handled = true; return sea.Fire.Ready(number) && Serve(who); }
            handled = true; if (sea.Fire.Left(number) <= 0 || BodyOf(who).Food > 0.98f) return false;
            float feeds = FireRules.Feeds(ItemCatalog.ShellKindOf(s), sea.Fire.Cooked(s), sea.Fire.IsBlack(number)); sea.Fire.SetShell(s, sea.Fire.Helpings(s) - 1, sea.Fire.Cooked(s)); Swallow(who, feeds, 0f); return true;
        }

        /// A handful off a bed.
        internal bool Gather(int bed) { int n = bed >= 0 && bed < FireState.Beds ? sea.Fire.GrowsOn(bed) : 0; if (!Fires || n == 0) return false; sea.Fire.SetGrows(bed, n - 1); return true; }

        // ------------------------------------------------------------ time

        /// How fast they get hungry again: a stew holds.
        float HungerOf(int who) => holds[who] > 0f ? FireRules.HoldsBack : 1f;

        void StepFire(float dt)
        {
            if (!Fires) return; ref var f = ref sea.Fire; for (int i = 0; i < 2; i++) holds[i] = Mathf.Max(0f, holds[i] - dt);
            for (int i = 0, bed = 0; i < leg.Shape.Spots.Count; i++)
            {
                var k = leg.Shape.Spots[i].Kind; if (k != SpotKind.Pools && k != SpotKind.Oysters || bed >= FireState.Beds) continue;
                int b = bed++, full = FireRules.Full(k == SpotKind.Pools ? ShellKind.Mussels : ShellKind.Oysters); if (f.GrowsOn(b) >= full) { growing[b] = 0f; continue; }
                if ((growing[b] += dt) >= FireRules.Regrows) { growing[b] = 0f; f.SetGrows(b, f.GrowsOn(b) + 1); }
            }
            if (!sea.FireLit) return;
            for (int i = 0; i < FireState.Stones; i++)
            {
                int n = f.Thing(i); if (n < 0) continue; float was = onStone[i], cooks = FireRules.Cooks(ItemCatalog.Numbered(n).Id); if (cooks <= 0f) continue;
                float now = onStone[i] = Mathf.Min(FireState.Burnt, was + dt * (was < FireState.Done ? FireState.Done / cooks : (FireState.Burnt - FireState.Done) / FireRules.Grace));
                if (was < FireState.Done && now >= FireState.Done) Good(n); if (was < FireState.Burnt && now >= FireState.Burnt) Burn(n);
                f.Lay(i, n, (int)now);
            }
            if (f.Pot != 0 && f.StewIn == f.Pot && f.Stew > 0 && f.StewFar < FireState.Done)
            {
                boiling += dt * FireState.Done / FireRules.StewSeconds; f.StewFar = (byte)Mathf.Min(FireState.Done, (int)boiling);
                if (f.StewFar >= FireState.Done) f.Stew = (byte)Mathf.Clamp(Mathf.CeilToInt(stewed * (f.Rich ? FireRules.Together : 1f) / FireRules.StewFeeds - 0.05f), 1, FireRules.MostStew);
                if (f.StewFar >= FireState.Done) sea.Made |= RaftRigs.StewMade;
            }
            if ((burning += dt) < FireRules.LogBurns) return;
            burning = 0f; ashes++; if (--sea.FireWood == 0) sea.FireLit = false;
        }
    }
}
