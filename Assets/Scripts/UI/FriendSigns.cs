using Ahoy.Net;
using UnityEngine;
using UnityEngine.UI;

namespace Ahoy.UI
{
    /// <summary>
    /// Playing together: a line for what has become of the friend, their name over their head when they are in plain sight, and a small
    /// mark that points them out when they are far off or out of it. Nothing at all when playing alone.
    /// </summary>
    public sealed class FriendSigns
    {
        const float Height = 52f, Low = 34f, Told = 5f;
        /// Metres. Right beside you there is nobody else it could be, and a long way off the mark takes over.
        const float Beside = 2.2f, Clear = 3.4f, Fading = 13f, Far = 16f;
        readonly UiRoot _ui; readonly RectTransform _note, _mark, _arrow, _tag, _shade; readonly CanvasGroup _noteGroup, _markGroup, _tagGroup; readonly Text _words, _who, _name; readonly PromptView _prompt;
        string _said = ""; string _called; float _noteY = Low, _noteAlpha, _markAlpha, _tagAlpha, _since, _hidden, _half = 65f; Fate _fate; Vector2 _at, _over;

        public FriendSigns(UiRoot ui, PromptView prompt)
        {
            _ui = ui; _prompt = prompt; var mid = new Vector2(0.5f, 0.5f); var bottom = new Vector2(0.5f, 0f);
            _note = Kit.Box("Friend note", ui.Safe, bottom, bottom, new Vector2(0f, Low), new Vector2(300f, Height)); _noteGroup = Kit.Group(_note, 0f);
            Kit.Plate("pill", _note, Height);
            _words = Kit.Words("", _note, Kit.Body, 26f, Kit.Cream, TextAnchor.MiddleCenter, mid, mid, Vector2.zero, false);
            _mark = Kit.Box("Friend mark", ui.Canvas, mid, mid, Vector2.zero, new Vector2(130f, 40f)); _markGroup = Kit.Group(_mark, 0f);
            Kit.Plate("pill", _mark, 40f);
            _who = Kit.Words("", _mark, Kit.Body, 22f, Kit.Cream, TextAnchor.MiddleCenter, mid, mid, Vector2.zero, false);
            _tag = Kit.Box("Friend name", ui.Canvas, mid, mid, Vector2.zero, new Vector2(100f, 36f)); _tagGroup = Kit.Group(_tag, 0f);
            // Dark behind it, for a lit doorway or a white sky.
            _shade = Kit.Pic("soft", _tag, Vector2.zero, Vector2.one, Kit.A(Kit.Hex("0d0814"), Layout.NameTagShade)).rectTransform;
            _name = Kit.Words("", _tag, Kit.Body, Layout.NameTagText, Kit.Cream, TextAnchor.MiddleCenter, mid, mid, Vector2.zero, false);
            var edge = _name.gameObject.AddComponent<Outline>(); edge.effectColor = new Color(0.05f, 0.03f, 0.08f, 0.92f); edge.effectDistance = new Vector2(Layout.NameTagEdge, -Layout.NameTagEdge);
            _words.supportRichText = _who.supportRichText = _name.supportRichText = false; // a name is only ever a name
            _arrow = Kit.Pic("arrow", _mark, Vector2.zero, new Vector2(30f, 30f)).rectTransform;
        }

        public void Tick(float dt)
        {
            if (!Duo.On) { _fate = Fate.Absent; if (_noteAlpha <= 0f && _markAlpha <= 0f && _tagAlpha <= 0f) return; }
            Call(Mate.Label);
            Note(dt);
            Mark(dt);
        }

        void Call(string name)
        {
            if (name == _called) return;
            _called = name; _who.text = name; _name.text = name;
            _half = _who.preferredWidth * 0.5f + 30f; _mark.sizeDelta = new Vector2(_half * 2f, 40f); _tag.sizeDelta = new Vector2(_name.preferredWidth + 8f, 36f); _shade.sizeDelta = new Vector2(_name.preferredWidth * 1.5f + 60f, 96f);
        }

        /// A sentence with a name in it, put together once and not every frame.
        sealed class Line
        {
            readonly string _before, _after; string _name, _whole;
            public Line(string before, string after) { _before = before; _after = after; }
            public string For(string name) { if (name != _name) { _name = name; _whole = _before + name + _after; } return _whole; }
        }
        readonly Line _deaf = new Line("Can't hear ", " just now..."), _left = new Line("", " has left. Carry on!"), _watching = new Line("You went down. Watching ", "."),
            _away = new Line("", " got away!"), _aboard = new Line("", " is on the raft"), _down = new Line("", " went down with the ship");

