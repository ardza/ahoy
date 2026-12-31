using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ahoy.UI
{
    /// <summary>
    /// What you got away with. The picture does the talking: the camera swings round the raft, each thing pops up over itself with its
    /// name, drops onto the shelf, and the button to go again works from the very first moment.
    /// If the captain didn't get off the ship there is no parade: it says so, and the raft drifts away behind the words.
    /// </summary>
    public sealed class HaulScreen
    {
        sealed class Entry { public string Sprite, Name, Crew; public ItemDef Def; public ItemObject Obj; public RectTransform Rt; public float X; public bool Down; }

        readonly UiRoot _ui; readonly StageCamera _stage; readonly RectTransform _root, _tag, _count, _again, _bestBox; readonly CanvasGroup _lostGroup, _group, _tagGroup, _againGroup, _bestGroup, _sailGroup;
        readonly RectTransform _lost; readonly Text _lostText, _leftText, _tagText, _againText, _bestText, _behindText, _waitText; readonly Image _tagIcon, _shade; readonly DigitsView _digits; readonly GlyphView _glyph, _sailGlyph; readonly RectTransform _sail; readonly Text _sailText;
        readonly List<Entry> _list = new List<Entry>();
        float _time, _alpha, _step, _squeeze = 1f; int _at; bool _on, _hurry, _leaving, _survived, _done; int _landed; Spring _tagPop, _countPop = new Spring(1f), _press = new Spring(1f), _sailPress = new Spring(1f); float _apart; bool _sailing;

        const float First = 1.0f, Beat = 0.95f;
        /// Each one comes a little sooner than the last, so fourteen things take about as long to enjoy as eight.
        static float Pace(int i) => Mathf.Max(0.26f, Beat * Mathf.Pow(0.87f, i));

        public HaulScreen(UiRoot ui, StageCamera stage)
        {
            _ui = ui; _stage = stage; var mid = new Vector2(0.5f, 0.5f); var bottom = new Vector2(0.5f, 0f); var top = new Vector2(0.5f, 1f); var left = new Vector2(0f, 0.5f);
            _root = Kit.Fill("Haul", ui.Canvas); _group = Kit.Group(_root, 0f);
            _shade = Kit.Pic("soft", _root, bottom, mid, new Vector2(0f, 60f), new Vector2(2600f, 620f), Kit.A(Kit.Hex("0a1620"), 0.55f));

            _lost = Kit.Box("Game over", _root, mid, mid, new Vector2(0f, Layout.OverY), new Vector2(1200f, 320f)); _lostGroup = Kit.Group(_lost, 0f);
            Kit.Pic("soft", _lost, Vector2.zero, new Vector2(2400f, 760f), Kit.A(Kit.Hex("0a1620"), 0.7f));
            _lostText = Kit.Words("Game over", _lost, Kit.Display, Layout.OverText, Kit.Cream, TextAnchor.MiddleCenter, mid, mid, new Vector2(0f, 50f));
            _leftText = Kit.Words("", _lost, Kit.Body, Layout.OverSmallText, Kit.Cream, TextAnchor.MiddleCenter, mid, mid, new Vector2(0f, -66f));

            _count = Kit.Box("Count", _root, top, top, new Vector2(0f, -Layout.CountTop), new Vector2(200f, Layout.CountDigitHeight));
            _digits = new DigitsView(_count, mid, mid, Vector2.zero, Layout.CountDigitWidth, Layout.CountDigitHeight, Layout.CountDigitStep);
            var best = Kit.Box("Best", _count, bottom, top, new Vector2(0f, -4f), new Vector2(200f, Layout.BestHeight)); _bestGroup = Kit.Group(best, 0f); _bestBox = best;
            Kit.Plate("pill", best, Layout.BestHeight);
            _bestText = Kit.Words("", best, Kit.Display, Layout.BestText, Kit.Amber, TextAnchor.MiddleCenter, mid, mid, Vector2.zero, false);

            _behindText = Kit.Words("", _root, Kit.Body, Layout.OverSmallText, Kit.Cream, TextAnchor.MiddleCenter, top, mid, new Vector2(0f, -Layout.CountTop - Layout.CountDigitHeight - Layout.BestHeight - 46f));

            _tag = Kit.Box("Tag", _root, mid, left, Vector2.zero, new Vector2(300f, Layout.TagHeight)); _tagGroup = Kit.Group(_tag, 0f);
            var paper = Kit.Pic("tag", _tag, Vector2.zero, Vector2.zero); paper.rectTransform.anchorMin = Vector2.zero; paper.rectTransform.anchorMax = Vector2.one; paper.pixelsPerUnitMultiplier = 56f / Layout.TagHeight;
            _tagText = Kit.Words("", _tag, Kit.Display, Layout.TagText, Kit.Ink, TextAnchor.MiddleLeft, left, left, new Vector2(66f, 2f), false);
            _tagIcon = Kit.Pic("item_rope", _tag, left, mid, new Vector2(-34f, 6f), Vector2.one * Layout.TagIcon);

            _again = Kit.Box("Again", _root, bottom, bottom, new Vector2(0f, Layout.AgainY), new Vector2(300f, Layout.AgainHeight)); _againGroup = Kit.Group(_again, 1f);
            Kit.Plate("select", _again, Layout.AgainHeight);
            _glyph = new GlyphView(_again, Layout.AgainGlyph);
            _againText = Kit.Words("Again", _again, Kit.Display, Layout.AgainText, Kit.Ink, TextAnchor.MiddleLeft, left, left, Vector2.zero, false);
            _sail = Kit.Box("Set sail", _root, bottom, bottom, new Vector2(0f, Layout.AgainY), new Vector2(300f, Layout.AgainHeight)); _sailGroup = Kit.Group(_sail, 0f);
            Kit.Plate("select", _sail, Layout.AgainHeight);
            _sailGlyph = new GlyphView(_sail, Layout.AgainGlyph);
            _sailText = Kit.Words("Set sail", _sail, Kit.Display, Layout.AgainText, Kit.Ink, TextAnchor.MiddleLeft, left, left, Vector2.zero, false);
            _waitText = Kit.Words("", _root, Kit.Body, Layout.OverSmallText, Kit.Cream, TextAnchor.MiddleCenter, bottom, bottom, new Vector2(0f, Layout.AgainY + 24f));
        }

        public void OnRestarting() { _on = false; Clear(); }

        public void OnState(RunState s)
        {
            if (s != RunState.Haul) { _on = false; return; }
            Clear();
            _on = true; _hurry = _leaving = _sailing = false; _apart = 0f; _sailPress.Snap(1f); _done = false; _time = 0f; _step = 0f; _at = -1; _landed = 0; _press.Snap(1f); _countPop.Snap(1f);
            // If the captain went under there is nothing to count.
            _survived = HaulResult.Survived;
            if (_survived) Gather();
            else { _done = true; _leftText.text = HaulResult.AtSea ? Net.Duo.FriendAtSea ? "Neither of you got up again." : "You didn't get up again." : LeftWithout(HaulResult.Items.Count, HaulResult.Crew); }
            var them = Net.Duo.On ? Net.Duo.World.Fates[1 - Net.Duo.Me] : Net.Fate.Absent;
            _behindText.text = !_survived ? "" : HaulResult.LeftBehind ? "You went down with the ship. " + Mate.First + " got away." : them == Net.Fate.Lost ? Mate.First + " went down with the ship." : "";
            _waitText.text = Net.Duo.Guest ? AtSea.OpenSea.Enabled ? "Waiting for " + Mate.Then : "Waiting for " + Mate.Then + " to go again" : "";
            _bestText.text = !_survived ? "" : HaulResult.NewBest ? "New best" : HaulResult.Best > 0 ? "Best  " + HaulResult.Best : "";
            _bestBox.sizeDelta = new Vector2(_bestText.preferredWidth + 52f, Layout.BestHeight);
            _digits.Set(0);
        }

        /// The captain didn't make it. Says who did.
        static string LeftWithout(int things, IReadOnlyList<string> crew)
        {
            string names = "";
            for (int i = 0; i < crew.Count; i++) names += (i == 0 ? "" : i < crew.Count - 1 ? ", " : " and ") + Kit.SpeakerName(crew[i]);
            string who = names.Length > 0 ? names + " got away without you" : "The raft left without you";
            return things == 0 ? who + "." : who + ", with " + things + (things == 1 ? " thing" : " things") + " aboard.";
        }

        void Gather()
        {
            var objs = new List<ItemObject>(Object.FindObjectsByType<ItemObject>(FindObjectsSortMode.None));
            objs.RemoveAll(o => !o.Aboard);
            foreach (var d in HaulResult.Items)
            {
                if (d == null) continue;
                int i = objs.FindIndex(o => o.Def == d); ItemObject obj = null;
                if (i >= 0) { obj = objs[i]; objs.RemoveAt(i); }
                _list.Add(new Entry { Sprite = "item_" + d.Id, Name = d.Name, Def = d, Obj = obj });
            }
            foreach (var id in HaulResult.Crew)
                if (id != "wren") _list.Add(new Entry { Sprite = Kit.HasSprite("crew_" + id) ? "crew_" + id : null, Name = Kit.SpeakerName(id), Crew = id });

            float total = 0f; foreach (var e in _list) total += Width(e);
            _squeeze = Mathf.Min(1f, 1760f / Mathf.Max(1f, total)); float squeeze = _squeeze, x = -total * squeeze * 0.5f;
            foreach (var e in _list) { float w = Width(e) * squeeze; e.X = x + w * 0.5f; x += w; }
        }

        static float Width(Entry e) => e.Crew != null ? Layout.ShelfCrew + 6f : Layout.ShelfStep;

        void Clear() { foreach (var e in _list) if (e.Rt != null) Object.Destroy(e.Rt.gameObject); _list.Clear(); }

        Vector3 Where(Entry e)
        {
            var up = ShipMotion.WorldUp;
            if (e.Obj != null) return e.Obj.transform.position + up * (e.Def.Bounds.y + 0.25f);
            var raft = Links.Raft?.Transform;
            return (raft != null ? raft.position : Vector3.zero) + up * 1.6f;
        }

        public void Tick(float dt, bool listen)
        {
            _alpha = Mathf.MoveTowards(_alpha, _on ? 1f : 0f, dt * (_on ? 2f : 9f));
            _group.Show(Ease.InOut(_alpha));
            if (_alpha <= 0f) return;
            _time += dt;
            if (_on) Play(dt);
            Paint(dt);

            if (!_on || !listen || _leaving || _time < 0.25f) return;
            bool guest = Net.Duo.Guest; // going again is the host's to say
            var mouse = Mouse.current;
            bool click = !guest && mouse != null && Cursor.visible && mouse.leftButton.wasPressedThisFrame && RectTransformUtility.RectangleContainsScreenPoint(_again, mouse.position.ReadValue(), null);
            // Out to sea whenever they like, counted or not: whoever has to wait for it thinks something is missing.
            bool over = mouse != null && Cursor.visible && mouse.leftButton.wasPressedThisFrame && RectTransformUtility.RectangleContainsScreenPoint(_sail, mouse.position.ReadValue(), null);
            if (_time > First && Run.CanSail() && (over || Controls.GrabDown))
            {
                _leaving = _sailing = true; _sailPress.Velocity = -9f;
                Sfx.PlayUi("ui_start", 1f);
                Run.RequestSail();
                if (Run.State == RunState.Haul) _leaving = _sailing = false;
                return;
            }
            // A click beside the two hurries the list along, and so does Grab where there is no sailing.
            if (Controls.GrabDown && !Run.CanSail() || mouse != null && Cursor.visible && mouse.leftButton.wasPressedThisFrame && !click) { _hurry = true; _step = Mathf.Min(_step, 0.05f); if (_time < First) _time = First; }
            if (!guest && (Controls.ConfirmDown || click))
            {
                _leaving = true; _press.Velocity = -9f;
                Sfx.PlayUi("ui_start", 1f);
                Run.RequestRestart();
                if (Run.State == RunState.Haul) _leaving = false;
            }
        }

        void Play(float dt)
        {
            if (_time < First || _done) return;
            _step -= dt;
            if (_step > 0f) return;
            // Drop the one being named onto the shelf and bring up the next. Big hauls go quicker so nobody waits.
            if (_at >= 0 && _at < _list.Count) Shelve(_list[_at]);
            _at++;
            if (_at >= _list.Count)
            {
                _done = true;
                if (_survived) { _digits.Set(HaulResult.Score); if (HaulResult.NewBest) _countPop.Velocity += 7f; }
                return;
            }
            var e = _list[_at];
            _step = _hurry ? 0.05f : e.Crew != null ? Beat : Pace(_at);
            _tagText.text = e.Name; _tagIcon.enabled = e.Sprite != null; if (e.Sprite != null) _tagIcon.sprite = Kit.Sprite(e.Sprite);
            _tag.sizeDelta = new Vector2(66f + _tagText.preferredWidth + 34f, Layout.TagHeight);
            _tagPop.Snap(_hurry ? 0.7f : 0f); if (!_hurry) Sfx.PlayUi("land_raft", 0.5f);
        }

        void Shelve(Entry e)
        {
            if (e.Down) return;
            e.Down = true; _landed++; _digits.Set(_landed); _countPop.Velocity += 4f;
            float size = (e.Crew != null ? Layout.ShelfCrew : Layout.ShelfIcon) * Mathf.Sqrt(_squeeze); // a full shelf stands closer together
            var img = Kit.Pic(e.Sprite ?? "raft", _root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * size);
            e.Rt = img.rectTransform;
            e.Rt.anchoredPosition = _tag.anchoredPosition + new Vector2(0f, _ui.Canvas.rect.height * 0.5f);
            Sfx.PlayUi("ui_move", 0.8f);
        }

        void Paint(float dt)
        {
            bool showing = _on && _at >= 0 && _at < _list.Count && !_done;
            _stage.Closeness = Ease.Damp(_stage.Closeness, showing ? 1f : 0f, 2f, dt);
            _tagGroup.Show(Mathf.MoveTowards(_tagGroup.alpha, showing ? 1f : 0f, dt * 10f));
            if (showing)
            {
                float pop = _tagPop.Step(1f, 3f, 0.45f, dt);
                _tag.localScale = Vector3.one * Mathf.Max(0.01f, pop); _tag.localRotation = Quaternion.Euler(0f, 0f, -3f + (1f - pop) * 14f);
                if (_ui.Project(Where(_list[_at]), out var p))
                {
                    var half = _ui.Canvas.rect.size * 0.5f;
                    p.x = Mathf.Clamp(p.x, -half.x + 130f, half.x - _tag.sizeDelta.x - 60f); p.y = Mathf.Clamp(p.y + 30f, -half.y + 330f, half.y - 280f);
                    _tag.anchoredPosition = p;
                }
            }
            foreach (var e in _list)
            {
                if (e.Rt == null) continue;
                float k = 1f - Mathf.Exp(-9f * dt); var to = new Vector2(e.X, Layout.ShelfY + Layout.ShelfIcon * 0.5f + 4f * Mathf.Sin(_time * 2f + e.X * 0.02f));
                e.Rt.anchoredPosition = Vector2.Lerp(e.Rt.anchoredPosition, to, k);
                e.Rt.localScale = Vector3.one * (1f + 0.5f * Mathf.Clamp01((e.Rt.anchoredPosition - to).magnitude / 500f));
            }

            float over = _survived ? 0f : Ease.InOut((_time - 0.35f) / 1.1f);
            _lostGroup.Show(over); _lost.localScale = Vector3.one * Mathf.Lerp(1.06f, 1f, over);
            _count.localScale = Vector3.one * Mathf.Max(0f, _countPop.Step(1f, 2.6f, 0.4f, dt)) * (_survived ? Ease.Out((_time - 0.5f) / 0.4f) : 0f);
            _bestGroup.Show(Mathf.MoveTowards(_bestGroup.alpha, _done && _bestText.text.Length > 0 ? 1f : 0f, dt * 4f));

            _againGroup.Show(Net.Duo.Guest ? 0f : 1f);
            bool changed = _glyph.Set(Act.Confirm);
            if (changed || _again.sizeDelta.x == 300f)
            {
                float x = 12f; _glyph.Rect.anchoredPosition = new Vector2(x, 0f); x += _glyph.Width + 16f;
                _againText.rectTransform.anchoredPosition = new Vector2(x, 1f); _again.sizeDelta = new Vector2(x + _againText.preferredWidth + 36f, Layout.AgainHeight);
            }
            _apart = Mathf.MoveTowards(_apart, _sailing || _on && _time > First && Run.CanSail() ? 1f : 0f, dt * 3.2f);
            _sailGroup.Show(Ease.InOut(_apart));
            if (_apart > 0f)
            {
                _sailGlyph.Set(Act.Grab);
                float x = 12f; _sailGlyph.Rect.anchoredPosition = new Vector2(x, 0f); x += _sailGlyph.Width + 16f;
                _sailText.rectTransform.anchoredPosition = new Vector2(x, 1f); _sail.sizeDelta = new Vector2(x + _sailText.preferredWidth + 36f, Layout.AgainHeight);
                _sail.localScale = Vector3.one * (_sailPress.Step(1f, 3.2f, 0.45f, dt) + 0.03f * Mathf.Sin(_time * 4f));
            }
            // The two stand side by side, the way on to the right.
            float aside = Ease.InOut(_apart); _again.anchoredPosition = new Vector2(-aside * (_sail.sizeDelta.x * 0.5f + 18f), Layout.AgainY); _sail.anchoredPosition = new Vector2(_again.sizeDelta.x * 0.5f + 18f, Layout.AgainY);
            float press = _press.Step(1f, 3.2f, 0.45f, dt), breathe = _done && _apart <= 0f ? 0.03f * Mathf.Sin(_time * 4f) : 0f;
            _again.localScale = Vector3.one * (press + breathe);
        }
    }
}
