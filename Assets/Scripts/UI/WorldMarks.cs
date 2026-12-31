using UnityEngine;
using UnityEngine.UI;

namespace Ahoy.UI
{
    /// <summary>The pill that floats over whatever Grab would use, with a ring that fills on longer jobs.</summary>
    public sealed class PromptView
    {
        readonly UiRoot _ui; readonly RectTransform _rt; readonly CanvasGroup _group; readonly GlyphView _glyph; readonly Text _text; readonly Image _track, _fill, _glow;
        IInteractable _focus; string _words; float _alpha, _held; Spring _pop = new Spring(0f); Vector2 _pos;

        /// Is any of this under it, while it shows? Other labels keep off it.
        public bool Covers(Rect r) => _alpha > 0f && r.Overlaps(new Rect(_pos.x - 12f, _pos.y - Layout.PromptHeight * 0.5f - 8f, _rt.sizeDelta.x + 24f, Layout.PromptHeight + 16f));

        public PromptView(UiRoot ui)
        {
            _ui = ui; var mid = new Vector2(0.5f, 0.5f);
            _rt = Kit.Box("Prompt", ui.Canvas, mid, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(200f, Layout.PromptHeight)); _group = Kit.Group(_rt, 0f);
            Kit.Plate("pill", _rt, Layout.PromptHeight);
            _glyph = new GlyphView(_rt, Layout.PromptGlyph);
            var left = new Vector2(0f, 0.5f); var at = new Vector2(Layout.PromptPad + Layout.PromptGlyph * 0.5f, 0f); var ring = new Vector2(Layout.HoldRing, Layout.HoldRing);
            _glow = Kit.Pic("soft", _rt, left, mid, at, ring * 1.9f, Color.clear); _glow.transform.SetSiblingIndex(1);
            _track = Kit.Pic("ring_track", _rt, left, mid, at, ring);
            _fill = Kit.Pic("ring_fill", _rt, left, mid, at, ring);
            _fill.type = Image.Type.Filled; _fill.fillMethod = Image.FillMethod.Radial360; _fill.fillOrigin = (int)Image.Origin360.Top; _fill.fillClockwise = true; _fill.fillAmount = 0f;
            _text = Kit.Words("", _rt, Kit.Body, Layout.PromptText, Kit.Cream, TextAnchor.MiddleLeft, left, left, Vector2.zero, false);
        }

        public void Tick(float dt)
        {
            var p = Links.Player;
            bool play = Run.State == RunState.Scramble || Run.State == RunState.Leap || Run.State == RunState.Prelude || Run.State == RunState.Sea;
            var f = play && p != null ? p.Focus : null;
            if (f is Object o && o == null) f = null; // destroyed since last frame
            bool ready = false; Vector2 at = Vector2.zero;
            if (f != null) ready = _ui.Project(f.PromptPoint, out at);

            if (f != null && !ReferenceEquals(f, _focus))
            {
                _focus = f; _held = 0f; _pop.Snap(0.6f); _pos = at; _words = null;
            }
            else if (f == null) _held = 0f;

            _alpha = Mathf.MoveTowards(_alpha, ready ? 1f : 0f, dt * (ready ? 9f : 7f));
            _group.Show(_alpha);
            if (_alpha <= 0f) { if (f == null) _focus = null; return; }

            if (ready)
            {
                string words = f.Prompt ?? "";
                bool changed = words != _words; if (changed) { _words = words; _text.text = words; }
                if (_glyph.Set(f is AtSea.LegThing thing ? thing.By : Act.Grab) || changed)
                {
                    float gx = Layout.PromptPad, tx = gx + _glyph.Width + Layout.PromptGap;
                    _glyph.Rect.anchoredPosition = new Vector2(gx, 0f); _text.rectTransform.anchoredPosition = new Vector2(tx, 0f);
                    _rt.sizeDelta = new Vector2(words.Length > 0 ? tx + _text.preferredWidth + Layout.PromptEnd : gx * 2f + _glyph.Width, Layout.PromptHeight);
                }
                bool can = f.CanUse(p);
                _text.Tint(can ? Kit.Cream : Kit.Faded);

                float need = f.HoldSeconds;
                bool job = need > 0.01f; float real = job ? Captain.HoldProgress : 0f;
                if (real < _held - 0.6f) _pop.Velocity += 5f; // finished: a small kick
                _held = real > _held ? real : Mathf.MoveTowards(_held, real, dt * 4f);
                float k = _held;
                _track.enabled = job; _fill.enabled = job && k > 0f; _fill.fillAmount = k; _glow.Tint(Kit.A(Kit.Amber, k * 0.6f));

                // Glide rather than snap, and keep the whole pill on screen.
                var half = _ui.Canvas.rect.size * 0.5f; float w = _rt.sizeDelta.x;
                at.x = Mathf.Clamp(at.x - Layout.PromptPad - Layout.PromptGlyph * 0.5f, -half.x + Layout.Edge, half.x - Layout.Edge - w);
                at.y = Mathf.Clamp(at.y, -half.y + Layout.Edge + Layout.PromptHeight, half.y - Layout.Edge - Layout.PromptHeight);
                _pos = Vector2.Lerp(at, _pos, Mathf.Exp(-26f * dt));
                _rt.anchoredPosition = _pos;
            }
            _rt.localScale = Vector3.one * Mathf.Max(0.01f, _pop.Step(1f, 3.4f, 0.5f, dt));
        }
    }

