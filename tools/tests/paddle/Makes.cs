// Making things by hand, by the real captain and the real buttons, alone. "PaddleTests make".
using System;
using System.Linq;
using Ahoy;
using Ahoy.AtSea;
using UnityEngine;

static partial class Program
{
    static LegState State => Sea.State;
    static int Number(string id) => ItemCatalog.All.FindIndex(d => d.Id == id);
    static string About => string.Join(" ", ItemSpawner.Live.Where(i => i != null && i.Number >= 0 && i.gameObject.activeInHierarchy && (i.Aboard || i.Held)).OrderBy(i => i.Number).Select(i => i.Def.Id + (i.Aboard ? "/raft" : i.Held ? "/hand" : "/lies")));
    /// On the raft or in the hands: not what the sea has laid on the beach.
    static ItemObject Here(string id) => ItemSpawner.Live.FirstOrDefault(x => x != null && x.Def.Id == id && x.gameObject.activeInHierarchy && (x.Aboard || CaptainHands.Own.Has(x)));
    static bool Holds(string id) => CaptainHands.Own.Has(Here(id));
    static bool Lies(string id) { var t = Here(id); return t != null && t.Aboard; }
    static void Into(int n) { var it = ItemSpawner.Bring(n, Me.transform.position + Vector3.up, Quaternion.identity, Sea.transform); CaptainHands.Own.Receive(it, true); Rest(12); }
    static void Take(string id) { Check(Me.TakeFromRaft(Here(id)), id + " can be taken: " + About); Rest(20); }
    /// Holds Use for so long, or until something was made. Seconds it took.
    static float Hold(float seconds) { uint made = State.Made; var rigs = State.Rigs; float t = 0f; for (; t < seconds; t += Dt) { Press(true); if (State.Made != made || State.Rigs.First != rigs.First || State.Rigs.Second != rigs.Second) { t += Dt; break; } } Press(false); Rest(2); return t; }
    static void By(string id) { var p = Boat.InverseTransformPoint(Here(id).transform.position); var from = new Vector3(Mathf.Clamp(p.x * 0.4f, -1.2f, 1.2f), 0f, Mathf.Clamp(p.z * 0.4f, -1f, 1f)); Stand(from.x, from.z, Mathf.Atan2(p.x - from.x, p.z - from.z) * Mathf.Rad2Deg); Rest(12); }
    static bool Made(string id) => (State.Made >> Crafts.Find(id) & 1) == 1;
    static void Once(string at) { var n = ItemSpawner.Live.Where(i => i != null && i.Number >= 0 && i.gameObject.activeInHierarchy).Select(i => i.Number).ToArray(); Check(n.Distinct().Count() == n.Length, at + ": nothing is there twice"); }

    /// Pointed down the wind, where the island gives no lee.
    static void PushOut() { Sea.Leg.Voyage.PutLeg(Sea.Plan.Island.At - Chart2.Dir(Sea.Plan.Chart.FirstHeading) * 260f, Sea.Plan.Chart.FirstHeading); Press(false); }

