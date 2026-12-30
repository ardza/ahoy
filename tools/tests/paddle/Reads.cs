// The map by the real button: made, opened, walked with, put away by whatever else they do.
using System.Linq;
using Ahoy;
using Ahoy.AtSea;
using UnityEngine;

static partial class Program
{
    static void Reads()
    {
        var was = _more; _more |= LegMore.Making | LegMore.Fire; Dt = 1 / 60f; Aboard(4, "sailcloth", "hammer"); Stand(0f, 0.2f, 0f); while (CaptainHands.Own.Active != null) { Drop(); Rest(25); }
        Tap(); Rest(10); Check(!Captain.Reading && Me.UseWords != "Look at the map", "no map, nothing to open"); if (!Check(Sea.Chart != null, "there is a chart to be made")) { _more = was; return; }
        Sea.Chart.Begin(0); Sea.Chart.Give(ItemCatalog.MapNumber, 0); Rest(20); Check(InHands("map"), "the map is theirs"); Check(Me.UseWords == "Look at the map", "the words beside the button: " + Me.UseWords);
        Tap(); Rest(4); Check(Captain.Reading, "a tap opens it"); Check(Me.UseWords == "Put the map away", "and the words say how to put it away: " + Me.UseWords);
        var from = Me.transform.position; for (int i = 0; i < 30; i++) Frame(false, new Vector2(0f, 1f)); Rest(5); Check(Captain.Reading && (Me.transform.position - from).magnitude > 0.2f, $"they walk with it open, {(Me.transform.position - from).magnitude:0.00} m");
        Tap(); Rest(4); Check(!Captain.Reading && InHands("map"), "another tap puts it away"); Stand(0f, 0.2f, 0f);
        for (int k = 0; k < 6; k++) { Tap(); Rest(4); Check(Captain.Reading == (k % 2 == 0), "open and shut " + k); }
        Using.Cargo = true; Check(Me.TakeFromRaft(Thing("hammer")), "a hammer in hand"); Using.Cargo = false; Rest(20); Tap(); Rest(4); Check(!Captain.Reading, "not with full hands"); Drop(); Rest(25); Tap(); Rest(4); Check(Captain.Reading, "but with free ones");
        Run.RequestTitle(); Rest(4); Check(!Captain.Reading, "shut at the menu"); _more = was;
    }
}
