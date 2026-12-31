using System;
using System.Collections;
using System.Collections.Generic;
using Ahoy.Net;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ahoy.UI
{
    /// <summary>
    /// Pause and settings in one panel. Works with arrows/WASD, stick or d-pad, and mouse; the amber plate always shows where you are.
    /// </summary>
    public sealed class PauseMenu
    {
        enum Kind { Button, Slider, Choice }

        sealed class Row
        {
            public Kind Kind; public Func<string> Label; public Action Press; public Func<float> Get; public Action<float> Set; public float Step = 0.1f;
            public Func<int> Pick; public Action<int> Choose; public Func<string[]> Names; public Func<bool> When;
            public RectTransform Rect, Track; public Text Text, Value; public Image Fill, Knob, Prev, Next; public Spring Nudge; public float Shown = -1f; public float Y; public Page Page;
        }

        readonly UiRoot _ui; readonly RectTransform _root, _panel, _select; readonly CanvasGroup _group; readonly Text _title; readonly List<Row> _rows = new List<Row>();
        int _focus; bool _open, _dragging, _clicked; float _alpha, _repeat; int _repeats; Vector2Int _dir; Vector2 _mouse; Spring _selY, _pop = new Spring(0f), _selPop = new Spring(1f);
        float _timeScale = 1f; bool _paused, _live, _atMenu;

        public bool IsOpen => _open;

        public PauseMenu(UiRoot ui)
        {
            _ui = ui; var mid = new Vector2(0.5f, 0.5f);
            _root = Kit.Fill("Pause", ui.Canvas); _group = Kit.Group(_root, 0f);
            var dim = Kit.Fill("dim", _root).gameObject.AddComponent<Image>(); dim.color = Kit.A(Kit.Hex("0a1620"), 0.62f); dim.raycastTarget = false;
            _panel = Kit.Box("Panel", _root, mid, mid, Vector2.zero, new Vector2(Layout.PanelWidth, 600f));
            var back = Kit.Pic("panel", _panel, Vector2.zero, Vector2.zero); back.rectTransform.anchorMin = Vector2.zero; back.rectTransform.anchorMax = Vector2.one;
            
            _title = Kit.Words("", _panel, Kit.Display, Layout.PanelTitle, Kit.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), mid, new Vector2(0f, -Layout.PanelTitleY));
            _select = Kit.Pic("select", _panel, new Vector2(0.5f, 1f), mid, Vector2.zero, new Vector2(Layout.PanelWidth - Layout.RowInset * 2f, Layout.RowHeight + 4f)).rectTransform;
            Kit.Round(_select.GetComponent<Image>(), Layout.RowHeight + 4f);

            bool Playing() => Run.State != RunState.Title;
            On(Page.Main);
            Button(() => Playing() ? "Resume" : "Back", () => Close(null));
            // Playing together, these two are the host's; the guest can leave.
            bool Mine() => Playing() && !Duo.Guest;
            Button(() => "Restart", () => Close(() => { Sfx.PlayUi("ui_start", 0.9f); Run.RequestRestart(); }), Mine);
            Button(() => "Controls", () => Go(Page.Controls));
            Button(() => "Picture", () => Go(Page.Picture));
            Button(() => "Sound", () => Go(Page.Sound));
            Button(() => "Main menu", () => Close(() => Run.RequestTitle()), Mine);
            Button(() => "Leave", () => Close(Together.Leave), () => Playing() && Duo.Guest);

            On(Page.Controls);
            Button(() => "Buttons", () => Go(Page.Buttons));
            Slider("Look speed", () => Mathf.InverseLerp(0.2f, 2.2f, Controls.UsingGamepad ? ControlSettings.StickSensitivity : ControlSettings.MouseSensitivity),
                v => { float s = Mathf.Lerp(0.2f, 2.2f, v); if (Controls.UsingGamepad) ControlSettings.StickSensitivity = s; else ControlSettings.MouseSensitivity = s; }, 0.05f);
            Choice("Invert look", () => ControlSettings.InvertY ? 1 : 0, i => ControlSettings.InvertY = i == 1, () => OffOn);
            Slider("Aim help", () => ControlSettings.AimAssistStrength, v => ControlSettings.AimAssistStrength = v);
            Slider("Rumble", () => ControlSettings.RumbleStrength, v => ControlSettings.RumbleStrength = v);
            Choice("Show hints", () => GameSettings.Hints ? 1 : 0, i => GameSettings.Hints = i == 1, () => OffOn);
            Button(() => Hints.Fresh ? "Hints reset" : "Reset hints", () => { Hints.Forget(); GameSettings.Hints = true; Relabel(); });
            Button(() => Practice.Wanted ? "Practice is on for next time" : "Do the practice again", () => { Practice.Replay(); Relabel(); });
            Button(() => "Back", () => Go(Page.Main));

            On(Page.Picture);
            Choice("Reduce flashes", () => LookSettings.CalmFlashes ? 1 : 0, i => LookSettings.CalmFlashes = i == 1, () => OffOn);
            Slider("Camera shake", () => ControlSettings.CameraShake, v => ControlSettings.CameraShake = v);
            Slider("Brightness", () => Mathf.InverseLerp(-1f, 1f, LookSettings.Brightness), v => LookSettings.Brightness = Mathf.Lerp(-1f, 1f, v), 0.05f);
            Slider("Field of view", () => Mathf.InverseLerp(50f, 85f, ControlSettings.FieldOfView), v => ControlSettings.FieldOfView = Mathf.Lerp(50f, 85f, v));
            Choice("Graphics", () => (int)LookSettings.Quality, i => LookSettings.Quality = (LookQuality)i, () => Levels);
            Slider("Resolution", () => Mathf.InverseLerp(0.5f, 1f, LookSettings.RenderScale), v => LookSettings.RenderScale = Mathf.Lerp(0.5f, 1f, v));
            Choice("Background blur", () => LookSettings.DepthOfField ? 1 : 0, i => LookSettings.DepthOfField = i == 1, () => OffOn);
            Choice("VSync", () => LookSettings.VSync ? 1 : 0, i => LookSettings.VSync = i == 1, () => OffOn);
            Button(() => "Back", () => Go(Page.Main));

            On(Page.Sound);
            Slider("Volume", () => GameSettings.Master, v => GameSettings.Master = v);
            Slider("Music", () => GameSettings.Music, v => GameSettings.Music = v);
            Slider("Sounds", () => GameSettings.Effects, v => GameSettings.Effects = v);
            Slider("Voices", () => GameSettings.Voice, v => GameSettings.Voice = v);
            Choice("Subtitles", () => GameSettings.Subtitles, i => GameSettings.Subtitles = i, () => Sizes);
            Button(() => "Back", () => Go(Page.Main));

            On(Page.Buttons);
            Button(() => "Back", () => Go(Page.Controls));

            foreach (var r in _rows) Build(r);
            BuildButtons();
        }

        enum Page { Main, Controls, Picture, Sound, Buttons }
        Page _page, _adding;
        void On(Page p) => _adding = p;

        void Go(Page p)
        {
            var from = _page; _page = p; _dragging = false;
            LayOut();
            // Coming back lands on the row you left by.
            _focus = FirstRow();
            for (int i = 0; i < _rows.Count; i++) if (_rows[i].Rect.gameObject.activeSelf && _rows[i].Label() == from.ToString()) { _focus = i; break; }
            _selY.Snap(_rows[_focus].Y); _selPop.Velocity += 1.6f; _pop.Snap(0.86f);
            Sfx.PlayUi("ui_select", 0.7f);
        }

        int FirstRow() { for (int i = 0; i < _rows.Count; i++) if (_rows[i].Rect.gameObject.activeSelf) return i; return 0; }
        void Relabel() { foreach (var r in _rows) if (r.Rect.gameObject.activeSelf) r.Text.text = r.Label(); }

        // ------------------------------------------------------------------ what every button does

        static readonly string[,] Map =
        {
            { "Move", "WASD", "L", "LS" }, { "Look", "Mouse", "R", "RS" }, { "Jump, climb out", "Space", "\u00D7", "A" }, { "Run", "Shift", "L3", "L3" }, { "Grab, use", "E", "\u25A1", "X" }, { "Drop", "Q", "\u25CB", "B" },
            { "Aim", "Right click", "L2", "LT" }, { "Throw, paddle", "Left click", "R2", "RT" }, { "Hold on", "Ctrl", "L1", "LB" }, { "Whistle", "F", "R1", "RB" }, { "Emotes (hold)", "T", "Up", "Up" }, { "Use what you hold", "R", "\u25B3", "Y" }, { "What's aboard", "Tab", "Down", "Down" }, { "Notebook", "B", "Right", "Right" }, { "Pause", "Esc", "Options", "Menu" },
        };
        static bool Book => ((Ahoy.AtSea.OpenSea.Alone | Ahoy.AtSea.OpenSea.ForTwo) & Ahoy.AtSea.LegMore.Making) != 0;
        static bool Looks => Using.Enabled && Using.Cargo;
        RectTransform _buttons;

        void BuildButtons()
        {
            var top = new Vector2(0.5f, 1f); var left = new Vector2(0f, 0.5f); var mid = new Vector2(0.5f, 0.5f); int rows = Map.GetLength(0), n = rows - (Emotes.Enabled ? 0 : 1) - (Using.Enabled ? 0 : 1) - (Looks ? 0 : 1) - (Book ? 0 : 1); float w = Layout.PanelWidth - Layout.RowInset * 2f;
            _buttons = Kit.Box("Buttons", _panel, top, top, new Vector2(0f, -Layout.RowsTop + 8f), new Vector2(w, (n + 1) * Layout.ButtonsRow));
            string[] heads = { "", "Keyboard", "PlayStation", "Xbox" }; float[] x = { Layout.RowLabelX, w * 0.52f, w * 0.725f, w * 0.90f };
            for (int c = 1; c < 4; c++) Kit.Words(heads[c], _buttons, Kit.Body, 22f, Kit.Faded, TextAnchor.MiddleCenter, new Vector2(0f, 1f), mid, new Vector2(x[c], -Layout.ButtonsRow * 0.5f), false);
            for (int i = 0, at = 0; i < rows; i++)
            {
                if (!Emotes.Enabled && Map[i, 1] == "T" || !Using.Enabled && Map[i, 1] == "R" || !Looks && Map[i, 1] == "Tab" || Map[i, 1] == "B" && !Book) continue;
                float y = -(at++ + 1.5f) * Layout.ButtonsRow;
                Kit.Words(Using.Enabled && Map[i, 1] == "E" ? "Grab" : Map[i, 0], _buttons, Kit.Body, Layout.RowText, Kit.Cream, TextAnchor.MiddleLeft, new Vector2(0f, 1f), left, new Vector2(x[0], y), false);
                for (int c = 1; c < 4; c++)
                {
                    var g = new GlyphView(_buttons, Layout.ButtonsGlyph); g.Set(Map[i, c], c > 1);
                    g.Rect.anchorMin = g.Rect.anchorMax = new Vector2(0f, 1f); g.Rect.pivot = mid; g.Rect.anchoredPosition = new Vector2(x[c], y);
                }
            }
        }

        static readonly string[] OffOn = { "Off", "On" }, Sizes = { "Off", "Small", "Medium", "Large" }, Levels = { "Low", "Medium", "High", "Ultra" };

        void Button(Func<string> label, Action press, Func<bool> when = null) => _rows.Add(new Row { Page = _adding, Kind = Kind.Button, Label = label, Press = press, When = when });
        void Slider(string label, Func<float> get, Action<float> set, float step = 0.1f) => _rows.Add(new Row { Page = _adding, Kind = Kind.Slider, Label = () => label, Get = get, Set = set, Step = step });
        void Choice(string label, Func<int> pick, Action<int> choose, Func<string[]> names) => _rows.Add(new Row { Page = _adding, Kind = Kind.Choice, Label = () => label, Pick = pick, Choose = choose, Names = names });

        void Build(Row r)
        {
            var left = new Vector2(0f, 0.5f); var right = new Vector2(1f, 0.5f); var mid = new Vector2(0.5f, 0.5f); float w = Layout.PanelWidth - Layout.RowInset * 2f;
            r.Rect = Kit.Box("Row", _panel, new Vector2(0.5f, 1f), mid, Vector2.zero, new Vector2(w, Layout.RowHeight));
            bool b = r.Kind == Kind.Button;
            r.Text = Kit.Words("", r.Rect, b ? Kit.Display : Kit.Body, b ? Layout.RowText * 1.18f : Layout.RowText, Kit.Cream, b ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft, b ? mid : left, b ? mid : left, new Vector2(b ? 0f : Layout.RowLabelX, 0f), false);
            if (r.Kind == Kind.Slider)
            {
                r.Track = Kit.Pic("track", r.Rect, right, right, new Vector2(-Layout.SliderRight, 0f), new Vector2(Layout.SliderWidth, Layout.SliderHeight)).rectTransform;
                Thin(r.Track.GetComponent<Image>());
                r.Fill = Kit.Pic("fill", r.Track, left, left, Vector2.zero, new Vector2(0f, Layout.SliderHeight)); Thin(r.Fill);
                r.Knob = Kit.Pic("knob", r.Track, left, mid, Vector2.zero, Vector2.one * Layout.SliderKnob);
            }
            else if (r.Kind == Kind.Choice)
            {
                float cx = -Layout.SliderRight - Layout.SliderWidth * 0.5f;
                r.Value = Kit.Words("", r.Rect, Kit.Body, Layout.RowText, Kit.Cream, TextAnchor.MiddleCenter, right, mid, new Vector2(cx, 0f), false);
                r.Prev = Kit.Pic("chevron", r.Rect, right, mid, new Vector2(cx - Layout.SliderWidth * 0.5f + 8f, 0f), new Vector2(24f, 24f));
                r.Next = Kit.Pic("chevron", r.Rect, right, mid, new Vector2(cx + Layout.SliderWidth * 0.5f - 8f, 0f), new Vector2(24f, 24f));
                r.Next.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            }
        }

        /// The rounded ends are drawn for a 32 pixel bar.
        static void Thin(Image i) => i.pixelsPerUnitMultiplier = 32f / Layout.SliderHeight;

        // ------------------------------------------------------------------ open and close

        public void Open()
        {
            if (_open) return;
            _open = true; _page = Page.Main; _dir = Vector2Int.zero; _dragging = false; _repeat = 0f;
            Hold();
            Sfx.PlayUi("ui_select", 0.7f);
            LayOut(); _focus = FirstRow();
            _selY.Snap(_rows[_focus].Y); _pop.Snap(0f);
            if (Mouse.current != null) _mouse = Mouse.current.position.ReadValue();
        }

        /// Stops the ship while the menu is up. Nobody can stop it for a friend as well, so then only the captain stands still.
        void Hold()
        {
            bool playing = Run.State != RunState.Title;
            _live = Duo.Live; _atMenu = !playing;
            Run.MenuOpen = playing && _live;
            if (!playing || Duo.Live || _paused) return;
            _paused = true; _timeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Run.Paused = true; Time.timeScale = 0f;
        }

        void Close(Action then)
        {
            if (!_open) return;
            _open = false;
            Sfx.PlayUi("ui_select", 0.6f);
            ControlSettings.Save(); GameSettings.Save();
            _ui.StartCoroutine(Resume(then));
        }

        /// One frame later, so the press that closed the menu isn't also a jump.
        IEnumerator Resume(Action then)
        {
            yield return null;
            if (!_open) Run.MenuOpen = false;
            if (_paused && !_open) { _paused = false; Time.timeScale = _timeScale; Run.Paused = false; }
            then?.Invoke();
        }

        public static void Quit()
        {
            ControlSettings.Save(); GameSettings.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false; // Application.Quit does nothing in the editor
#else
            Application.Quit();
#endif
        }

        void LayOut()
        {
            _title.text = _page != Page.Main ? _page.ToString() : Run.State == RunState.Title ? "Settings" : Duo.Live ? Run.State == RunState.Sea ? "Still at sea" : "Still sinking!" : "Paused";
            _buttons.gameObject.SetActive(_page == Page.Buttons);
            float y = -Layout.RowsTop - (_page == Page.Buttons ? _buttons.sizeDelta.y : 0f);
            foreach (var r in _rows)
            {
                bool on = r.Page == _page && (r.When == null || r.When());
                r.Rect.gameObject.SetActive(on);
                if (!on) continue;
                r.Y = y - Layout.RowHeight * 0.5f; r.Rect.anchoredPosition = new Vector2(0f, r.Y); y -= Layout.RowHeight;
                r.Text.text = r.Label(); r.Shown = -1f;
            }
            _panel.sizeDelta = new Vector2(Layout.PanelWidth, -y + Layout.PanelBottom);
        }

        // ------------------------------------------------------------------ every frame

        /// True if the menu used this frame's button presses.
        public bool Tick(float dt)
        {
            bool took = _open;
            if (_open && (_live != Duo.Live || _atMenu != (Run.State == RunState.Title)))
            {
                // The friend has gone, or the run has been called off, with the menu still up.
                if (_atMenu != (Run.State == RunState.Title)) { Close(null); return true; }
                Hold(); LayOut(); _focus = FirstRow(); _selY.Snap(_rows[_focus].Y);
            }
            if (_open) { if (Controls.PauseDown || Controls.BackDown) { if (_page == Page.Main) Close(null); else Go(_page == Page.Buttons ? Page.Controls : Page.Main); } else Drive(dt); }
            else if (!_paused && Controls.PauseDown && Run.State != RunState.Title && (Run.State != RunState.Drowned || Duo.On)) { Open(); took = true; }

            _alpha = Mathf.MoveTowards(_alpha, _open ? 1f : 0f, dt * 6.5f);
            _group.Show(Ease.InOut(_alpha));
            if (_alpha <= 0f) return took;
            float pop = _pop.Step(1f, 2.6f, 0.62f, dt);
            _panel.localScale = Vector3.one * (_open ? Mathf.LerpUnclamped(0.9f, 1f, pop) : Mathf.Lerp(0.95f, 1f, _alpha));
            Paint(dt);
            return took;
        }

        void Drive(float dt)
        {
            var move = Controls.MenuMove;
            var pad = Gamepad.current;
            if (pad != null) { var d = pad.dpad.ReadValue(); if (d.sqrMagnitude > move.sqrMagnitude) move = d; }
            var dir = Vector2Int.zero;
            if (Mathf.Abs(move.y) > 0.5f && Mathf.Abs(move.y) >= Mathf.Abs(move.x)) dir.y = move.y > 0f ? 1 : -1;
            else if (Mathf.Abs(move.x) > 0.5f) dir.x = move.x > 0f ? 1 : -1;
            bool fire = false;
            if (dir != _dir) { _dir = dir; _repeat = 0.38f; _repeats = 0; fire = dir != Vector2Int.zero; }
            else if (dir != Vector2Int.zero && (_repeat -= dt) <= 0f) { _repeats++; _repeat = _repeats > 6 ? 0.045f : 0.1f; fire = true; }
            if (fire) { if (dir.y != 0) Step(-dir.y); else Adjust(_rows[_focus], dir.x); }

            _clicked = false; MouseDrive();
            if (_open && !_clicked && Controls.ConfirmDown) Press(_rows[_focus]);
        }

        void Step(int by)
        {
            int n = _rows.Count, i = _focus;
            do i = (i + by + n) % n; while (!_rows[i].Rect.gameObject.activeSelf);
            Focus(i);
        }

        void Focus(int i)
        {
            if (i == _focus) return;
            _focus = i; _selPop.Velocity += 1.6f;
            Sfx.PlayUi("ui_move", 0.7f);
        }

        void Press(Row r)
        {
            if (r.Kind == Kind.Button) { _selPop.Velocity -= 5f; r.Press(); }
            else if (r.Kind == Kind.Choice) { var n = r.Names(); int i = r.Pick(); r.Choose((i + 1) % Mathf.Max(1, n.Length)); r.Nudge.Velocity += 30f; Sfx.PlayUi("ui_select", 0.7f); }
        }

        void Adjust(Row r, int by)
        {
            if (r.Kind == Kind.Slider)
            {
                float was = r.Get(), v = Mathf.Clamp01(Mathf.Round((was + by * r.Step) / r.Step) * r.Step);
                if (Mathf.Approximately(v, was)) return;
                r.Set(v); r.Nudge.Velocity += by * 14f; Feel(r); Sfx.PlayUi("ui_move", 0.7f);
            }
            else if (r.Kind == Kind.Choice)
            {
                int n = r.Names().Length, i = Mathf.Clamp(r.Pick() + by, 0, n - 1);
                if (i == r.Pick()) return;
                r.Choose(i); r.Nudge.Velocity += by * 40f; Sfx.PlayUi("ui_move", 0.7f);
            }
        }

        static void Feel(Row r) { if (r.Label() == "Rumble") Controls.Rumble(0.6f, 0.6f, 0.2f); }

        void MouseDrive()
        {
            var m = Mouse.current;
            if (m == null || !Cursor.visible) { _dragging = false; return; }
            var p = m.position.ReadValue(); bool moved = (p - _mouse).sqrMagnitude > 1f; _mouse = p;
            bool down = m.leftButton.wasPressedThisFrame;
            if (_dragging)
            {
                var r = _rows[_focus];
                if (!m.leftButton.isPressed) { _dragging = false; Feel(r); Sfx.PlayUi("ui_move", 0.7f); }
                else if (RectTransformUtility.ScreenPointToLocalPointInRectangle(r.Track, p, null, out var l)) r.Set(Mathf.Clamp01(Mathf.InverseLerp(r.Track.rect.xMin + Layout.SliderHeight * 0.5f, r.Track.rect.xMax - Layout.SliderHeight * 0.5f, l.x)));
                return;
            }
            if (!moved && !down) return;
            for (int i = 0; i < _rows.Count; i++)
            {
                var r = _rows[i];
                if (!r.Rect.gameObject.activeSelf || !RectTransformUtility.RectangleContainsScreenPoint(r.Rect, p, null)) continue;
                Focus(i);
                if (!down) return;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(r.Rect, p, null, out var local);
                float right = r.Rect.rect.xMax - Layout.SliderRight - Layout.SliderWidth;
                _clicked = true;
                if (r.Kind == Kind.Button) Press(r);
                else if (r.Kind == Kind.Slider) { if (local.x > right - 20f) _dragging = true; }
                else if (local.x > right - 20f) Adjust(r, local.x > right + Layout.SliderWidth * 0.5f ? 1 : -1);
                else Press(r);
                return;
            }
        }

        void Paint(float dt)
        {
            float y = _selY.Step(_rows[_focus].Y, 5.5f, 0.8f, dt), pop = _selPop.Step(1f, 3f, 0.45f, dt);
            _select.anchoredPosition = new Vector2(0f, y); _select.localScale = new Vector3(pop, 1f - (pop - 1f) * 0.5f, 1f);
            for (int i = 0; i < _rows.Count; i++)
            {
                var r = _rows[i];
                if (!r.Rect.gameObject.activeSelf) continue;
                float near = Mathf.Clamp01(1f - Mathf.Abs(y - r.Y) / (Layout.RowHeight * 0.6f)); // text turns to ink as the plate slides under it
                var c = Color.Lerp(Kit.Cream, Kit.Ink, near);
                r.Text.Tint(c);
                float nudge = r.Nudge.Step(0f, 4f, 0.5f, dt);
                if (r.Kind == Kind.Slider)
                {
                    float v = r.Get();
                    r.Shown = r.Shown < 0f ? v : Ease.Damp(r.Shown, v, _dragging ? 60f : 22f, dt);
                    float x = Mathf.Lerp(Layout.SliderHeight * 0.5f, Layout.SliderWidth - Layout.SliderHeight * 0.5f, r.Shown);
                    r.Fill.rectTransform.sizeDelta = new Vector2(x + Layout.SliderHeight * 0.5f, Layout.SliderHeight);
                    r.Knob.rectTransform.anchoredPosition = new Vector2(x, 0f);
                    r.Knob.rectTransform.localScale = Vector3.one * (1f + 0.14f * near + Mathf.Abs(nudge) * 0.06f);
                }
                else if (r.Kind == Kind.Choice)
                {
                    var names = r.Names(); int k = Mathf.Clamp(r.Pick(), 0, names.Length - 1); string s = names[k];
                    if (r.Value.text != s) r.Value.text = s;
                    r.Value.Tint(c); r.Value.rectTransform.anchoredPosition = new Vector2(-Layout.SliderRight - Layout.SliderWidth * 0.5f + nudge * 4f, 0f);
                    r.Prev.Tint(Kit.A(c, k > 0 ? 1f : 0.25f)); r.Next.Tint(Kit.A(c, k < names.Length - 1 ? 1f : 0.25f));
                }
            }
        }
    }
}
