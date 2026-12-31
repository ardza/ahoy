using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Ahoy.AtSea;

namespace Ahoy.UI
{
    /// <summary>
    /// The captain's notebook. Open, it is held up at the foot of the screen while the world carries on: what was made of what, in pencil, and a ring round what could be
    /// made right now. Shut, the corner of a page shows for a moment when something new goes in. Whether it is open is the captain's business: Player/CaptainMake.cs.
    /// </summary>
    public sealed class BookView
    {
        const int Rows = 4, Spread = Rows * 2; const float Wide = 1000f, High = 640f, Down = 700f, Shows = 2.6f;
        sealed class Line { public RectTransform Rect; public readonly Image[] Pics = new Image[4], Marks = new Image[3]; public Image Ring; public Text Name; }

        readonly RectTransform _book, _corner; readonly CanvasGroup _group, _cornerGroup; readonly Line[] _lines = new Line[Spread]; readonly Image _new;
        readonly List<(Craft Craft, string Mate)> _pages = new List<(Craft, string)>(); readonly bool[] _ready = new bool[Crafts.All.Length]; readonly Queue<Craft> _written = new Queue<Craft>();
        float _up, _look, _shown = -1f, _turn = 1f; int _spread, _turns; bool _was, _first;

        public BookView(UiRoot ui)
        {
            var foot = new Vector2(0.5f, 0f); var mid = new Vector2(0.5f, 0.5f);
            _book = Kit.Box("Notebook", ui.Canvas, foot, foot, Vector2.zero, new Vector2(Wide, High)); _book.localScale = Vector3.one * 0.86f; _group = Kit.Group(_book, 0f); Kit.Pic("book", _book, Vector2.zero, new Vector2(Wide, High));
            for (int i = 0; i < Spread; i++)
            {
                var l = _lines[i] = new Line(); l.Rect = Kit.Box("line", _book, mid, mid, new Vector2(i < Rows ? -236f : 236f, 196f - i % Rows * 131f), new Vector2(410f, 126f));
                l.Ring = Kit.Pic("book_ring", l.Rect, new Vector2(136f, 9f), new Vector2(132f, 116f));
                for (int k = 0; k < 4; k++) l.Pics[k] = Kit.Pic("", l.Rect, Vector2.zero, new Vector2(84f, 84f)); for (int k = 0; k < 3; k++) l.Marks[k] = Kit.Pic(k < 2 ? "book_plus" : "book_to", l.Rect, Vector2.zero, k < 2 ? new Vector2(24f, 24f) : new Vector2(42f, 24f));
                l.Name = Kit.Words("", l.Rect, Kit.Body, 24f, Kit.Hex("4a3322"), TextAnchor.MiddleCenter, mid, mid, new Vector2(136f, -50f), false);
            }
            var corner = new Vector2(1f, 0f); _corner = Kit.Box("Notebook corner", ui.Safe, corner, corner, new Vector2(20f, -220f), new Vector2(210f, 210f)); _cornerGroup = Kit.Group(_corner, 0f);
            Kit.Pic("book_corner", _corner, Vector2.zero, new Vector2(210f, 210f)); _new = Kit.Pic("", _corner, new Vector2(-8f, 12f), new Vector2(128f, 128f)); _corner.localRotation = Quaternion.Euler(0f, 0f, -7f);
            CraftBook.Written += Write;
        }
        public void Dispose() => CraftBook.Written -= Write;

        void Write(Craft c) => _written.Enqueue(c);
        /// Drawn if somebody has drawn it, and otherwise the picture it has everywhere else.
        /// Something that has no picture yet: a patch on a board stands for it.
        static Sprite Picture(string id) => Kit.Sprite("sketch_" + id) ?? Kit.Sprite("item_" + id) ?? (AtSea.Crafts.Find(id) >= 0 ? Kit.Sprite("sketch_tarred_patch") : null);
        static string First(string part) { if (part == "fish") return "fish_silver"; if (part == "fire") return "fire"; int to = part.IndexOf('|'); return to < 0 ? part : part.Substring(0, to); }