    /// <summary>Points the way to the raft when it is out of view, and sits over it during the last swim.</summary>
    public sealed class RaftMarker
    {
        readonly UiRoot _ui; readonly RectTransform _rt, _arrow; readonly CanvasGroup _group; float _alpha, _angle; Vector2 _pos; bool _was; float _time;

        public RaftMarker(UiRoot ui)
        {
            _ui = ui; var mid = new Vector2(0.5f, 0.5f);
            _rt = Kit.Box("Raft marker", ui.Canvas, mid, mid, Vector2.zero, new Vector2(Layout.MarkerBadge, Layout.MarkerBadge)); _group = Kit.Group(_rt, 0f);
            _arrow = Kit.Pic("arrow", _rt, Vector2.zero, new Vector2(Layout.MarkerArrow, Layout.MarkerArrow)).rectTransform;
            Kit.Pic("raft", _rt, Vector2.zero, new Vector2(Layout.MarkerBadge, Layout.MarkerBadge));
        }

        public void Tick(float dt)
        {
            var raft = Links.Raft?.Transform; bool play = Run.State == RunState.Scramble || Run.State == RunState.Leap || Practice.Active;
            bool want = false; Vector2 at = Vector2.zero; float angle = 0f;
            _time += dt;
            if (play && raft != null)
            {
                bool front = _ui.Project(raft.position + ShipMotion.WorldUp * 0.8f, out var p);
                var half = _ui.Canvas.rect.size * 0.5f;
                if (!front) { p = -p; if (p.sqrMagnitude < 1f) p = Vector2.down; p = p.normalized * (half.x + half.y); } // behind: push out past the edge the right way
                var box = new Vector2(Mathf.Min(half.x, half.y * Layout.MaxAspect) - Layout.MarkerMargin, half.y - Layout.MarkerMargin);
                bool outside = !front || Mathf.Abs(p.x) > half.x - 30f || Mathf.Abs(p.y) > half.y - 30f;
                if (outside)
                {
                    // Slide round an oval so the badge never sits on the corners of the HUD.
                    var dir = p.normalized; at = new Vector2(dir.x * box.x, dir.y * box.y * 0.62f);
                    angle = Mathf.Atan2(p.y - at.y, p.x - at.x) * Mathf.Rad2Deg - 90f; want = true;
                }
                else if (Run.State == RunState.Leap) { at = p + new Vector2(0f, 96f); angle = 180f; want = true; }
            }
            _alpha = Mathf.MoveTowards(_alpha, want ? 1f : 0f, dt * 5f);
            _group.Show(Ease.InOut(_alpha));
            if (want)
            {
                float k = _was ? Mathf.Exp(-14f * dt) : 0f;
                _pos = Vector2.Lerp(at, _pos, k); _angle = Mathf.LerpAngle(angle, _angle, k);
                _rt.anchoredPosition = _pos;
                float urgent = Run.State == RunState.Leap ? 1f : Practice.Active ? 0f : Mathf.Clamp01((20f - Run.Remaining) / 20f), beat = Mathf.Sin(_time * Mathf.Lerp(3f, 9f, urgent));
                _rt.localScale = Vector3.one * (Ease.Pop(_alpha) * (1f + beat * Mathf.Lerp(0.015f, 0.07f, urgent)));
                var d = Quaternion.Euler(0f, 0f, _angle); _arrow.localRotation = d; _arrow.anchoredPosition = d * Vector3.up * (Layout.MarkerArrowOut + beat * 3f);
            }
            _was = _alpha > 0f;
        }
    }

