using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Ahoy.UI
{
    /// <summary>What you see while the ship goes down: the watch filling with sea, your hands, your pockets, and the raft's tally. Out at sea and ashore, only the hands and pockets.</summary>
    public sealed class Hud
    {
        readonly UiRoot _ui; readonly CanvasGroup _group; readonly Watch _watch; readonly Hands _hands; readonly Tally _tally; readonly Image _edge;
        float _alpha;

        public Hud(UiRoot ui)
        {
            _ui = ui;
            _edge = Kit.Pic("vignette", ui.Canvas, Vector2.zero, Vector2.zero, Color.clear);
            _edge.rectTransform.anchorMin = Vector2.zero; _edge.rectTransform.anchorMax = Vector2.one;
            var root = Kit.Fill("HUD", ui.Safe); _group = Kit.Group(root, 0f);
            _hands = new Hands(root); _tally = new Tally(ui, root); _watch = new Watch(root);
        }

        public void Dispose() => _tally.Dispose();
        public void OnRestarting() { _hands.Clear(); _tally.Clear(); }
        public void OnState(RunState s) { if (s == RunState.Prelude || s == RunState.Sea) _watch.Hide(); }

        public void Tick(float dt)
        {
            var s = Run.State;
            bool on = s == RunState.Scramble || s == RunState.Leap || s == RunState.Aboard || s == RunState.Sea || (s == RunState.Prelude && (Run.Elapsed > -1.2f || Practice.Active));
            _alpha = Mathf.MoveTowards(_alpha, on ? 1f : 0f, dt * (s == RunState.Drowned ? 1.2f : 4f));
            _group.Show(Ease.InOut(_alpha));
            Edge(dt);
            if (_alpha <= 0f) return;
            _watch.Tick(dt);
            _hands.Tick(dt);
            _tally.Tick(dt);
        }

        Color _edgeColour;
        /// Red pulse for the last ten seconds, sea green when under water.
        void Edge(float dt)
        {
            var want = new Color(0.02f, 0.02f, 0.05f, 0f);
            var p = Links.Player;
            if (Run.State == RunState.Scramble && Run.Remaining < 10f)
            {
                float beat = 1f - Mathf.Repeat(Run.Elapsed, 1f);
                want = new Color(0.75f, 0.1f, 0.03f, Mathf.Lerp(0.16f, 0.42f, 1f - Run.Remaining / 10f) * (0.35f + 0.65f * beat * beat));
            }
            if (p != null && p.InWater && Run.State != RunState.Haul && Run.State != RunState.Title) want = new Color(0.02f, 0.3f, 0.36f, 0.5f);
            _edgeColour = Color.Lerp(want, _edgeColour, Mathf.Exp(-9f * dt));
            _edge.Tint(_edgeColour);
            bool on = _edgeColour.a > 0.004f;
            if (_edge.enabled != on) _edge.enabled = on;
        }

        // ------------------------------------------------------------------ the watch

        sealed class Watch
        {
            readonly RectTransform _rt, _water, _waterA, _waterB, _hand; readonly DigitsView _digits; readonly Image _glow;
            Spring _drop = new Spring(1f), _swing, _kick, _level, _grow = new Spring(1f); float _scroll;

            public Watch(Transform root)
            {
                var top = new Vector2(0.5f, 1f); var mid = new Vector2(0.5f, 0.5f);
                _rt = Kit.Box("Watch", root, top, top, Vector2.zero, new Vector2(Layout.WatchWidth, Layout.WatchHeight));
                var c = new Vector2(0f, -Layout.WatchCentre); var dial = new Vector2(Layout.DialSize, Layout.DialSize);
                _glow = Kit.Pic("soft", _rt, top, mid, c, dial * 2.6f, Color.clear);
                var face = Kit.Pic("watch_face", _rt, top, mid, c, dial);
                face.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                _water = Kit.Box("Water", face.transform, mid, mid, Vector2.zero, Vector2.zero);
                var ws = new Vector2(Layout.WaterWidth + 0.5f, Layout.WaterHeight);
                _waterA = Kit.Pic("watch_water", _water, mid, new Vector2(0.5f, 1f), Vector2.zero, ws, new Color(1f, 1f, 1f, 0.95f)).rectTransform;
                _waterB = Kit.Pic("watch_water", _water, mid, new Vector2(0.5f, 1f), Vector2.zero, ws, new Color(1f, 1f, 1f, 0.95f)).rectTransform;
                _hand = Kit.Pic("watch_hand", _rt, top, mid, c, new Vector2(Layout.HandWidth, Layout.HandHeight)).rectTransform;
                Kit.Pic("watch_glass", _rt, top, mid, c, dial);
                Kit.Pic("watch_ring", _rt, top, top, Vector2.zero, new Vector2(Layout.WatchWidth, Layout.WatchHeight));
                _digits = new DigitsView(_rt, top, mid, c, Layout.DigitWidth, Layout.DigitHeight, Layout.DigitStep);
            }

            public void Hide() { _drop.Snap(1f); _level.Snap(0f); _kick.Snap(0f); }

            public void Tick(float dt)
            {
                float left = Run.State == RunState.Prelude ? RunClock.Length : Run.Remaining;
                bool over = Run.State == RunState.Leap || Run.State == RunState.Sea || Run.State == RunState.Aboard && !(Net.Duo.Playing && left > 0f) || Practice.Active;
                bool hot = left <= 10f && !over;
                _drop.Step(over ? 1f : 0f, 1.3f, 0.55f, dt);
                _rt.anchoredPosition = new Vector2(0f, -Layout.WatchTop + _drop.Value * (Layout.WatchHeight + 30f));

                // It hangs from the top of the frame and swings with the ship.
                var up = ShipMotion.WorldUp;
                float lean = Mathf.Clamp(Mathf.Atan2(up.x, up.y) * Mathf.Rad2Deg * 0.42f, -11f, 11f);
                float jitter = hot ? Mathf.Sin(Run.Elapsed * 61f) * Mathf.Lerp(0.3f, 1.5f, 1f - left / 10f) : 0f;
                float swing = _swing.Step(lean, 0.75f, 0.16f, dt) + jitter;
                _rt.localRotation = Quaternion.Euler(0f, 0f, swing);

                if (_digits.Set(Mathf.CeilToInt(left - 0.001f)) && Run.State == RunState.Scramble && !over)
                {
                    _kick.Velocity += hot ? 7f : 1.6f;
                    if (hot && left > 0f) Sfx.PlayUi("tick", Mathf.Lerp(0.6f, 1f, 1f - left / 10f));
                }
                float kick = _kick.Step(0f, 2.6f, 0.4f, dt);
                _digits.Rect.localScale = Vector3.one * (1f + kick * 0.5f);
                _grow.Step(hot ? 1.18f : 1f, 1.4f, 0.6f, dt); _rt.localScale = Vector3.one * _grow.Value; // bigger only when it matters
                _digits.Rect.localRotation = Quaternion.Euler(0f, 0f, -swing * 0.5f);
                float beat = 1f - Mathf.Repeat(Run.Elapsed, 1f);
                _digits.Tint(hot ? Color.Lerp(new Color(1f, 0.93f, 0.85f), new Color(1f, 0.42f, 0.27f), beat) : Color.white);
                _glow.Tint(hot ? new Color(1f, 0.28f, 0.1f, 0.55f * beat * beat) : Color.clear);

                float k = 1f - left / RunClock.Length;
                float level = _level.Step(k, 0.8f, 0.7f, dt);
                _scroll = Mathf.Repeat(_scroll + dt * Mathf.Lerp(16f, 60f, k), Layout.WaterWidth);
                float y = Mathf.Lerp(-0.46f, 0.52f, level) * Layout.DialSize + Layout.WaterLine;
                _waterA.anchoredPosition = new Vector2(_scroll - Layout.WaterWidth * 0.5f, y); _waterB.anchoredPosition = new Vector2(_scroll + Layout.WaterWidth * 0.5f, y);
                _water.localRotation = Quaternion.Euler(0f, 0f, -swing * 1.6f + _swing.Velocity * 0.05f);
                _hand.localRotation = Quaternion.Euler(0f, 0f, left * 6f * -1f);
            }
        }

        // ------------------------------------------------------------------ hands and pockets

        sealed class SlotView
        {
            public readonly RectTransform Rect; public readonly CanvasGroup Group;
            readonly Image _icon, _ghost; readonly float _rise;
            ItemDef _shown; Spring _pop = new Spring(1f), _show; float _in;
            public ItemDef Shown => _shown;

            public SlotView(RectTransform rect, Image icon, Image ghost, float rise)
            {
                Rect = rect; Group = Kit.Group(rect); _icon = icon; _ghost = ghost; _rise = rise; _icon.enabled = false;
            }

            public void Set(ItemDef d)
            {
                if (d == _shown) return;
                _shown = d;
                if (d != null) { _icon.sprite = Kit.Sprite("item_" + d.Id); _in = 0f; _pop.Velocity = 5f; }
            }

            public void Tick(float dt)
            {
                _in = Mathf.MoveTowards(_in, 1f, dt * 4.5f);
                float have = _show.Step(_shown != null ? 1f : 0f, _shown != null ? 3.4f : 5f, _shown != null ? 0.5f : 1f, dt);
                bool on = have > 0.02f; if (_icon.enabled != on) _icon.enabled = on;
                if (on) { _icon.rectTransform.localScale = Vector3.one * Mathf.Max(0f, have); _icon.rectTransform.anchoredPosition = new Vector2(0f, _rise * have - (1f - have) * 10f); }
                if (_ghost != null) _ghost.Tint(Kit.A(Kit.Cream, 0.16f * (1f - Mathf.Clamp01(have))));
                Rect.localScale = Vector3.one * (1f + (_pop.Step(1f, 3f, 0.4f, dt) - 1f) * 0.35f);
            }
        }

        sealed class Hands
        {
            /// Seconds the hands stay up after anything changes. After that the captain's own arms say it.
            const float Linger = 3.2f, Resting = 0.38f;
            readonly CanvasGroup _group; float _quiet = 99f, _alpha; int _stamp;
            readonly Text _name; readonly List<ItemDef> _had = new List<ItemDef>(5); float _named;
            readonly SlotView _left, _right, _both; readonly SlotView[] _pockets = new SlotView[3]; float _two;
            readonly List<ItemDef> _hand = new List<ItemDef>(2), _pocket = new List<ItemDef>(3);

            public Hands(Transform root)
            {
                var box = Kit.Fill("Hands", root); _group = Kit.Group(box, 0f); root = box;
                float step = Layout.HandSlot + Layout.HandGap, y = Layout.Edge + Layout.HandSlot * 0.5f, x = Layout.Edge + Layout.HandSlot * 0.5f;
                _name = Kit.Words("", root, Kit.Display, Layout.NameText, Kit.Cream, TextAnchor.MiddleLeft, Vector2.zero, new Vector2(0f, 0.5f), new Vector2(Layout.Edge + Layout.HandSlot * 2f + Layout.HandGap + 20f, y)); _name.enabled = false;
                _left = Disc(root, "Left hand", new Vector2(x, y), Layout.HandSlot, Layout.HandIcon, "hand_l");
                _right = Disc(root, "Right hand", new Vector2(x + step, y), Layout.HandSlot, Layout.HandIcon, "hand_r");
                _both = Disc(root, "Both hands", new Vector2(x + step * 0.5f, y + (Layout.BigSlot - Layout.HandSlot) * 0.5f), Layout.BigSlot, Layout.BigIcon, null);
                for (int i = 0; i < 3; i++)
                {
                    var rt = Kit.Box("Pocket", root, Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(Layout.Edge + Layout.PocketsX + Layout.PocketSlot * 0.5f + i * (Layout.PocketSlot + Layout.PocketGap), Layout.Edge + Layout.PocketsY + Layout.PocketSlot * 0.5f), new Vector2(Layout.PocketSlot, Layout.PocketSlot));
                    var size = new Vector2(Layout.PocketSlot, Layout.PocketSlot);
                    Kit.Pic("pocket_back", rt, Vector2.zero, size);
                    var icon = Kit.Pic("item_limes", rt, Vector2.zero, new Vector2(Layout.PocketIcon, Layout.PocketIcon));
                    Kit.Pic("pocket_front", rt, Vector2.zero, size);
                    _pockets[i] = new SlotView(rt, icon, null, Layout.PocketRise);
                }
            }

            /// Its name, for a moment, when something new is picked up. What it is good for is theirs to find out.
            void Name(IReadOnlyList<ItemDef> held, float dt)
            {
                ItemDef fresh = null; int n = held?.Count ?? 0;
                for (int i = 0; i < n; i++) if (held[i] != null && !_had.Contains(held[i])) fresh = held[i];
                if (n != _had.Count || fresh != null) { _had.Clear(); for (int i = 0; i < n; i++) _had.Add(held[i]); }
                if (fresh != null) { _name.text = fresh.Name; _named = 2.2f; } else if (n == 0) _named = Mathf.Min(_named, 0.2f);
                _named -= dt;
                _name.Tint(Kit.A(Kit.Cream, Mathf.Clamp01(_named * 4f)));
                bool on = _named > 0f; if (_name.enabled != on) _name.enabled = on;
            }

            static SlotView Disc(Transform root, string name, Vector2 pos, float size, float icon, string ghost)
            {
                var rt = Kit.Box(name, root, Vector2.zero, new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
                Kit.Pic("slot", rt, Vector2.zero, new Vector2(size, size));
                var g = ghost == null ? null : Kit.Pic(ghost, rt, Vector2.zero, new Vector2(size, size) * 0.6f, Color.clear);
                return new SlotView(rt, Kit.Pic("item_rope", rt, Vector2.zero, new Vector2(icon, icon)), g, 0f);
            }

            public void Clear() { _left.Set(null); _right.Set(null); _both.Set(null); foreach (var p in _pockets) p.Set(null); _quiet = 99f; _stamp = 0; _had.Clear(); _named = 0f; _name.enabled = false; }

            public void Tick(float dt)
            {
                _hand.Clear(); _pocket.Clear(); ItemDef two = null;
                var held = Links.Player?.Held;
                if (held != null)
                    for (int i = 0; i < held.Count; i++)
                    {
                        var d = held[i];
                        if (d == null) continue;
                        if (d.Hands == 0) _pocket.Add(d); else if (d.Hands == 2) two = d; else _hand.Add(d);
                    }
                int stamp = 17; for (int i = 0; held != null && i < held.Count; i++) stamp = stamp * 31 + (held[i] == null ? 0 : held[i].Id.GetHashCode());
                if (held == null || held.Count == 0) stamp = 0;
                if (stamp != _stamp) { _stamp = stamp; _quiet = 0f; } else _quiet += dt;
                float want = _quiet < Linger ? 1f : stamp == 0 ? 0f : Resting;
                _alpha = Mathf.MoveTowards(_alpha, want, dt * (want > _alpha ? 8f : 1.4f));
                _group.Show(Ease.InOut(_alpha));
                Name(held, dt);
                _both.Set(two);
                Assign(_left, _right, _hand);
                for (int i = 0; i < 3; i++) _pockets[i].Set(i < _pocket.Count ? _pocket[i] : null);

                _two = Mathf.MoveTowards(_two, two != null ? 1f : 0f, dt * 6f);
                float k = Ease.InOut(_two);
                _both.Group.Show(k); _left.Group.Show(1f - k); _right.Group.Show(1f - k);
                _left.Tick(dt); _right.Tick(dt); _both.Tick(dt);
                if (k > 0f && k < 1f) _both.Rect.localScale *= Mathf.Lerp(0.8f, 1f, k);
                foreach (var p in _pockets) p.Tick(dt);
            }

            /// Keep a thing in the hand it was first shown in, so nothing hops across when the other is thrown.
            static void Assign(SlotView l, SlotView r, List<ItemDef> hand)
            {
                ItemDef a = null, b = null;
                foreach (var d in hand)
                {
                    if (b == null && r.Shown == d && (l.Shown != d || a != null)) b = d;
                    else if (a == null) a = d; else if (b == null) b = d;
                }
                if (hand.Count == 1 && a == null && b == null) a = hand[0];
                l.Set(a); r.Set(b);
            }
        }

        // ------------------------------------------------------------------ what is safely on the raft

        sealed class Tally
        {
            sealed class Flyer { public Image Img; public Vector2 From; public float T; public bool On; }

            readonly UiRoot _ui; readonly RectTransform _rt; readonly DigitsView _digits; readonly Image _glow; readonly List<Flyer> _fly = new List<Flyer>();
            IRaft _raft; int _count; Spring _pop, _slide = new Spring(1f), _shake; float _flash, _since = 99f;

            public Tally(UiRoot ui, Transform root)
            {
                _ui = ui; float b = Layout.TallyBadge;
                _rt = Kit.Box("Tally", root, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(-Layout.Edge - b * 0.5f, -Layout.Edge - b * 0.5f), new Vector2(b, b));
                _glow = Kit.Pic("soft", _rt, Vector2.zero, new Vector2(b, b) * 2.2f, Color.clear);
                Kit.Pic("raft", _rt, Vector2.zero, new Vector2(b, b));
                _digits = new DigitsView(_rt, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-2f, 0f), Layout.TallyDigitWidth, Layout.TallyDigitHeight, Layout.TallyDigitStep);
            }

            public void Dispose() => Listen(null);

            void Listen(IRaft r)
            {
                if (ReferenceEquals(r, _raft)) return;
                if (_raft != null) { _raft.Landed -= OnLanded; _raft.Lost -= OnLost; }
                _raft = r;
                if (_raft != null) { _raft.Landed += OnLanded; _raft.Lost += OnLost; }
            }

            public void Clear() { foreach (var f in _fly) { f.On = false; f.Img.enabled = false; } _count = 0; _slide.Snap(1f); _since = 99f; _flash = 0f; }

            void OnLanded(ItemDef d)
            {
                if (d == null || Run.State == RunState.Sea) return; // nobody is counting out there, and the tally isn't showing
                var f = _fly.Find(x => !x.On);
                if (f == null) { f = new Flyer { Img = Kit.Pic("item_rope", _ui.Canvas, Vector2.zero, new Vector2(84f, 84f)) }; _fly.Add(f); }
                f.Img.sprite = Kit.Sprite("item_" + d.Id); f.Img.enabled = true; f.On = true; f.T = 0f;
                f.From = Vector2.zero;
                if (_raft?.Transform != null && _ui.Project(_raft.Transform.position + ShipMotion.WorldUp * 1.2f, out var p))
                {
                    var half = _ui.Canvas.rect.size * 0.5f; f.From = new Vector2(Mathf.Clamp(p.x, -half.x + 90f, half.x - 90f), Mathf.Clamp(p.y, -half.y + 90f, half.y - 90f));
                }
            }

            void OnLost(ItemDef d) { if (Run.State == RunState.Sea) return; _shake.Velocity += 12f; _flash = 1f; }

            public void Tick(float dt)
            {
                Listen(Links.Raft);
                int waiting = 0;
                var target = (Vector2)_ui.Canvas.InverseTransformPoint(_rt.position);
                foreach (var f in _fly)
                {
                    if (!f.On) continue;
                    f.T += dt / 0.85f; waiting++;
                    // Pop up over the raft, hang for a beat, then dive into the badge.
                    float up = Ease.Pop(f.T / 0.35f), go = Mathf.Clamp01((f.T - 0.45f) / 0.55f); go = go * go * (2.2f - 1.2f * go);
                    var p = Vector2.Lerp(f.From + new Vector2(0f, 40f * up), target, go); p.y += Mathf.Sin(go * Mathf.PI) * 46f;
                    f.Img.rectTransform.anchoredPosition = p;
                    f.Img.rectTransform.localScale = Vector3.one * (up * Mathf.Lerp(1.15f, 0.5f, go));
                    if (f.T >= 1f) { f.On = false; f.Img.enabled = false; waiting--; _pop.Velocity += 6f; _flash = 0f; }
                }
                int cargo = _raft?.Cargo?.Count ?? 0;
                _count = Mathf.Max(0, cargo - waiting);
                _since = waiting > 0 || _flash > 0f ? 0f : _since + dt;
                bool any = _since < 2.6f; // speaks up when something lands or goes overboard, then leaves
                float s = _slide.Step(any ? 0f : 1f, 1.7f, 0.7f, dt);
                _digits.Set(_count);
                _flash = Mathf.MoveTowards(_flash, 0f, dt * 1.6f);
                float shake = _shake.Step(0f, 5f, 0.18f, dt), pop = _pop.Step(0f, 3f, 0.38f, dt);
                _rt.anchoredPosition = new Vector2(-Layout.Edge - Layout.TallyBadge * 0.5f + s * 240f + shake * 10f, -Layout.Edge - Layout.TallyBadge * 0.5f);
                _rt.localScale = Vector3.one * (1f + pop * 0.5f);
                _digits.Tint(Color.Lerp(Color.white, Kit.Red, _flash));
                _glow.Tint(Kit.A(Kit.Amber, Mathf.Clamp01(Mathf.Abs(pop) * 2.4f)));
            }
        }
    }
}
