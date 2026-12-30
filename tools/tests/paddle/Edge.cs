// A raft packed full to every edge, and the two buttons there: Throw rows and never takes or loses a thing, Grab takes and never rows. "PaddleTests edge".
using System;
using System.Collections.Generic;
using System.Linq;
using Ahoy;
using Ahoy.AtSea;
using UnityEngine;

static partial class Program
{
    /// Where each of the raft's things is: aboard, in the right hand, in a pocket.
    static string Where()
    {
        var own = CaptainHands.Own; string In(ItemObject i) { for (int k = 0; k < own.Count; k++) if (own.ItemAt(k) == i) return own.SlotAt(k).ToString(); return i.Aboard ? "aboard" : i.Held ? "held" : "LOOSE"; }
        return string.Join(" ", ItemSpawner.Live.Where(i => i != null && i.Number >= 0 && i.Number < ItemCatalog.All.Count && i.gameObject.activeInHierarchy).OrderBy(i => i.Number).Select(i => i.Def.Id + ":" + In(i)));
    }
    static void Aim(bool on) => Controls.AimHeld = on;
    static bool GetIn(string id) { Using.Cargo = true; bool ok = Me.TakeFromRaft(Thing(id)); Using.Cargo = false; Rest(16); return Check(ok && InHands(id), id + " in hand"); }
    static void Empty() { while (CaptainHands.Own.Active != null) { Drop(); Rest(25); } }

