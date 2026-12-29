using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ahoy.UI
{
    /// <summary>The logo, riding a swell over the live scene, and one button.</summary>
    public sealed class TitleScreen
    {
        readonly RectTransform _root, _logo, _start, _mini; readonly CanvasGroup _group; readonly GlyphView _glyph, _miniGlyph; readonly Text _word, _miniWord; readonly Image _glow;
        float _time, _alpha; bool _leaving; Spring _drop = new Spring(1f), _press = new Spring(1f);

        public TitleScreen(UiRoot ui)
        {
            _root = Kit.Fill("Title", ui.Canvas); _group = Kit.Group(_root, 0f);
            var mid = new Vector2(0.5f, 0.5f);
            _logo = Kit.Box("Logo", _root, mid, mid, new Vector2(0f, Layout.LogoY), new Vector2(Layout.LogoWidth, Layout.LogoHeight));
            var tex = Resources.Load<Texture2D>("UI/logo");
            if (tex != null) { var raw = _logo.gameObject.AddComponent<RawImage>(); raw.texture = tex; raw.raycastTarget = false; }

            _start = Kit.Box("Start", _root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, Layout.StartY), new Vector2(400f, Layout.StartHeight));
            _glow = Kit.Pic("soft", _start, Vector2.zero, new Vector2(620f, 210f), Kit.A(Kit.Amber, 0.3f));
            Kit.Plate("pill", _start, Layout.StartHeight);
            _glyph = new GlyphView(_start, Layout.StartGlyph);
            _word = Kit.Words("Start", _start, Kit.Display, Layout.StartText, Kit.Cream, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero);

            _mini = Kit.Box("Settings", _root, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-Layout.Edge, Layout.Edge), new Vector2(200f, Layout.MiniGlyph));
            _miniGlyph = new GlyphView(_mini, Layout.MiniGlyph);
            _miniWord = Kit.Words("Settings", _mini, Kit.Body, Layout.MiniText, Kit.Cream, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero);
        }

        public void OnState(RunState s)
        {
            if (s != RunState.Title) return;
            _time = 0f; _leaving = false; _drop.Snap(1f); _press.Snap(1f);
        }

        public void Tick(float dt, bool listen, PauseMenu menu)
        {
            bool on = Run.State == RunState.Title;
            _alpha = Mathf.MoveTowards(_alpha, on && !menu.IsOpen && !_leaving ? 1f : 0f, dt * (on ? 2.2f : 5f));
            _group.Show(Ease.InOut(_alpha));
            if (_alpha <= 0f && !on) return;
            _time += dt;

            float drop = _drop.Step(0f, 0.85f, 0.55f, dt);
            float swell = Mathf.Sin(_time * 1.1f);
            _logo.anchoredPosition = new Vector2(0f, Layout.LogoY + drop * 700f + swell * 7f);
            _logo.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_time * 0.8f + 0.6f) * 1.3f - drop * 9f);

            LayoutRow(_glyph, _word, Act.Confirm, Layout.StartGlyph, 12f, 34f, _start, Layout.StartHeight);
            LayoutRow(_miniGlyph, _miniWord, Act.Pause, Layout.MiniGlyph, 0f, 0f, _mini, Layout.MiniGlyph);
            float show = Ease.Out((_time - 0.9f) / 0.5f);
            _start.anchoredPosition = new Vector2(0f, Mathf.Lerp(Layout.StartY - 90f, Layout.StartY, show));
            float press = _press.Step(1f, 3.2f, 0.45f, dt);
            _start.localScale = Vector3.one * (press * show * (1f + 0.018f * Mathf.Sin(_time * 3.1f)));
            _glow.Tint(Kit.A(Kit.Amber, 0.26f + 0.12f * Mathf.Sin(_time * 3.1f)));

            if (!on || !listen || _leaving || _time < 0.4f) return;
            if (Controls.PauseDown) { menu.Open(); return; }
            var mouse = Mouse.current;
            bool click = mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.visible;
            if (click && RectTransformUtility.RectangleContainsScreenPoint(_mini, mouse.position.ReadValue(), null)) { menu.Open(); return; }
            click &= RectTransformUtility.RectangleContainsScreenPoint(_start, mouse.position.ReadValue(), null); // a stray click shouldn't set the clock going
            if (Controls.ConfirmDown || click)
            {
                _leaving = true; _press.Velocity = -9f;
                Sfx.PlayUi("ui_start", 1f);
                Run.RequestStart();
                // If nobody is listening yet, let the player try again rather than hang.
                if (Run.State == RunState.Title) { _leaving = false; }
            }
        }

        static void LayoutRow(GlyphView g, Text t, Act act, float size, float pad, float end, RectTransform box, float height)
        {
            if (!g.Set(act) && box.sizeDelta.y == height && t.rectTransform.anchoredPosition.x > 0f) return;
            float gap = size * 0.28f;
            g.Rect.anchoredPosition = new Vector2(pad, 0f);
            t.rectTransform.anchoredPosition = new Vector2(pad + g.Width + gap, 0f);
            box.sizeDelta = new Vector2(pad + g.Width + gap + t.preferredWidth + end, height);
        }
    }
}
