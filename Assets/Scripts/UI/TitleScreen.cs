using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ahoy.UI
{
    /// <summary>
    /// The main menu: the logo riding a swell over the live storm, and a few things to choose from down the left. Stick, d-pad, arrows or WASD,
    /// and mouse. The amber plate shows where you are; a click anywhere else does nothing.
    /// </summary>
    public sealed class TitleScreen
    {
        sealed class Row { public Text Text; public RectTransform Rect; public Action Press; public float Y; public bool On = true; }

        readonly RectTransform _root, _logo, _menu, _select; readonly CanvasGroup _group; readonly Image _glow; readonly Text _best, _version; readonly GlyphView _glyph;
        readonly Row[] _rows; readonly Row _friends; PauseMenu _settings; readonly UiRoot _ui; TogetherScreen _together;
        float _time, _alpha; bool _leaving; int _focus, _dir; Vector2 _mouse; Spring _drop = new Spring(1f), _plate, _pop = new Spring(1f);

        public TitleScreen(UiRoot ui)
        {
            _ui = ui; _root = Kit.Fill("Title", ui.Canvas); _group = Kit.Group(_root, 0f);
            var mid = new Vector2(0.5f, 0.5f); var bottom = new Vector2(0.5f, 0f); var left = new Vector2(0f, 0.5f);
            // Dark behind the words, so that they hold when the whole sky goes white.
            Kit.Pic("soft", _root, left, mid, new Vector2(Layout.LogoX, Layout.LogoY), new Vector2(1500f, 760f), Kit.A(Kit.Hex("070809"), 0.55f));
            _logo = Kit.Box("Logo", _root, left, mid, new Vector2(Layout.LogoX, Layout.LogoY), new Vector2(Layout.LogoWidth, Layout.LogoHeight));
            var tex = Resources.Load<Texture2D>("UI/logo");
            if (tex != null) { var raw = _logo.gameObject.AddComponent<RawImage>(); raw.texture = tex; raw.raycastTarget = false; }

            _menu = Kit.Box("Menu", _root, Vector2.zero, bottom, new Vector2(Layout.MenuX, 0f), new Vector2(Layout.MenuWidth, Layout.MenuTop));
            Kit.Pic("soft", _menu, bottom, mid, new Vector2(0f, Layout.MenuTop - Layout.MenuRow), new Vector2(1100f, 900f), Kit.A(Kit.Hex("070809"), 0.72f));
            _select = Kit.Box("Here", _menu, bottom, mid, Vector2.zero, new Vector2(Layout.MenuWidth, Layout.MenuPlate));
            _glow = Kit.Pic("soft", _select, Vector2.zero, new Vector2(Layout.MenuWidth * 1.5f, 200f), Kit.A(Kit.Amber, 0.3f));
            Kit.Plate("select", _select, Layout.MenuPlate);
            _glyph = new GlyphView(_select, Layout.MenuGlyph);
            _glyph.Rect.anchorMin = _glyph.Rect.anchorMax = left; _glyph.Rect.pivot = left; _glyph.Rect.anchoredPosition = new Vector2(12f, 0f);

            _rows = new[] { Add(0, "Play", Play), _friends = Add(1, "Online", Friends), Add(2, "Settings", () => _settings.Open()), Add(3, "Quit", PauseMenu.Quit) };
            _best = Kit.Words("", _menu, Kit.Body, Layout.MenuBest, Kit.Cream, TextAnchor.MiddleLeft, Vector2.zero, left, new Vector2(Layout.MenuTextX, Layout.MenuBestY));
            var corner = new Vector2(1f, 0f);
            _version = Kit.Words("", _root, Kit.Body, 24, Kit.A(Kit.Cream, 0.75f), TextAnchor.LowerRight, corner, corner, new Vector2(-28f, 20f));
            _plate = new Spring(_rows[0].Y);
            Arrange(false);
        }

        Row Add(int i, string word, Action press)
        {
            var bottom = new Vector2(0.5f, 0f); var mid = new Vector2(0.5f, 0.5f); float y = Layout.MenuTop - i * Layout.MenuRow;
            var rect = Kit.Box(word, _menu, bottom, mid, new Vector2(0f, y), new Vector2(Layout.MenuWidth, Layout.MenuRow));
            return new Row { Rect = rect, Y = y, Press = press, Text = Kit.Words(word, rect, Kit.Display, Layout.MenuText, Kit.Cream, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(Layout.MenuTextX, 2f), false) };
        }

        /// "Online" is only there when it can work. Without it the menu sits exactly where it always has.
        void Arrange(bool friends)
        {
            _friends.On = friends; _friends.Rect.gameObject.SetActive(friends);
            _version.text = "Version " + Release.Number + (friends ? "" : "  -  online not set up") + (Trying.Words.Length > 0 ? "  -  " + Trying.Words : "");
            float y = Layout.MenuTop + (friends ? Layout.MenuRow : 0f);
            foreach (var r in _rows) { if (!r.On) continue; r.Y = y; r.Rect.anchoredPosition = new Vector2(0f, y); y -= Layout.MenuRow; }
        }

        /// Made the first time it's wanted, so that playing alone never has it.
        void Friends() { if (_together == null) _together = new TogetherScreen(_ui, _root); _together.Open(); }

        public void OnState(RunState s)
        {
            if (s != RunState.Title) return;
            Arrange(TogetherScreen.Offered);
            _time = 0f; _leaving = false; _drop.Snap(1f); _pop.Snap(1f);
            _focus = 0; _dir = 0; _plate.Snap(_rows[0].Y);
            _best.text = HaulResult.Best > 0 ? "Best  " + HaulResult.Best : "";
            if (Mouse.current != null) _mouse = Mouse.current.position.ReadValue();
        }

        void Play()
        {
            _leaving = true;
            Sfx.PlayUi("ui_start", 1f);
            Run.RequestStart();
            // If nobody is listening yet, let the player try again rather than hang.
            if (Run.State == RunState.Title) _leaving = false;
        }

        public void Tick(float dt, bool listen, PauseMenu menu)
        {
            _settings = menu;
            bool on = Run.State == RunState.Title;
            if (_together == null && TogetherScreen.Called) Friends();
            bool busy = _together != null && _together.Tick(dt, listen);
            if (on && _friends.On != TogetherScreen.Offered) { Arrange(!_friends.On); if (!_rows[_focus].On) _focus = 0; }
            _alpha = Mathf.MoveTowards(_alpha, on && !menu.IsOpen && !_leaving && !busy ? 1f : 0f, dt * (on ? 2.2f : 5f));
            _group.Show(Ease.InOut(_alpha));
            if (_alpha <= 0f && !on) return;
            _time += dt;

            float drop = _drop.Step(0f, 0.85f, 0.55f, dt), swell = Mathf.Sin(_time * 1.1f);
            _logo.anchoredPosition = new Vector2(Layout.LogoX, Layout.LogoY + drop * 700f + swell * 7f);
            _logo.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_time * 0.8f + 0.6f) * 1.3f - drop * 9f);
            _menu.anchoredPosition = new Vector2(Layout.MenuX, Mathf.Lerp(-_rows[0].Y - 80f, 0f, Ease.Out((_time - 0.5f) / 0.6f)));

            if (on && listen && !busy && !_leaving && _time > 0.6f) Drive();

            float y = _plate.Step(_rows[_focus].Y, 5.5f, 0.8f, dt), pop = _pop.Step(1f, 3f, 0.45f, dt);
            _select.anchoredPosition = new Vector2(0f, y);
            _select.localScale = new Vector3(pop, 1f - (pop - 1f) * 0.5f, 1f);
            _glow.Tint(Kit.A(Kit.Amber, 0.24f + 0.1f * Mathf.Sin(_time * 3.1f)));
            _glyph.Set(Act.Confirm);
            foreach (var r in _rows) r.Text.Tint(Color.Lerp(Kit.Cream, Kit.Ink, Mathf.Clamp01(1f - Mathf.Abs(y - r.Y) / (Layout.MenuRow * 0.6f))));
        }

        void Drive()
        {
            if (Controls.PauseDown) { _settings.Open(); return; }

            float v = Controls.MenuMove.y; var pad = Gamepad.current;
            if (pad != null) { float d = pad.dpad.ReadValue().y; if (Mathf.Abs(d) > Mathf.Abs(v)) v = d; }
            int dir = v > 0.5f ? 1 : v < -0.5f ? -1 : 0;
            if (dir != _dir) { _dir = dir; if (dir != 0) Focus(Next(-dir)); }

            bool click = false; var m = Mouse.current;
            if (m != null && Cursor.visible)
            {
                var p = m.position.ReadValue(); bool moved = (p - _mouse).sqrMagnitude > 1f, down = m.leftButton.wasPressedThisFrame; _mouse = p;
                if (moved || down)
                    for (int i = 0; i < _rows.Length; i++)
                        if (_rows[i].On && RectTransformUtility.RectangleContainsScreenPoint(_rows[i].Rect, p, null)) { Focus(i); click = down; break; }
            }
            if (!click && !Controls.ConfirmDown) return;
            _pop.Velocity -= 5f;
            _rows[_focus].Press();
        }

        int Next(int by) { int i = _focus; do i = (i + by + _rows.Length) % _rows.Length; while (!_rows[i].On); return i; }

        void Focus(int i)
        {
            if (i == _focus) return;
            _focus = i; _pop.Velocity += 1.6f;
            Sfx.PlayUi("ui_move", 0.7f);
        }
    }
}