    static void FullEdges()
    {
        Using.Enabled = true; Using.Cargo = false; var full = ItemCatalog.All.Select(d => d.Id).Distinct().ToArray(); int spots = 0, over = 0, took = 0; float hx = ShipLayout.RaftSize.x * 0.5f, hz = ShipLayout.RaftSize.y * 0.5f;
        var stands = new List<(string Name, float X, float Z)>();
        for (float z = -hz + 0.25f; z <= hz - 0.25f; z += 0.25f) { stands.Add(("port", -hx + 0.3f, z)); stands.Add(("starboard", hx - 0.3f, z)); }
        for (float x = -hx + 0.25f; x <= hx - 0.25f; x += 0.25f) { stands.Add(("bow", x, hz - 0.3f)); stands.Add(("stern", x, -hz + 0.3f)); }

        foreach (float dt in new[] { 1 / 60f, 1 / 30f })
        {
            Dt = dt; Aboard(4, full);
            foreach (var s in stands) foreach (float view in new[] { 0f, 90f, 180f, 270f })
                {
                    spots++; string at = $"{1 / dt:0}/s, {s.Name} {s.X:0.00} {s.Z:0.00}, view {view:0}"; Stand(s.X, s.Z, view); Me.Rig.Pitch = 20f; Rest(2); bool cargo = Me.FocusItem != null; if (cargo) over++; string was = Where();
                    // A tap and a hold of Throw: she rows, and everything is where it was.
                    Row(true); Row(false); Rest(3); for (float t = 0f; t < 0.5f; t += dt) Row(true); Check(Me.Paddling, $"{at}: Throw held rows; at {Boat.InverseTransformPoint(Me.transform.position)}, aboard {Me.OnRaft}, water {Me.InWater}, act {Me.Act}, holds {Field<object>(Me, "_holding")}, asks {Field<bool>(Me, "_asks")}, wheel {Me.EmoteWheelOpen}"); Check(Where() == was, at + ": rowing moves cargo"); Row(false); Rest(12); Check(!Me.Paddling && Where() == was, at + ": and after it");
                    // Grab, held as long as anybody holds it: at once in the hands, and nobody kneels.
                    Stand(s.X, s.Z, view); Me.Rig.Pitch = 20f; Rest(2); var it = Me.FocusItem; Press(false, true); if (it != null) { took++; Check(CaptainHands.Own.Has(it), at + $": Grab takes the {it.Def.Id} at once"); }
                    for (float t = 0f; t < 0.6f; t += dt) { Press(false, true); Check(!Me.Paddling, at + ": Grab rows"); } Press(false); Check(CaptainHands.Own.Count <= 1, at + ": and only the one"); Empty(); Check(!Where().Contains("LOOSE"), at + ": put back");
                }

            // With something in the hands, in every place and also in the middle: it is laid down, and comes back.
            Rest((int)(2.5f / dt)); Check(!Captain.Eating, "done eating"); // the last Grab may have been a meal
            foreach (var hold in new[] { new[] { "keg" }, new[] { "hammer", "saw" }, new[] { "harpoon" }, new[] { "cutlass" }, new[] { "limes", "spyglass" }, new[] { "oar" }, new[] { "lantern", "limes" } })
            {
                Empty(); foreach (var id in hold) GetIn(id); string was = Where(), what = $"{1 / dt:0}/s, holding {string.Join(" and ", hold)}"; bool oar = hold[0] == "oar", pockets = hold[0] == "limes";
                foreach (var s in stands.Where((x, i) => i % 5 == 0).Append(("the middle", 0f, 0f)).Append(("the middle", 0.4f, -0.3f)))
                {
                    string at = $"{what}, {s.Item1} {s.Item2:0.00} {s.Item3:0.00}"; Stand(s.Item2, s.Item3, 40f); bool middle = s.Item1 == "the middle";
                    Row(true); Row(true); Row(false); Rest(20); Check(Where() == was, $"{at}: a tap changes something\n   {was}\n   {Where()}");
                    for (float t = 0f; t < 2.2f; t += dt) Row(true); Check(Me.Paddling == (oar || !middle), $"{at}: rows {Me.Paddling}");
                    if (Me.Paddling)
                    {
                        if (!pockets) Check(CaptainHands.Own.Active == null || CaptainHands.Own.SlotAt(0) == CarrySlot.Pocket, at + ": both hands are free"); Check(Thing(hold[0]).Aboard || pockets, at + ": it is with the cargo"); Check(Sea.State.Oar, at + ": there is an oar to row with");
                        var p = Boat.InverseTransformPoint(Me.transform.position); Check(Mathf.Min(hx - Mathf.Abs(p.x), hz - Mathf.Abs(p.z)) < 0.6f, $"{at}: at the edge, {p}"); Check(Sea.Stroke > 0f, at + ": and she pulls");
                    }
                    Row(false); Rest((int)(0.4f / dt)); Check(Where() == was, $"{at}: afterwards it is in the same hands\n   {was}\n   {Where()}");
                }
                // Clicking wildly, jumping about: nothing ever goes over the side.
                for (int k = 0; k < 120; k++) { Controls.JumpDown = k % 17 == 3; InputReader.JumpHeld = k % 17 < 6; Row(k % 5 < 2 + k % 3, new Vector2(Mathf.Sin(k), Mathf.Cos(k * 0.7f))); if (!Check(!Where().Contains("LOOSE"), $"{what}: clicking wildly loses it at {k}, {string.Join(" ", Where().Split(' ').Where(x => x.Contains("LOOSE")))}, at {Boat.InverseTransformPoint(Me.transform.position)}, aboard {Me.OnRaft}, water {Me.InWater}, act {Me.Act}, it at {string.Join(" ", ItemSpawner.Live.Where(q => q != null && !q.Aboard && !q.Held && q.gameObject.activeInHierarchy).Select(q => Boat.InverseTransformPoint(q.transform.position)))}")) break; } Controls.JumpDown = InputReader.JumpHeld = false; Row(false); Rest(40); Check(!Where().Contains("LOOSE"), what + ": all there");
            }

            // Knocked over while rowing: it stays with the cargo.
            Empty(); GetIn("hammer"); Stand(-hx + 0.3f, 0f, 0f); for (float t = 0f; t < 0.6f; t += dt) Row(true); Check(Me.Paddling, "rowing"); Me.Stumble(new Vector3(0.4f, 1f, 0f), 0.6f); Row(true); Row(false); Rest((int)(2.5f / dt)); Check(Thing("hammer").Aboard, "knocked over, the hammer is still aboard");

            // On purpose, by aiming first: it flies, once, and only that. Then the button rows again.
            Empty(); GetIn("saw"); Stand(hx - 0.3f, 0f, 90f); var saw = Thing("saw"); Aim(true); Rest(6); Check(Me.Aiming, "aiming aboard"); Row(true); for (int i = 0; i < 12; i++) Row(true); Check(!saw.Held && !saw.Aboard, $"{1 / dt:0}/s: aimed, it is thrown"); Check(!Me.Paddling, "and that press doesn't row as well"); Aim(false); for (int i = 0; i < 20; i++) Row(true); Check(!Me.Paddling, "nor when the aim is let go"); Row(false); Rest(10); Row(true); Check(Me.Paddling, "a fresh press rows"); Row(false); Rest(20);
            // Aim pressed in the middle of rowing: nothing flies.
            GetIn("limes"); string kept = Where(); Stand(hx - 0.3f, 0f, 90f); for (int i = 0; i < 20; i++) Row(true); Aim(true); for (int i = 0; i < 20; i++) Row(true); Check(Me.Paddling && Where() == kept, "aim while rowing does nothing"); Aim(false); Row(false); Rest(20);
        }
        Console.WriteLine($"{spots} places round a full raft, {over} with something in reach, {took} taken by Grab"); Check(over > spots / 2, "most places have cargo in reach"); Using.Enabled = false; Dt = 1 / 60f;
    }
}
