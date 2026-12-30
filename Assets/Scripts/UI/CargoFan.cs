using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Ahoy.UI
{
    /// <summary>
    /// What is on the raft, looked over while the button is held: five kinds round the captain, and the things of the one pointed at
    /// beyond them. Let go on a thing, and the captain takes it off the raft. Which kind each belongs to: CargoTable.
    /// </summary>
    public sealed class CargoFan
    {
        const float KindPlate = 118f, BigPlate = 126f, SmallPlate = 104f, PocketPlate = 90f, Share = 0.8f, NameHeight = 52f, NameText = 30f, Rise = 36f;

        sealed class Plate
        {
            public RectTransform Rect; public CanvasGroup Group; public Image Back, Pic; public Spring Grow; public float Size;
            public readonly Image[] Digits = new Image[2]; public int Said = -1;
        }
        sealed class Stack { public ItemDef Def; public int Place, Count; }
        /// More than this round one kind is too many to look over: then all fish share one plate.
        const int Plenty = 8; bool _oneFish, _wouldBeOne; ItemDef _aFish;

        readonly RectTransform _root, _name, _dot; readonly CanvasGroup _group, _nameGroup; readonly Text _word; string _said = "";
        readonly Plate[] _kinds = new Plate[CargoTable.Kinds.Length], _things = new Plate[CargoPick.Most];
        readonly CargoPick _pick = new CargoPick(); readonly int[] _counts = new int[CargoTable.Kinds.Length];
        // The open kind's things keep their places until it closes, so that nothing slides under the pointer when the friend takes one.
        readonly List<Stack> _open = new List<Stack>(CargoPick.Most), _spare = new List<Stack>(CargoPick.Most);
        int _shown = -1, _wasKind = -1, _wasThing = -1; float _alpha, _out; Spring _swell = new Spring(0f); bool _was, _wasOpen;

        public CargoFan(UiRoot ui)
        {
            var mid = new Vector2(0.5f, 0.5f);
            _root = Kit.Box("Cargo", ui.Canvas, mid, mid, new Vector2(0f, Rise), Vector2.zero); _group = Kit.Group(_root, 0f);
            Kit.Pic("soft", _root, Vector2.zero, new Vector2(1400f, 1400f), Kit.A(Kit.Hex("0d0814"), 0.62f));
            for (int i = 0; i < _kinds.Length; i++) { var p = _kinds[i] = Make("kind", mid); Fit(p, KindPlate, 0.66f); p.Pic.sprite = Kit.Sprite("kind_" + CargoTable.Kinds[i].Id); }
            for (int i = 0; i < _things.Length; i++)
            {
                var p = _things[i] = Make("thing", mid); p.Rect.gameObject.SetActive(false);
                for (int d = 0; d < 2; d++) p.Digits[d] = Kit.Pic("digit_0", p.Rect, Vector2.zero, Vector2.one);
            }
            _dot = Kit.Pic("arrow", _root, Vector2.zero, new Vector2(26f, 26f)).rectTransform;
            _name = Kit.Box("Cargo name", _root, mid, mid, Vector2.zero, new Vector2(200f, NameHeight)); _nameGroup = Kit.Group(_name, 0f);
            Kit.Plate("pill", _name, NameHeight);
            _word = Kit.Words("", _name, Kit.Body, NameText, Kit.Cream, TextAnchor.MiddleCenter, mid, mid, Vector2.zero, false);
            _group.Show(0f);
        }

        Plate Make(string name, Vector2 mid)
        {
            var p = new Plate { Rect = Kit.Box(name, _root, mid, mid, Vector2.zero, Vector2.zero) }; p.Group = Kit.Group(p.Rect);
            p.Back = Kit.Pic("slot", p.Rect, Vector2.zero, Vector2.one); p.Pic = Kit.Pic("", p.Rect, Vector2.zero, Vector2.one); return p;
        }

        static void Fit(Plate p, float size, float share) { p.Size = size; p.Back.rectTransform.sizeDelta = Vector2.one * size; p.Pic.rectTransform.sizeDelta = Vector2.one * (size * share); }

        /// Something a captain can take in hand, lying on the raft. The rest that comes aboard has no number.
        static bool Counts(ItemObject it) => it != null && it.Aboard && it.Number >= 0 && it.Def != null;

        public void Tick(float dt)
        {
            var me = Captain.Instance; bool open = me != null && me.CargoOpen && !Run.MenuOpen && !Run.Paused;
            if (open)
            {
                if (!_was) { _pick.Clear(); _shown = _wasKind = _wasThing = -1; _open.Clear(); _out = 0f; _wasOpen = false; Sfx.PlayUi("fan_open", 1f); }
                Look(); _pick.Tick(_counts, Controls.PointMouse, Controls.PointStick, dt); Follow();
            }
            // Let go, and not shut by anything else. Losing the window lets go of every button too, and must take nothing.
            else if (_was && me != null && !me.CargoCancelled && !Run.MenuOpen && !Run.Paused && Application.isFocused) Take(me);
            _was = open;

            if (!open && _alpha <= 0f) return;
            _alpha = Mathf.MoveTowards(_alpha, open ? 1f : 0f, dt * (open ? 9f : 7f));
            _group.Show(Ease.InOut(_alpha)); if (_alpha <= 0f) { _swell.Snap(0f); return; }
            _root.localScale = Vector3.one * Mathf.Lerp(0.8f, 1f, _swell.Step(open ? 1f : 0.86f, 4.2f, 0.75f, dt));
            Draw(dt);
        }

        // ------------------------------------------------------------------ what is there

        /// Read afresh every frame: things come and go under it, and another captain may be quicker.
        void Look()
        {
            for (int k = 0; k < _counts.Length; k++) _counts[k] = 0;
            foreach (var s in _open) s.Count = 0;
            var live = ItemSpawner.Live;
            for (int i = 0; i < live.Count; i++)
            {
                var it = live[i]; if (!Counts(it)) continue;
                int k = CargoTable.KindOf(it.Def.Id, out _); if (_counts[k] == 0) _counts[k] = 1;
                if (k != _shown) continue;
                foreach (var s in _open) if (Same(s, it.Def)) s.Count++;
            }
            if (_pick.Open && _pick.Kind == _shown) _counts[_shown] = _open.Count; // as when it opened, whatever has gone since
            else for (int k = 0; k < _counts.Length; k++) if (_counts[k] > 0) _counts[k] = Kinds(k);
        }

        bool Same(Stack s, ItemDef d) => s.Def == d || _oneFish && ItemCatalog.IsFish(s.Def.Id) && ItemCatalog.IsFish(d.Id);

        readonly List<ItemDef> _seen = new List<ItemDef>(16);
        int Kinds(int kind)
        {
            _seen.Clear(); var live = ItemSpawner.Live;
            for (int i = 0; i < live.Count; i++) if (Counts(live[i]) && CargoTable.KindOf(live[i].Def.Id, out _) == kind && !_seen.Contains(live[i].Def)) _seen.Add(live[i].Def);
            _wouldBeOne = _seen.Count > Plenty; if (_wouldBeOne) { _aFish = null; _seen.RemoveAll(d => { if (!ItemCatalog.IsFish(d.Id)) return false; if (_aFish == null) { _aFish = d; return false; } return true; }); }
            return Mathf.Min(_seen.Count, CargoPick.Most);
        }

        /// The pointer went to another kind, or home.
        void Follow()
        {
            int k = _pick.Open ? _pick.Kind : -1;
            bool anew = _pick.Open && !_wasOpen; _wasOpen = _pick.Open;
            if (k >= 0 && (anew || k != _shown))
            {
                _shown = k; _out = 0f; _spare.AddRange(_open); _open.Clear(); Kinds(k); _oneFish = _wouldBeOne;
                foreach (var d in _seen)
                {
                    if (_open.Count >= CargoPick.Most) break;
                    Stack s; if (_spare.Count > 0) { s = _spare[_spare.Count - 1]; _spare.RemoveAt(_spare.Count - 1); } else s = new Stack();
                    s.Def = d; CargoTable.KindOf(d.Id, out s.Place); int at = _open.Count; while (at > 0 && _open[at - 1].Place > s.Place) at--; _open.Insert(at, s);
                }
                Look();
                for (int i = 0; i < _things.Length; i++)
                {
                    var p = _things[i]; bool on = i < _open.Count; if (p.Rect.gameObject.activeSelf != on) p.Rect.gameObject.SetActive(on); if (!on) continue;
                    var d = _open[i].Def; Fit(p, d.Size == ItemSize.Pocket ? PocketPlate : d.Size == ItemSize.Small ? SmallPlate : BigPlate, Share);
                    p.Pic.sprite = Kit.Sprite("item_" + d.Id); p.Pic.enabled = p.Pic.sprite != null; p.Grow.Snap(0f); p.Group.alpha = 1f; p.Said = -1;
                }
            }
            if (_pick.Kind != _wasKind || _pick.Thing != _wasThing) { if (_pick.Kind >= 0) Sfx.PlayUi("ui_move", _pick.Thing != _wasThing ? 0.6f : 0.45f); _wasKind = _pick.Kind; _wasThing = _pick.Thing; }
        }

        Stack Chosen => _pick.Open && _pick.Kind == _shown && _pick.Thing >= 0 && _pick.Thing < _open.Count ? _open[_pick.Thing] : null;

        void Take(Captain me)
        {
            var s = Chosen; if (s == null) return;
            var live = ItemSpawner.Live; ItemObject it = null; // as it stands this very frame
            for (int i = 0; i < live.Count; i++) if (Counts(live[i]) && Same(s, live[i].Def) && Net.Duo.Free(live[i]) && (it == null || Ready(live[i]) > Ready(it))) it = live[i];
            if (it == null) return;
            Sfx.PlayUi("fan_take", 1f); me.TakeFromRaft(it);
        }

        /// Of several that go by one plate, the one that is ready to eat; what is burnt comes last.
        static int Ready(ItemObject i) { var g = AtSea.LegSea.Current; if (g == null) return 0; ref var s = ref g.State; int f = ItemCatalog.FishSlot(i.Number), k = ItemCatalog.ShellSlot(i.Number); return f < 0 && k < 0 ? 0 : s.Fire.IsBlack(i.Number) ? -1 : (f >= 0 ? s.Cooked(f) : s.Fire.Cooked(k)) ? 1 : 0; }

        // ------------------------------------------------------------------ how it looks

        void Draw(float dt)
        {
            bool open = _pick.Open; var chosen = Chosen;
            for (int k = 0; k < _kinds.Length; k++)
            {
                var p = _kinds[k]; bool mine = k == _pick.Kind; float grow = p.Grow.Step(mine ? 1f : 0f, 5f, 0.6f, dt);
                p.Rect.anchoredPosition = CargoPick.Place(CargoTable.Kinds[k].Angle, CargoPick.Inner); p.Rect.localScale = Vector3.one * (1f + 0.12f * grow);
                bool lit = mine && open; p.Back.Tint(lit ? Kit.Amber : Color.white);
                p.Group.alpha = Ease.Damp(p.Group.alpha, lit ? 1f : open || _counts[k] == 0 ? 0.28f : 1f, 16f, dt);
            }
            _out = Mathf.MoveTowards(_out, open ? 1f : 0f, dt * (open ? 7f : 9f)); if (_out <= 0f && !open) _shown = -1;
            float o = Ease.Out(_out);
            for (int i = 0; i < _things.Length; i++)
            {
                var p = _things[i]; bool on = i < _open.Count && _shown >= 0; if (p.Rect.gameObject.activeSelf != on) p.Rect.gameObject.SetActive(on); if (!on) continue;
                var s = _open[i]; bool mine = s == chosen; float grow = p.Grow.Step(mine ? 1f : 0f, 5f, 0.6f, dt);
                p.Rect.anchoredPosition = Vector2.Lerp(CargoPick.Place(CargoTable.Kinds[_shown].Angle, CargoPick.Inner), CargoPick.Place(CargoPick.AngleOf(_shown, i, _open.Count), CargoPick.Outer), o);
                p.Rect.localScale = Vector3.one * (Mathf.Lerp(0.5f, 1f, o) * (1f + 0.17f * grow));
                p.Back.Tint(mine && s.Count > 0 ? Kit.Amber : Color.white);
                p.Group.alpha = Mathf.Min(_out, Ease.Damp(p.Group.alpha, s.Count > 0 ? 1f : 0.2f, 12f, dt));
                Number(p, s.Count);
            }
            Name(chosen);
            bool dot = _pick.Mouse && _pick.At.magnitude > 24f; if (_dot.gameObject.activeSelf != dot) _dot.gameObject.SetActive(dot);
            if (dot) { _dot.anchoredPosition = _pick.At; _dot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(_pick.At.y, _pick.At.x) * Mathf.Rad2Deg - 90f); }
        }

        /// How many, where there really are several.
        static void Number(Plate p, int n)
        {
            n = Mathf.Min(n, 99); if (n == p.Said) return; p.Said = n; int digits = n < 2 ? 0 : n < 10 ? 1 : 2; float w = p.Size * 0.3f, step = p.Size * 0.22f;
            for (int i = 0; i < 2; i++)
            {
                var d = p.Digits[i]; d.enabled = i < digits; if (!d.enabled) continue;
                d.sprite = Kit.Sprite("digit_" + (i == 0 ? n % 10 : n / 10)); d.rectTransform.sizeDelta = new Vector2(w, w * 1.25f);
                d.rectTransform.anchoredPosition = new Vector2(p.Size * 0.36f - i * step, -p.Size * 0.3f);
            }
        }

        /// On the far side of its picture, where there is no neighbour. A kind's own name has the gap its things leave free.
        void Name(Stack chosen)
        {
            int k = _pick.Kind; bool on = k >= 0 && (chosen == null || chosen.Count > 0); _nameGroup.Show(on ? 1f : 0f); if (!on) return;
            string say = chosen != null ? _oneFish && ItemCatalog.IsFish(chosen.Def.Id) ? "Fish" : chosen.Def.Name : CargoTable.Kinds[k].Name;
            if (say != _said) { _said = say; _word.text = say; _name.sizeDelta = new Vector2(_word.preferredWidth + 44f, NameHeight); }
            float angle = chosen != null ? CargoPick.AngleOf(k, _pick.Thing, _open.Count) : CargoTable.Kinds[k].Angle; var way = CargoPick.Place(angle, 1f); Vector2 at; float half = _name.sizeDelta.x * 0.5f;
            if (chosen == null && Mathf.Abs(way.y) > 0.8f) at = way * (CargoPick.Outer - 12f);
            else
            {
                float clear = chosen != null ? _things[_pick.Thing].Size * 0.585f + 8f : KindPlate * 0.56f + 8f; at = way * (chosen != null ? CargoPick.Outer : CargoPick.Inner);
                if (Mathf.Abs(way.y) > 0.8f) at.y += Mathf.Sign(way.y) * (clear + NameHeight * 0.5f); else at.x += Mathf.Sign(way.x) * (clear + half);
            }
            _name.anchoredPosition = at;
        }
    }
}
