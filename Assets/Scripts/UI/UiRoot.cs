using Ahoy.Net;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ahoy.UI
{
    /// <summary>
    /// Entry point of the UI. Makes one overlay canvas that lives for the whole session and ticks each screen in order,
    /// after everything else has moved, so labels pinned to the world never lag behind it.
    /// </summary>
    [DefaultExecutionOrder(5000)]
    public sealed class UiRoot : MonoBehaviour
    {
        public static UiRoot Instance { get; private set; }

        public RectTransform Canvas { get; private set; }
        /// The canvas, trimmed on very wide screens. Corner-anchored HUD goes in here.
        public RectTransform Safe { get; private set; }

        StageCamera _stage;
        TitleScreen _title; Hud _hud; PromptView _prompt; NeedSigns _needs; RaftMarker _marker; Hints _hints; Subtitles _subs; HaulScreen _haul; PauseMenu _pause; Curtain _curtain; FriendSigns _friend; EmoteWheel _emotes; ScopeView _scope; UsePrompt _use; BookView _bookView; CargoFan _cargo;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            var go = new GameObject("Ahoy UI");
            DontDestroyOnLoad(go);
            go.AddComponent<UiRoot>();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => Instance = null;

        void Awake()
        {
            Instance = this;
            var cgo = new GameObject("Canvas", typeof(RectTransform)) { layer = 5 };
            cgo.transform.SetParent(transform, false);
            var canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100; canvas.pixelPerfect = false;
            var scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(Layout.RefWidth, Layout.RefHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; // the design always fits; extra space goes to the sides or the top
            Canvas = (RectTransform)cgo.transform;
            Safe = Kit.Fill("Safe", Canvas);

            _stage = new StageCamera(transform);
            _scope = new ScopeView(this); // under everything else
            _hud = new Hud(this); _use = new UsePrompt(this);
            _marker = new RaftMarker(this);
            _prompt = new PromptView(this);
            _hints = new Hints(this);
            _friend = new FriendSigns(this, _prompt);
            _needs = new NeedSigns(this);
            _emotes = new EmoteWheel(this); _cargo = new CargoFan(this); _bookView = new BookView(this);
            _title = new TitleScreen(this);
            _curtain = new Curtain(this);
            _haul = new HaulScreen(this, _stage);
            _subs = new Subtitles(this);
            _pause = new PauseMenu(this);

            Run.StateChanged += OnState;
            Run.Restarting += OnRestarting;
            InputSystem.onDeviceChange += OnDevice;
            OnState(Run.State);
        }

        void OnDestroy()
        {
            Run.StateChanged -= OnState;
            Run.Restarting -= OnRestarting;
            InputSystem.onDeviceChange -= OnDevice;
            _subs?.Dispose(); _hud?.Dispose(); _scope?.Dispose(); _bookView?.Dispose();
            if (Instance == this) Instance = null;
        }

        void OnState(RunState s)
        {
            _title.OnState(s); _hud.OnState(s); _curtain.OnState(s); _haul.OnState(s);
            _stage.OnState(s);
        }

        void OnRestarting()
        {
            _hud.OnRestarting(); _haul.OnRestarting(); _subs.Clear();
        }

        void OnDevice(InputDevice d, InputDeviceChange change)
        {
            // Losing the controller mid-run should not cost the run.
            if (d is Gamepad && Controls.UsingGamepad && (change == InputDeviceChange.Disconnected || change == InputDeviceChange.Removed) && Playing) _pause.Open();
        }

        void OnApplicationFocus(bool focused)
        {
#if !UNITY_EDITOR
            if (!focused && Playing && !Duo.Live) _pause.Open(); // with a friend aboard it would only get in the way
#endif
        }

        static bool Playing => Run.State == RunState.Sea || Run.State == RunState.Prelude || Run.State == RunState.Scramble || Run.State == RunState.Leap;

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            FitSafe();
            bool menuTook = _pause.Tick(dt);
            float game = Run.Paused ? 0f : dt;
            _stage.Tick(game);
            _title.Tick(dt, !menuTook && !_pause.IsOpen, _pause);
            _scope.Tick(); _hud.Tick(game); _use.Tick(game);
            _marker.Tick(game);
            _prompt.Tick(game);
            _hints.Tick(game);
            _friend.Tick(dt);
            _needs.Tick(game);
            _emotes.Tick(dt); _cargo.Tick(dt); _bookView.Tick(game);
            _haul.Tick(game, !menuTook && !_pause.IsOpen);
            _curtain.Tick(game); // after the haul screen: going again cuts camera this frame, and the dip has to cover it
            _subs.Tick(game);
        }

        void FitSafe()
        {
            var size = Canvas.rect.size;
            float inset = Mathf.Max(0f, (size.x - size.y * Layout.MaxAspect) * 0.5f);
            if (Mathf.Abs(Safe.offsetMin.x - inset) > 0.5f) { Safe.offsetMin = new Vector2(inset, 0f); Safe.offsetMax = new Vector2(-inset, 0f); }
        }

        /// Where a ship-space point is on the canvas, measured from its centre. False if it is behind the camera.
        public bool Project(Vector3 point, out Vector2 pos)
        {
            pos = Vector2.zero;
            var cam = _stage.Active ? _stage.Camera : Links.Camera;
            if (cam == null) return false;
            var v = cam.WorldToViewportPoint(point);
            var size = Canvas.rect.size;
            pos = new Vector2((v.x - 0.5f) * size.x, (v.y - 0.5f) * size.y);
            return v.z > 0.05f;
        }
    }

    /// <summary>Full-screen moments: letterbox for the prelude, a rising sea when the captain drowns, a quick dip between scenes.</summary>
    public sealed class Curtain
    {
        readonly RectTransform _top, _bottom, _sea; readonly Image _dark; readonly RectTransform[] _waves = new RectTransform[4];
        readonly UiRoot _ui;
        Spring _bars, _level = new Spring(0f);
        float _dip, _scroll; RunState _last = RunState.Title;

        public Curtain(UiRoot ui)
        {
            _ui = ui;
            _dark = Kit.Fill("Dip", ui.Canvas).gameObject.AddComponent<Image>(); _dark.color = Color.clear; _dark.raycastTarget = false;
            _top = Bar(1f); _bottom = Bar(0f);
            _sea = Kit.Box("Rising sea", ui.Canvas, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(100f, 1400f));
            var body = Kit.Box("body", _sea, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -478f), new Vector2(6000f, 1400f)).gameObject.AddComponent<Image>();
            body.color = Kit.Hex("0f6a83"); body.raycastTarget = false;
            for (int i = 0; i < _waves.Length; i++) _waves[i] = Kit.Pic("watch_water", _sea, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1537f, 480f)).rectTransform;
            _sea.gameObject.SetActive(false);
        }

        RectTransform Bar(float y)
        {
            var rt = Kit.Box("Bar", _ui.Canvas, new Vector2(0f, y), new Vector2(0.5f, y), Vector2.zero, new Vector2(0f, 100f));
            rt.anchorMax = new Vector2(1f, y);
            var img = rt.gameObject.AddComponent<Image>(); img.color = Kit.Hex("0c0a12"); img.raycastTarget = false;
            return rt;
        }

        public void OnState(RunState s)
        {
            // A cut to another camera: hide it behind a short dip.
            if (s == RunState.Haul || s == RunState.Title || (_last == RunState.Title && s == RunState.Prelude) || (_last == RunState.Haul && s != RunState.Haul) || _last == RunState.Sea) _dip = 1f;
            if (s == RunState.Sea) _dip = 1.7f; // a longer way: the sky is painted afresh and the island begun behind it
            _last = s;
        }

        public void Tick(float dt)
        {
            bool cine = Run.State == RunState.Prelude && !Practice.Active && Run.Elapsed < -0.6f;
            _bars.Step(cine ? 1f : 0f, 1.6f, 1f, dt);
            float h = 92f * Mathf.Clamp01(_bars.Value);
            _top.anchoredPosition = new Vector2(0f, 100f - h); _bottom.anchoredPosition = new Vector2(0f, h - 100f);

            if (Duo.SailCalled && AtSea.OpenSea.Enabled && Run.State == RunState.Prelude) _dip = 1.2f; // called straight out to sea: nothing to see until it's there
            _dip = Mathf.MoveTowards(_dip, 0f, dt * 2.6f);
            _dark.Tint(new Color(0.03f, 0.025f, 0.05f, Ease.InOut(Mathf.Max(_dip, AtSea.LegSea.Current != null ? AtSea.LegSea.Current.Dark : 0f))));

            bool drowned = Run.State == RunState.Drowned && !Duo.Watching; // it falls again to show how the friend is getting on
            _level.Step(drowned ? 1.12f : -0.1f, drowned ? 0.45f : 0.9f, 1f, dt);
            bool on = _level.Value > -0.05f;
            if (_sea.gameObject.activeSelf != on) _sea.gameObject.SetActive(on);
            if (!on) return;
            _scroll = Mathf.Repeat(_scroll + dt * 210f, 1536f);
            _sea.anchoredPosition = new Vector2(0f, _level.Value * (_ui.Canvas.rect.height + 90f));
            for (int i = 0; i < _waves.Length; i++) _waves[i].anchoredPosition = new Vector2((i - 1.5f) * 1536f + _scroll - 768f, 0f);
        }
    }
}