    /// <summary>Speech: whose face, whose colour, what they said.</summary>
    public sealed class Subtitles
    {
        readonly RectTransform _rt; readonly CanvasGroup _group; readonly Text _text; readonly Image _face; float _left, _alpha; Spring _pop = new Spring(1f);

        public Subtitles(UiRoot ui)
        {
            var bottom = new Vector2(0.5f, 0f);
            _rt = Kit.Box("Subtitles", ui.Canvas, bottom, bottom, new Vector2(0f, Layout.SubtitleY), new Vector2(100f, 60f)); _group = Kit.Group(_rt, 0f);
            Kit.Plate("pill", _rt, Layout.PromptHeight);
            _text = Kit.Words("", _rt, Kit.Body, Layout.SubtitleText, Kit.Cream, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, false);
            _text.horizontalOverflow = HorizontalWrapMode.Wrap;
            _face = Kit.Pic("crew_wren", _rt, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * Layout.SubtitlePortrait);
            Sfx.LineStarted += OnLine;
        }

        /// Somebody's words are up.
        public static bool Showing { get; private set; }

        public void Dispose() { Sfx.LineStarted -= OnLine; Showing = false; }
        public void Clear() { _left = 0f; }

        void OnLine(string speaker, string words, float seconds)
        {
            if (GameSettings.Subtitles == 0 || string.IsNullOrEmpty(words)) return;
            float k = GameSettings.SubtitleScale, face = Layout.SubtitlePortrait * Mathf.Lerp(1f, k, 0.6f);
            bool has = Kit.HasSprite("crew_" + speaker);
            _face.enabled = has; if (has) _face.sprite = Kit.Sprite("crew_" + speaker);
            _face.rectTransform.sizeDelta = Vector2.one * face; _face.rectTransform.anchoredPosition = new Vector2(face * 0.22f, 6f);
            string hex = ColorUtility.ToHtmlStringRGB(Kit.SpeakerColour(speaker));
            _text.fontSize = Mathf.RoundToInt(Layout.SubtitleText * k);
            _text.text = has ? "<color=#" + hex + ">" + Kit.SpeakerName(speaker) + "</color>  " + words : words;
            float left = has ? face * 0.72f + 14f : Layout.SubtitlePadX;
            float w = Mathf.Min(_text.preferredWidth + 2f, Layout.SubtitleMaxWidth * Mathf.Max(1f, k));
            _text.rectTransform.sizeDelta = new Vector2(w, 10f);
            float h = _text.preferredHeight;
            _text.rectTransform.sizeDelta = new Vector2(w, h); _text.rectTransform.anchoredPosition = new Vector2(left, 0f);
            _rt.sizeDelta = new Vector2(left + w + Layout.SubtitlePadX, Mathf.Max(h + Layout.SubtitlePadY * 2f, 64f));
            _left = Mathf.Max(seconds, 1.4f) + 0.25f; _pop.Snap(0.86f);
        }

        public void Tick(float dt)
        {
            _left -= dt;
            _alpha = Mathf.MoveTowards(_alpha, _left > 0f ? 1f : 0f, dt * (_left > 0f ? 10f : 5f));
            _group.Show(_alpha); Showing = _alpha > 0f;
            if (_alpha <= 0f) return;
            _rt.localScale = Vector3.one * _pop.Step(1f, 3.2f, 0.55f, dt);
            // Ride above the haul screen's shelf, and clear of the bars in the prelude.
            float y = Run.State == RunState.Haul ? Layout.ShelfY + Layout.ShelfCrew + 40f : Run.State == RunState.Prelude && !Practice.Active ? 116f : Layout.SubtitleY;
            _rt.anchoredPosition = new Vector2(0f, y);
        }
    }
}