    static void Makings()
    {
        Using.Enabled = true; _more = LegMore.Making | LegMore.WashedUp | LegMore.Fire | LegMore.Shark; Check(RaftRigs.StewMade == 1u << Crafts.Find("stew"), "the stew's bit is the stew's"); SharkMemory.Always = false;
        foreach (float dt in new[] { 1 / 60f, 1 / 30f, 1 / 144f })
        {
            Dt = dt; string at = $"{1 / dt:0}/s ";
            // Rain catcher: the cloth in hand, the barrel stands there.
            _more &= ~LegMore.Shark; /* seven minutes with nobody at the edge: it would drag the barrel off */ CraftBook.Forget(); Aboard(4, "sailcloth", "barrel", "water"); By("barrel"); Take("sailcloth"); By("barrel");
            Check(Me.UseWords == "Hold", at + "cloth at the barrel: " + Me.UseWords); Tap(); Rest(10); Check(!State.Rigs.Has(RigKind.Catcher), at + "a tap makes nothing"); Hold(0.7f); Rest(5); Check(!State.Rigs.Has(RigKind.Catcher) && Holds("sailcloth"), at + "let go of too soon, nothing is made and nothing is lost");
            float took = Hold(4f); Check(State.Rigs.Has(RigKind.Catcher), at + "the rain catcher stands: " + About); Check(took > 1.7f && took < 2.3f, $"{at}in {took:0.00} s"); Check(!Holds("sailcloth") && Here("sailcloth") == null && Lies("barrel"), at + "the cloth is on it, the barrel under it: " + About); Check(Made("rain_catcher") && CraftBook.Knows("rain_catcher"), at + "and it is in the book");
            float had = Sea.Leg.Voyage.Stores.Drinks; float until = State.Time + 420f; while (State.Time < until) { Body.Food = Body.Water = 1f; Press(false); if (Run.State != RunState.Sea) break; if (Sea.Leg.Voyage.Stores.Drinks > had + 2f) break; }
            Check(Sea.Leg.Voyage.Stores.Drinks > had + 1.5f, $"{at}rain fills it: {had:0.0} to {Sea.Leg.Voyage.Stores.Drinks:0.0} by {State.Time:0} s, {Run.State}, broken up {State.Raft.Wrecks} times, water {State.Raft.Water:0.0}, {Showers.At(Sea.Plan.Seed, State.Time)}, {About}, {State.Rigs.First:x}"); Once(at);
            // Down again.
            By("barrel"); Drop(); Check(Me.UseWords == "Hold to take down", at + "with empty hands: " + Me.UseWords); Hold(3f); Check(!State.Rigs.Has(RigKind.Catcher) && Lies("sailcloth") && Lies("barrel"), at + "taken down it is two things again: " + About); Once(at);

            _more |= LegMore.Shark;
            // A float, with the rope in hand; then one more person's worth of ride. Then the barrel carried and the rope lying there.
            Aboard(4, "barrel", "rope", "keg"); By("barrel"); Take("rope"); By("barrel"); float low = Sea.Leg.Voyage.Ride; took = Hold(4f); Check(State.Rigs.Has(RigKind.Float), at + "the float is on: " + About); Rest(3); Check(Sea.Leg.Voyage.Ride < low - 0.15f, $"{at}she rides higher: {low:0.00} {Sea.Leg.Voyage.Ride:0.00}"); Check(Here("barrel") == null && Here("rope") == null, at + "both are in it"); Once(at);
            Stand(-1.2f, -0.15f, -90f); Rest((int)(0.4f / Dt)); Check(Me.UseWords == "Hold to take down", at + "at the float: " + Me.UseWords); Hold(3f); Check(Lies("barrel") && Lies("rope"), at + "and off again: " + About);
            Take("barrel"); By("rope"); Hold(4f); Check(State.Rigs.Has(RigKind.Float), at + "the other way round too: " + About); Once(at);

            // The sail, of either cloth.
            foreach (var cloth in new[] { "sailcloth", "blanket" })
            {
                Aboard(4, cloth, "oar"); By("oar"); Take(cloth); By("oar"); Hold(4f); Check(State.Rigs.Has(RigKind.Sail), $"{at}{cloth} and an oar: {About}"); Once(at);
                PushOut(); for (float t = 0f; t < 12f; t += Dt) Press(false); var with = Vector2.Dot(State.Drift, Chart2.Dir(State.Heading)); Sea.Making.TakeDown(RigKind.Sail); for (float t = 0f; t < 12f; t += Dt) Press(false); var bare = Vector2.Dot(State.Drift, Chart2.Dir(State.Heading)); Check(with > bare + 0.25f, $"{at}it draws: {with:0.00} m/s with it, {bare:0.00} without"); Once(at);
            }

            // Bait on a rope.
            Aboard(4, "rope"); Stand(0f, -0.6f, 180f); Take("rope"); Check(Me.UseWords == "", at + "a rope alone is good for nothing: " + Me.UseWords); int fish = ItemCatalog.FirstFish + 1; var f = ItemSpawner.Bring(fish, Boat.TransformPoint(new Vector3(0f, 0.3f, -1f)), Quaternion.identity, Sea.transform); Raft.Current.Take(f); Rest(20); By("fish_silver");
            Check(Me.UseWords == "Hold", at + "a rope and a fish: " + Me.UseWords); Hold(4f); Check(State.Rigs.Baited, at + "is a lure: " + About); Once(at);

            // A spear, a torch and a rope.
            Aboard(4, "cutlass", "blanket", "lantern"); Stand(0f, 0f, 0f); Into(ItemCatalog.FirstBranch); Check(Holds("branch"), at + "a branch in hand: " + About); By("cutlass"); Me.Rig.Yaw += 0f; string words = Me.UseWords; Hold(4f); bool spear = Holds("spear"), torch = Holds("torch"); Check(spear || torch, $"{at}something comes of it ({words}): {About}"); Check(Here("cutlass") != null && Here("blanket") != null && Here("branch") == null, at + "blade and cloth are still there, the branch isn't: " + About); Once(at);
            Aboard(4, "blanket", "lantern"); Stand(0f, 0f, 0f); Into(ItemCatalog.FirstBranch); By("blanket"); Hold(4f); Check(Holds("torch") && Lies("blanket"), at + "a torch: " + About); Check(!Here("torch").Lit, at + "it isn't burning yet");
            var lamp = Here("lantern"); lamp.Lit = false; Rest(40); Check(Me.UseWords == "", at + "nothing to light it with: " + Me.UseWords); Tap(); Rest(3); Check(!Here("torch").Lit, at + "it doesn't light by itself"); lamp.Lit = true; By("lantern"); Tap(); Rest(3); Check(Here("torch").Lit, at + "but at a lantern it does: " + Me.UseWords); lamp.Lit = false;
            for (float t = 0f; t < LegMaking.TorchBurns + 2f && Here("torch") != null; t += Dt) { Body.Food = Body.Water = 1f; Press(false); } Check(Here("torch") == null, at + "it burns down: " + About); Once(at);
            Aboard(4, "blanket"); Stand(0f, 0f, 0f); Into(ItemCatalog.FirstVine); var v = ItemSpawner.Bring(ItemCatalog.FirstVine + 1, Boat.TransformPoint(new Vector3(0f, 0.2f, 0.6f)), Quaternion.identity, Sea.transform); Raft.Current.Take(v); Rest(20); Me.Rig.Yaw += 0f; { var q = Boat.InverseTransformPoint(v.transform.position); Stand(q.x * 0.4f, q.z * 0.4f, Mathf.Atan2(q.x, q.z) * Mathf.Rad2Deg); Rest(12); } Hold(4f); Check(Holds("rope"), at + "two vines are a rope: " + About); Check(Here("vine") == null, at + "and no vine is left: " + About); Once(at);

            // A patch over a sound raft: nobody offers it. Over a bitten one: they do, and it holds.
            Aboard(4, "tar", "sailcloth"); By("tar"); Take("sailcloth"); By("tar"); Check(Me.UseWords == "", at + "nothing to patch: " + Me.UseWords);
            { int place = -1; float best = 9f; var me = Boat.InverseTransformPoint(Me.transform.position); for (int i = 0; i < RaftWear.Places; i++) { var s = SharkRules.Spot(i / RaftWear.Along, i % RaftWear.Along); float d = (s - new Vector2(me.x, me.z)).magnitude; if (d < best) { best = d; place = i; } }
              Sea.Leg.Voyage.WearNow[place] = WearStage.Cracked; Rest(3); Check(State.Wear[place] == WearStage.Cracked, at + "it is cracked there"); var spot = SharkRules.Spot(place / RaftWear.Along, place % RaftWear.Along); Stand(spot.x * 0.75f, spot.y * 0.75f, Mathf.Atan2(spot.x, spot.y) * Mathf.Rad2Deg); Rest(20); string offered = Me.UseWords; int mends = State.Raft.Mends; Hold(4f); Rest(4); Check(State.Raft.Mends == mends + 1, $"{at}patched ({offered}, {best:0.0} m, place {place}): {State.Wear[place]}; {About}"); Check(Here("sailcloth") != null && Here("tar") != null, at + "there is cloth and tar left for more: " + About); }
        }
        // The book: opens, is walked about with, turns, and is put away by whatever else they do.
        Dt = 1 / 60f; Aboard(4, "sailcloth", "barrel"); Stand(0f, 0f, 0f); Rest(20); void Book() { Controls.BookDown = true; Press(false); Controls.BookDown = false; Press(false); }
        Book(); Check(Me.Reads, "the book opens"); var from = Me.transform.position; for (int i = 0; i < 20; i++) Press(false, false, new Vector2(0f, 1f)); Check(Me.Reads && (Me.transform.position - from).magnitude > 0.3f, "and one walks with it"); int turns = Me.BookTurns; Book(); Check(Me.Reads && Me.BookTurns == turns + 1, "a page turned"); Tap(); Check(!Me.Reads, "anything else puts it away");
        var ready = new bool[Crafts.All.Length]; Sea.Making.Ready(Me, 0, ready); Check(ready[Crafts.Find("rain_catcher")] && !ready[Crafts.Find("float")] && !ready[Crafts.Find("spear")], "it knows what is to hand");
        CraftBook.Forget(); var pages = new System.Collections.Generic.List<(Craft Craft, string Mate)>(); CraftBook.Open(new[] { "oda", "doc", "pip" }, pages); Check(pages.Count == 6 && pages[0].Mate == "oda", "two from each of the crew, " + pages.Count); CraftBook.Learn(1u << Crafts.Find("float")); CraftBook.Open(new[] { "oda" }, pages); Check(pages.Count == 2 && pages[0].Craft.Id == "float" && pages[0].Mate == null, "what they made themselves is theirs, and there once"); CraftBook.Forget();
        _more = LegMore.None; Using.Enabled = false;
    }
}