        public void Tick(float dt)
        {
            var me = Captain.Instance; bool open = me != null && me.Reads && !Run.Paused;
            if (open)
            {
                if (!_was) { Fill(me); _turns = me.BookTurns; _spread = 0; for (int i = 0; i < _pages.Count && _spread == 0; i++) if (Ready(i)) _spread = i / Spread; _first = _spread == 0; _look = 0.4f; Lay(); }
                if (me.BookTurns != _turns)
                {
                    _turns = me.BookTurns; int last = Mathf.Max(0, (_pages.Count - 1) / Spread);
                    // Opened further on than the start, it goes round once before it shuts.
                    if (_spread < last) { _spread++; Turned(); } else if (!_first) { _spread = 0; _first = true; Turned(); } else me.CloseBook();
                }
                if ((_look -= dt) <= 0f) { _look = 0.4f; Fill(me); Lay(); }
            }
            _was = open; _up = Mathf.MoveTowards(_up, open ? 1f : 0f, dt * 4.5f); _turn = Mathf.MoveTowards(_turn, 1f, dt * 6f);
            _group.Show(Mathf.Clamp01(_up * 3f)); if (_up > 0f) { _book.anchoredPosition = new Vector2(0f, -Down + (Down - 36f) * Ease.InOut(_up)); foreach (var l in _lines) l.Name.canvasRenderer.SetAlpha(_turn); }
            Corner(dt, open);
        }

        void Turned() { _turn = 0f; Sfx.PlayUi("page", 0.9f); Lay(); }
        bool Ready(int i) => _ready[System.Array.IndexOf(Crafts.All, _pages[i].Craft)];

        void Fill(Captain me)
        {
            CraftBook.Open(Raft.Current != null ? Raft.Current.Crew : null, _pages); var making = LegSea.Current?.Making; if (making != null) making.Ready(me, Net.Duo.Me, _ready); else System.Array.Clear(_ready, 0, _ready.Length);
        }

        void Lay()
        {
            for (int i = 0; i < Spread; i++)
            {
                var l = _lines[i]; int n = _spread * Spread + i; bool on = n < _pages.Count; if (l.Rect.gameObject.activeSelf != on) l.Rect.gameObject.SetActive(on); if (!on) continue;
                var (c, mate) = _pages[n]; int parts = Mathf.Min(3, c.Parts.Length); float size = parts > 2 ? 66f : 84f, step = parts > 2 ? 82f : 108f, x = -160f - (parts > 2 ? 10f : 0f);
                for (int k = 0; k < 4; k++)
                {
                    var p = l.Pics[k]; bool there = k == 3 || k < parts; p.enabled = there; if (!there) continue; p.sprite = Picture(k == 3 ? c.Id : First(c.Parts[k])); p.enabled = p.sprite != null;
                    p.rectTransform.sizeDelta = Vector2.one * (k == 3 ? 92f : size); p.rectTransform.anchoredPosition = new Vector2(k == 3 ? 136f : x + k * step, 9f);
                }
                for (int k = 0; k < 2; k++) { l.Marks[k].enabled = k < parts - 1; l.Marks[k].rectTransform.anchoredPosition = new Vector2(x + (k + 0.5f) * step, 9f); }
                l.Marks[2].enabled = parts > 0; l.Marks[2].rectTransform.anchoredPosition = new Vector2((x + (parts - 1) * step + size * 0.5f + 82f) * 0.5f, 9f);
                l.Ring.enabled = Ready(n); l.Name.text = mate == null ? c.Name : c.Name + " (" + Kit.SpeakerName(mate) + ")";
            }
        }

        /// A pencil at work, and the corner of the page. Nothing to read and nothing to press.
        void Corner(float dt, bool open)
        {
            if (_shown < 0f && _written.Count > 0 && !open && Run.State == RunState.Sea) { _new.sprite = Picture(_written.Dequeue().Id); _new.enabled = _new.sprite != null; _shown = 0f; Sfx.PlayUi("pencil", 0.8f); }
            if (_shown < 0f) { _cornerGroup.Show(0f); return; }
            _shown += dt; if (_shown > Shows || open) { _shown = -1f; return; } float k = Ease.InOut(Mathf.Clamp01(Mathf.Min(_shown / 0.35f, (Shows - _shown) / 0.45f)));
            _cornerGroup.Show(Mathf.Clamp01(k * 2f)); _corner.anchoredPosition = new Vector2(24f, -225f + 195f * k); _new.canvasRenderer.SetAlpha(Mathf.Clamp01((_shown - 0.25f) / 0.6f));
        }
    }
}
