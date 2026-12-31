using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ahoy.UI
{
    /// <summary>
    /// Which button does what, shown once, at the moment it first matters: a glyph and a word or two. Gone as soon as the player has
    /// done it, back if they are stuck. Buttons only: what to save and where to go is theirs to find out.
    /// </summary>
    public sealed class Hints
    {
        const string Key = "ahoy.hint.";

        sealed class Hint
        {
            public string Id, Words; public Act Act;
            /// Would it help right now?
            public Func<bool> Now;
            /// Did they just do it?
            public Func<bool> Did;
            /// Seconds to leave them to work it out: the first time, and once they have done it before.
            public float Wait, Stuck;
            /// How often to do it before it counts as known.
            public int Need = 1, Done;
            public float Timer;
        }

        static Hints _live;

        /// A hint is up.
        public static bool Showing => _live != null && _live._alpha > 0f;

        readonly List<Hint> _all = new List<Hint>(); readonly RectTransform _rt, _skip; readonly CanvasGroup _group, _skipGroup;
        readonly GlyphView _glyph, _skipGlyph; readonly Text _text, _skipText; readonly Image _skipRing;
        Hint _showing; float _alpha, _skipAlpha, _hold, _turned, _walked, _onTheMove, _rowed; Spring _pop = new Spring(1f);
        IPlayer _p; int _hands, _items, _hadItems; bool _threw, _dropped, _heavy, _aimed, _lined;

        /// True when nothing has been learned yet, or everything was just forgotten.
        public static bool Fresh { get { if (_live != null) foreach (var h in _live._all) if (h.Done > 0) return false; return true; } }

        public static void Forget()
        {
            if (_live == null) return;
            foreach (var h in _live._all) { h.Done = 0; h.Timer = 0f; PlayerPrefs.DeleteKey(Key + h.Id); }
            _live._turned = _live._walked = _live._rowed = 0f; PlayerPrefs.Save();
        }

        public Hints(UiRoot ui)
        {
            _live = this;
            var bottom = new Vector2(0.5f, 0f); var left = new Vector2(0f, 0.5f); var mid = new Vector2(0.5f, 0.5f);
            _rt = Kit.Box("Hint", ui.Canvas, bottom, bottom, new Vector2(0f, Layout.HintY), new Vector2(100f, Layout.PromptHeight)); _group = Kit.Group(_rt, 0f);
            Kit.Plate("pill", _rt, Layout.PromptHeight);
            _glyph = new GlyphView(_rt, Layout.PromptGlyph);
            _text = Kit.Words("", _rt, Kit.Body, Layout.PromptText, Kit.Cream, TextAnchor.MiddleLeft, left, left, Vector2.zero, false);

            var corner = new Vector2(1f, 0f);
            _skip = Kit.Box("Skip", ui.Safe, corner, corner, new Vector2(-Layout.Edge, Layout.Edge), new Vector2(180f, Layout.PromptHeight)); _skipGroup = Kit.Group(_skip, 0f);
            Kit.Plate("pill", _skip, Layout.PromptHeight);
            _skipGlyph = new GlyphView(_skip, Layout.PromptGlyph);
            _skipText = Kit.Words("Skip", _skip, Kit.Body, Layout.SkipText, Kit.Cream, TextAnchor.MiddleLeft, left, left, Vector2.zero, false);
            _skipRing = Kit.Pic("ring_fill", _skip, left, mid, Vector2.zero, Vector2.one * Layout.HoldRing);
            _skipRing.type = Image.Type.Filled; _skipRing.fillMethod = Image.FillMethod.Radial360; _skipRing.fillOrigin = (int)Image.Origin360.Top; _skipRing.fillAmount = 0f;

            // Most pressing first.
            Add("brace", Act.Brace, "Hold on", () => Playing && RollSoon(1.9f, -0.5f) && !_p.InWater, () => Controls.BraceHeld && Playing && RollSoon(2.5f, -1f), 0f, 9999f, 2);
            Add("jump", Act.Jump, "Jump for the raft", NearRaft, () => Controls.JumpDown && NearRaft(), 0.3f, 3f);
            Add("move", Act.Move, "Move", () => Free && (_walked < 0.5f || Practice.Active && Practice.Step == PracticeStep.Move), () => _walked > 0.5f && _onTheMove > 0f, 0.6f, 7f);
            Add("look", Act.Look, "Look around", () => Free && _walked > 0.5f && !_p.Aiming, () => _turned > 70f, 0.8f, 9999f);
            Add("grab", Act.Grab, "Grab", () => Practice.Active && Practice.Step == PracticeStep.Grab && _p.Focus == null, () => _items > _hadItems, 2.5f, 7f);
            Add("throw", Act.Throw, "Throw", () => Free && (_p.Aiming || _p.ThrowReady) && _hands > 0, () => _threw, 0.15f, 2.5f, 2);
            Add("aim", Act.Aim, "Hold to aim", () => Free && _hands > 0 && !_p.Aiming && !_p.ThrowReady && (!Practice.Active || Practice.Step == PracticeStep.Throw), () => _aimed, 1.2f, 14f, 2);
            Add("drop", Act.Drop, "Drop", () => Playing && _hands > 0 && _p.Focus != null && !_p.Focus.CanUse(_p), () => _dropped, 0.8f, 9f);
            Add("sprint", Act.Sprint, "Run", () => Playing && _onTheMove > 1.6f && !_heavy && !Controls.SprintHeld, () => Playing && Controls.SprintHeld && _onTheMove > 0.4f, 0f, 25f);
            Add("row", Act.Throw, "Hold to paddle", AtEdge, () => _rowed > 2f, 0.8f, 9999f);
            Add("cargo", Act.Cargo, "What's aboard", () => CanLook && _hands == 0, () => Looking, 6f, 9999f);
            Add("book", Act.Book, "Your notebook", () => CanLook && _hands == 0 && _p is Captain c && !c.Reads && Ahoy.AtSea.LegSea.Current?.Making != null && Ahoy.AtSea.CraftBook.Begun, () => Controls.BookDown && Run.State == RunState.Sea, 5f, 9999f);
            Add("leak", Act.Pee, "Take a leak", () => CanLook && _hands == 0 && Ahoy.AtSea.LegSea.Current?.Body != null && Ahoy.AtSea.LegSea.Current.Body.Mine.Full > 0.7f, () => Controls.PeeDown && Run.State == RunState.Sea, 4f, 9999f);
            Add("whistle", Act.Whistle, "Whistle for Pip", () => Playing && Run.Elapsed > 9f && Run.Elapsed < 40f && PipWaiting && _hands == 0, () => Controls.WhistleDown && Playing, 2f, 9999f);
        }

        void Add(string id, Act act, string words, Func<bool> now, Func<bool> did, float wait, float stuck, int need = 1) =>
            _all.Add(new Hint { Id = id, Act = act, Words = words, Now = now, Did = did, Wait = wait, Stuck = stuck, Need = need, Done = PlayerPrefs.GetInt(Key + id, 0) });

        // ------------------------------------------------------------------ what is going on

        static bool Playing => Run.State == RunState.Scramble;
        static bool Free => Playing || Practice.Active;

        static bool RollSoon(float before, float after)
        {
            foreach (var r in RunClock.BigRolls) if (r - Run.Elapsed < before && r - Run.Elapsed > after) return true;
            return false;
        }

        bool NearRaft()
        {
            var raft = Links.Raft?.Transform;
            if (!Playing || raft == null || Run.Remaining > 22f || _p.InWater) return false;
            var d = raft.position - _p.Transform.position; d.y = 0f;
            return d.sqrMagnitude < 5.5f * 5.5f && !Links.Raft.Contains(_p.Transform.position, 0.2f);
        }

        /// Standing where holding Throw would paddle.
        bool AtEdge() => Run.State == RunState.Sea && _p is Captain c && c.CanPaddle;

        static bool PipSafe
        {
            get { var c = Links.Raft?.Crew; if (c != null) for (int i = 0; i < c.Count; i++) if (c[i] == "pip") return true; return false; }
        }

        /// By the raft, with enough on it to be worth a look. / Looking.
        static bool CanLook => Captain.Instance != null && Captain.Instance.CargoNear && Links.Raft.Cargo.Count > 2;
        static bool Looking => Captain.Instance != null && Captain.Instance.CargoOpen;

        static bool PipWaiting => CrewRig.Current != null && CrewRig.Current.PipWaiting;

        void Watch(float dt)
        {
            int hands = 0, items = 0; bool heavy = false; var held = _p.Held;
            if (held != null) for (int i = 0; i < held.Count; i++) if (held[i] != null) { items++; if (held[i].Hands > 0) hands++; if (held[i].Hands == 2) heavy = true; }
            int had = _hands; _hadItems = _items; _items = items; _hands = hands; _heavy = heavy;
            // Throwing leaves the hands a beat after the button, so remember the aim rather than the press.
            _threw = hands < had && _lined && !Controls.DropDown; _dropped = Controls.DropDown && had > 0;
            _aimed = _p.Aiming && had > 0; _lined = (_p.Aiming || _p.ThrowReady) && had > 0;
            bool moving = Controls.Move.sqrMagnitude > 0.15f;
            if (moving) _walked += dt;
            _onTheMove = moving ? _onTheMove + dt : 0f;
            _turned += Controls.Look.magnitude;
            if (_p is Captain c && c.Paddling) _rowed += dt;
        }

        // ------------------------------------------------------------------ every frame

        public void Tick(float dt)
        {
            _p = Links.Player;
            Hint want = null;
            if (_p != null && (Free || Run.State == RunState.Sea) && dt > 0f)
            {
                Watch(dt);
                for (int i = 0; i < _all.Count; i++)
                {
                    var h = _all[i];
                    if (h.Did())
                    {
                        // Holding a button is one success, not sixty a second.
                        if (h.Done < h.Need && h.Timer >= 0f) { h.Done++; PlayerPrefs.SetInt(Key + h.Id, h.Done); if (h == _showing) _pop.Velocity += 4f; }
                        h.Timer = -0.6f;
                        continue;
                    }
                    if (h.Timer < 0f) { h.Timer = Mathf.Min(0f, h.Timer + dt); continue; }
                    if (!h.Now()) { h.Timer = Mathf.Max(0f, h.Timer - dt * 2f); continue; }
                    h.Timer += dt;
                    if (want == null && h.Timer >= (h.Done >= h.Need ? h.Stuck : h.Wait)) want = h;
                }
            }
            bool show = want != null && (GameSettings.Hints || Practice.Active) && !Looking;
            if (show && want != _showing && _alpha > 0f) show = false; // let the last one leave first
            bool fresh = show && want != _showing;
            if (fresh) { _showing = want; _text.text = want.Words; _pop.Snap(0.85f); }
            _alpha = Mathf.MoveTowards(_alpha, show ? 1f : 0f, dt * (show ? 6f : 5f));
            _group.Show(Ease.InOut(_alpha));
            if (_alpha <= 0f) { if (!show) _showing = null; }
            else if (_showing != null)
            {
                if (_glyph.Set(_showing.Act) || fresh)
                {
                    float x = Layout.PromptPad; _glyph.Rect.anchoredPosition = new Vector2(x, 0f); x += _glyph.Width + Layout.PromptGap;
                    _text.rectTransform.anchoredPosition = new Vector2(x, 0f); _rt.sizeDelta = new Vector2(x + _text.preferredWidth + Layout.PromptEnd, Layout.PromptHeight);
                }
                _rt.localScale = Vector3.one * _pop.Step(1f, 3f, 0.5f, dt);
            }
            Skip(dt);
        }

        /// Hold Tab, or the top face button, to get straight to it.
        void Skip(float dt)
        {
            bool on = Practice.Active;
            _skipAlpha = Mathf.MoveTowards(_skipAlpha, on ? 1f : 0f, dt * 4f);
            _skipGroup.Show(Ease.InOut(_skipAlpha) * 0.9f);
            if (!on) { _hold = 0f; return; }
            var kb = Keyboard.current; var pad = Gamepad.current;
            bool held = kb != null && kb.tabKey.isPressed || pad != null && pad.buttonNorth.isPressed;
            _hold = held ? _hold + dt / 0.8f : Mathf.MoveTowards(_hold, 0f, dt * 3f);
            _skipRing.fillAmount = Mathf.Clamp01(_hold); _skipRing.enabled = _hold > 0f;
            string g = !Controls.UsingGamepad ? "Tab" : Controls.Glyph(Act.Grab) == "\u25A1" ? "\u25B3" : "Y";
            if (_skipGlyph.Set(g, Controls.UsingGamepad))
            {
                float x = Layout.PromptPad; _skipGlyph.Rect.anchoredPosition = new Vector2(x, 0f); _skipRing.rectTransform.anchoredPosition = new Vector2(x + _skipGlyph.Width * 0.5f, 0f);
                x += _skipGlyph.Width + Layout.PromptGap; _skipText.rectTransform.anchoredPosition = new Vector2(x, 0f); _skip.sizeDelta = new Vector2(x + _skipText.preferredWidth + Layout.PromptEnd, Layout.PromptHeight);
            }
            if (_hold >= 1f) { _hold = 0f; Sfx.PlayUi("ui_select", 0.7f); Practice.Skip(); }
        }
    }
}
