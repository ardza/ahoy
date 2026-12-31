// One button, several things to do: which of them wins, by the real captain and the real buttons with everything switched on. "PaddleTests buttons".
using System.Linq;
using System.Reflection;
using Ahoy;
using Ahoy.AtSea;
using UnityEngine;

static partial class Program
{
    static void Crack(int log) { var rig = typeof(LegSea).GetField("shark", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Sea); if (rig == null) { Sea.Leg.Voyage.WearNow[log] = WearStage.Cracked; Rest(12); return; } ((LegShark)rig.GetType().GetField("mind", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(rig)).Wear[log] = WearStage.Cracked; Rest(12); }
    static int Mended => State.Raft.Mends;
    static void Before(int log) { var p = RaftState.At((HurtKind)1, log); var i = new Vector2(Mathf.Clamp(p.x * 0.55f, -1.4f, 1.4f), Mathf.Clamp(p.y * 0.55f, -1.2f, 1.2f)); Stand(i.x, i.y, Mathf.Atan2(p.x - i.x, p.y - i.y) * Mathf.Rad2Deg); Rest(20); }
    /// Into the hands and nowhere else.
    static void Have(params string[] ids) { foreach (var id in ids) { if (id == "map") { Sea.Chart.Begin(0); Sea.Chart.Give(ItemCatalog.MapNumber, 0); Rest(12); } else if (id == "pole") Into(ItemCatalog.PoleNumber); else if (id == "driftwood") Into(ItemCatalog.All.Count); else Take(id); } }
    static void Book() { Controls.BookDown = true; Press(false); Controls.BookDown = false; Rest(2); }
    static void Throwing() { Controls.ThrowDown = true; Press(false); Controls.ThrowDown = false; Rest(30); }

    static void Buttons()
    {
        var was = _more; _more = LegMore.Making | LegMore.WashedUp | LegMore.Fire; Dt = 1 / 60f; Using.Enabled = true; Fishing.Enabled = Swing.Enabled = true; Fishing.Bare = false; SharkMemory.Always = false; bool Reading() => Captain.Reading; string say = "";
        void Fresh(params string[] haul) { Using.Cargo = false; Aboard(4, haul); Stand(0f, 0f, 0f); while (CaptainHands.Own.Active != null) { Drop(); Rest(25); } Using.Cargo = true; }

        // The map open: what puts it away only puts it away.
        Fresh("spyglass"); Have("map"); Tap(); Rest(4); Check(Reading(), "the map is open: " + Me.UseWords); Drop(); Rest(25); Check(!Reading() && Holds("map"), "Drop shuts the map and keeps it: " + About);
        Tap(); Rest(4); Throwing(); Check(!Reading() && Holds("map"), "Throw too: " + About); Have("spyglass"); Rest(20); say = Me.UseWords; Check(say == "Look at the map. Hold: spyglass", "map and spyglass, the words: " + say); Tap(); Rest(4); Check(Reading(), "a tap is the map"); Tap(); Rest(4); Press(true); for (int i = 0; i < 40; i++) Press(true); Check(!Reading() && Field<UsePress>(Me, "_use").Looking, "a hold is the glass"); Press(false); Rest(20);

        // The notebook open: the same, for Drop, Throw and Use.
        Fresh("water", "hammer"); Have("water"); Body.Water = 0.4f; Rest(5); Book(); Check(Me.Reads, "the book is open"); Drop(); Rest(20); Check(!Me.Reads && Holds("water"), "Drop shuts the book and keeps what is held: " + About); Book(); Throwing(); Check(!Me.Reads && Holds("water"), "so does Throw");
        Book(); float thirst = Body.Water; Tap(); Rest(60); Check(!Me.Reads && Body.Water <= thirst, $"Use shuts the book and drinks nothing: {thirst:0.00} {Body.Water:0.00}"); Tap(); Rest(90); Check(Body.Water > thirst, $"the next tap drinks: {Body.Water:0.00}");

        // Mending and swinging with the same hammer: hold mends, tap swings. The words name the mending.
        Fresh("hammer"); Crack(10); Have("driftwood", "hammer"); Before(10); say = Me.UseWords; Check(say.StartsWith("Hold"), "hammer and wood at a cracked log: " + say); int m = Mended; Hold(4f); Rest(10); Check(Mended == m + 1, $"a hold mends: {m} {Mended}, {About}"); m = Mended; Rest(20); Tap(); Rest(4); Check(Mended == m, "a tap doesn't");

        // The pole in one hand and what mends in the other, at the edge, over the water: mending first, then the line.
        Fresh("tar", "blanket"); Have("pole"); State.Raft.SetLeak(1, (LeakStage)2); { var t = Sea.Leg.Voyage.Timbers; t.State.SetLeak(1, (LeakStage)2); } Have("tar"); var q = RaftState.At((HurtKind)3, 1); Stand(q.x * 0.55f, q.y * 0.55f, Mathf.Atan2(q.x * 0.45f, q.y * 0.45f) * Mathf.Rad2Deg); Rest(20); say = Me.UseWords; m = Mended; Hold(5f); Rest(10); Check(Mended == m + 1, $"tar for the leak with the pole in the other hand: {say}, {Me.Rod}, {About}");

        // Throw out at sea is the paddle: nothing goes overboard, whatever is in the hands.
        Fresh("tar", "hammer"); Have("hammer"); Stand(1.4f, 0f, 90f); InputReader.ThrowHeld = true; Controls.ThrowDown = true; Press(false); Controls.ThrowDown = false; Rest(60); Check(Me.Paddling, "holding Throw at the edge paddles"); InputReader.ThrowHeld = false; Rest(60); Check(!Me.Paddling && Here("hammer") != null, "and the hammer is still about: " + About);
        // Grab at a full raft while paddling takes nothing up.
        Stand(1.4f, 0f, 90f); while (CaptainHands.Own.Active != null) { Drop(); Rest(25); } InputReader.ThrowHeld = true; Controls.ThrowDown = true; Press(false); Controls.ThrowDown = false; for (int i = 0; i < 30; i++) Press(false); for (int i = 0; i < 20; i++) Press(false, i % 4 < 2); Check(Me.Paddling && CaptainHands.Own.Active == null, "Grab while paddling takes nothing: " + About); InputReader.ThrowHeld = false; Rest(30);
        _more = was; Run.RequestTitle(); Rest(4);
    }
}