        void Note(float dt)
        {
            string say = "";
            _since += dt;
            if (Duo.On && Run.State != RunState.Haul)
            {
                var fate = Duo.World.Fates[1 - Duo.Me];
                if (fate != _fate) { _fate = fate; _since = 0f; }
                if (Duo.Rig.S.Stalled) say = _deaf.For(Mate.Then);
                else if (Duo.Rig.LeftFor < Told) say = _left.For(Mate.First);
                else if (Duo.Watching) say = fate == Fate.Playing ? _watching.For(Mate.Then) : _away.For(Mate.First);
                else if (_since < Told && World.Made(fate)) say = _aboard.For(Mate.First);
                else if (_since < Told && fate == Fate.Lost) say = _down.For(Mate.First);
            }
            if (say.Length > 0 && say != _said) { _said = say; _words.text = say; _note.sizeDelta = new Vector2(_words.preferredWidth + 56f, Height); }
            _noteAlpha = Mathf.MoveTowards(_noteAlpha, say.Length > 0 ? 1f : 0f, dt * 5f);
            if (Subtitles.Showing && Captain.Instance != null && Captain.Instance.CargoOpen) _noteAlpha = 0f; // no room for all three; it comes when the talking is done
            _noteGroup.Show(Ease.InOut(_noteAlpha));
            // Over whatever is being said or hinted at, not on top of it.
            float y = Subtitles.Showing || Hints.Showing ? Layout.HintY + Layout.PromptHeight + 12f : Low;
            _noteY = _noteAlpha <= 0f ? y : Mathf.MoveTowards(_noteY, y, dt * 1800f);
            _note.anchoredPosition = new Vector2(0f, _noteY);
        }

        void Mark(float dt)
        {
            var f = Duo.Friend; var me = Links.Player?.Transform;
            bool ship = Run.State == RunState.Scramble || Run.State == RunState.Leap || Run.State == RunState.Aboard, sea = Run.State == RunState.Sea;
            bool want = false, seen = false; float angle = 180f, tag = 0f; var at = Vector2.zero; var over = Vector2.zero;
            if (f != null && me != null && Duo.FriendPlaying && (ship || sea))
            {
                bool front = _ui.Project(f.Eyeline + ShipMotion.WorldUp * 1.15f, out var p);
                var half = _ui.Canvas.rect.size * 0.5f;
                if (!front) { p = -p; if (p.sqrMagnitude < 1f) p = Vector2.down; p = p.normalized * (half.x + half.y); }
                bool outside = !front || Mathf.Abs(p.x) > half.x - 40f || Mathf.Abs(p.y) > half.y - 40f;
                float away = Vector3.Distance(f.Eyeline, me.position + Vector3.up * 1.05f);
                // Their head, not their middle: somebody behind a crate is still in plain sight.
                bool hidden = !outside && ShipProbe.Blocked(Links.Camera != null ? Links.Camera.transform.position : me.position, f.Eyeline + ShipMotion.WorldUp * 0.55f);
                _hidden = hidden ? _hidden + dt : 0f;
                if (outside)
                {
                    var dir = p.normalized;
                    at = new Vector2(dir.x * (Mathf.Min(half.x, half.y * Layout.MaxAspect) - _half - 65f), dir.y * (half.y - 130f) * 0.8f);
                    angle = Mathf.Atan2(p.y - at.y, p.x - at.x) * Mathf.Rad2Deg - 90f; want = ship;
                }
                // Passing behind the mast is not being out of sight.
                else if (away > Far || _hidden > 0.6f) { at = p + new Vector2(0f, 26f); want = ship; }
                else if (!hidden && !Duo.Watching)
                {
                    over = p + new Vector2(0f, Layout.NameTagRise); seen = true;
                    tag = Mathf.InverseLerp(Beside, Clear, away) * (1f - Mathf.InverseLerp(Fading, Far, away));
                    if (InTheWay(over, half)) tag = 0f;
                }
            }
            else _hidden = 0f;

            if (seen) { _over = _tagAlpha <= 0f ? over : Vector2.Lerp(over, _over, Mathf.Exp(-30f * dt)); _tag.anchoredPosition = _over; }
            _tagAlpha = Mathf.MoveTowards(_tagAlpha, tag, dt * (tag < _tagAlpha ? 8f : 4f));
            _tagGroup.Show(Ease.InOut(_tagAlpha));

            bool fresh = _markAlpha <= 0f;
            _markAlpha = Mathf.MoveTowards(_markAlpha, want ? 1f : 0f, dt * 5f);
            _markGroup.Show(Ease.InOut(_markAlpha) * 0.85f);
            if (!want) return;
            _at = fresh ? at : Vector2.Lerp(at, _at, Mathf.Exp(-22f * dt));
            _mark.anchoredPosition = _at;
            var turn = Quaternion.Euler(0f, 0f, angle);
            var out_ = turn * Vector3.up; _arrow.localRotation = turn; _arrow.anchoredPosition = new Vector2(out_.x * (_half + 13f), out_.y * 34f);
        }

        /// Over the spot being aimed at, a prompt, the watch, or the words along the bottom.
        bool InTheWay(Vector2 at, Vector2 half)
        {
            var size = _tag.sizeDelta; var r = new Rect(at - size * 0.5f, size); var me = Links.Player;
            float aim = me.Aiming || me.ThrowReady ? 90f : 40f;
            if (r.Overlaps(new Rect(-aim, -aim, aim * 2f, aim * 2f)) || _prompt.Covers(r)) return true;
            return r.yMin < -half.y + Layout.HintY + Layout.PromptHeight && Mathf.Abs(at.x) < 560f || r.yMax > half.y - Layout.WatchHeight * 1.1f && Mathf.Abs(at.x) < Layout.WatchWidth * 0.7f + size.x * 0.5f;
        }
    }
}
