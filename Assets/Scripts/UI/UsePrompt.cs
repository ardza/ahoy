using UnityEngine;
using UnityEngine.UI;

namespace Ahoy.UI
{
    /// <summary>By the hands: the Use button and what it would do with what is in them. Nothing when it would do nothing.</summary>
    public sealed class UsePrompt
    {
        /// Seconds it stays plain after it changes, and how faint it is after that. As the hands do.
        const float Linger = 4f, Resting = 0.38f;
        readonly RectTransform _rt; readonly CanvasGroup _group; readonly GlyphView _glyph; readonly Text _text; readonly Image _track, _fill; string _words = ""; float _alpha, _quiet;

        public UsePrompt(UiRoot ui)
        {
            var at = new Vector2(Layout.Edge + Layout.HandSlot * 2f + Layout.HandGap + 24f, Layout.Edge + Layout.HandSlot + 42f); // clear of two lines of speech
            _rt = Kit.Box("Use", ui.Safe, Vector2.zero, new Vector2(0f, 0.5f), at, new Vector2(200f, Layout.PromptHeight)); _group = Kit.Group(_rt, 0f);
            Kit.Plate("pill", _rt, Layout.PromptHeight); _glyph = new GlyphView(_rt, Layout.PromptGlyph); var left = new Vector2(0f, 0.5f);
            // Round the button while the hands are at work, as it is for Grab.
            var ring = new Vector2(Layout.HoldRing, Layout.HoldRing); var on = new Vector2(Layout.PromptPad + Layout.PromptGlyph * 0.5f, 0f); var mid = new Vector2(0.5f, 0.5f);
            _track = Kit.Pic("ring_track", _rt, left, mid, on, ring); _fill = Kit.Pic("ring_fill", _rt, left, mid, on, ring);
            _fill.type = Image.Type.Filled; _fill.fillMethod = Image.FillMethod.Radial360; _fill.fillOrigin = (int)Image.Origin360.Top; _fill.fillClockwise = true; _fill.fillAmount = 0f; _track.enabled = _fill.enabled = false;
            _text = Kit.Words("", _rt, Kit.Body, Layout.PromptText, Kit.Cream, TextAnchor.MiddleLeft, left, left, Vector2.zero, false);
        }

        public void Tick(float dt)
        {
            string words = Captain.Instance != null ? Captain.Instance.UseWords : ""; bool on = words.Length > 0, changed = on && words != _words;
            if (changed) { _words = words; _text.text = words; _quiet = 0f; } else _quiet += dt;
            if (!on && _alpha <= 0f) _words = "";
            float want = !on ? 0f : _quiet < Linger ? 1f : Resting; _alpha = Mathf.MoveTowards(_alpha, want, dt * (want > _alpha ? 8f : on ? 1.4f : 6f)); _group.Show(Ease.InOut(_alpha));
            float made = Captain.Instance != null ? Captain.Instance.MakeProgress : 0f; if (made > 0f) _quiet = 0f; _track.enabled = _fill.enabled = made > 0f; _fill.fillAmount = made;
            if (_alpha <= 0f) return;
            if (!_glyph.Set(Act.Use) && !changed) return;
            float x = Layout.PromptPad + _glyph.Width + Layout.PromptGap; _glyph.Rect.anchoredPosition = new Vector2(Layout.PromptPad, 0f); _text.rectTransform.anchoredPosition = new Vector2(x, 0f);
            _rt.sizeDelta = new Vector2(x + _text.preferredWidth + Layout.PromptEnd, Layout.PromptHeight);
        }
    }
}
