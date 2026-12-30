using Ahoy.AtSea;
using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// The pole in the hands, the line, the float and the fish, made in code until there are models. The body's own clips move the
    /// arms if it has them, and the pole hangs on its carry bone; otherwise the arms are moved here. How the fight goes can be
    /// read off the pole and the line alone. Call after the body, the lean and whatever else moves the arms, every frame.
    /// </summary>
    public sealed class FishShow
    {
        public struct State
        {
            internal Captain.RodState Rod; public float Time, Drawn, Since, Tension, Danger; public Vector3 Float; public bool Afloat, Looked, Running, Pulls; public FishPhase Phase; public FishKind Kind; public int Side;
        }

        /// A thing in the hand that is drawn here for as long as the pole is out: the pole itself, and the fish while it is held up.
        internal static void Veil(ItemObject it, Captain.RodState rod)
        {
            if (it == null || it.transform.childCount == 0 || it.Def.Id != "pole" && !ItemCatalog.IsFish(it.Def.Id)) return;
            var look = it.transform.GetChild(0).gameObject; bool on = rod == Captain.RodState.Away || it.Def.Id != "pole" && rod != Captain.RodState.Show; if (look.activeSelf != on) look.SetActive(on);
        }

        /// The hand opens this long after the button does: the clip starts that much before its own moment.
        internal const float Lead = 0.2f; const float LetGo = 0.4f, DrawLasts = 0.8f, CastLasts = 1.2f, StrikeLasts = 14f / 30f, Closes = 0.4f, Lowers = 1.6f, HandsOn = 0.2f;

        /// Which clip, and how far into it. cast: seconds since the button was let go to cast.
        internal static FishClip Clip(in State s, float cast, out float time)
        {
            switch (s.Rod)
            {
                case Captain.RodState.Draw: if (s.Time < DrawLasts) { time = s.Time; return FishClip.Draw; } time = s.Time - DrawLasts; return FishClip.Hold;
                case Captain.RodState.Show: time = s.Time; return s.Kind == FishKind.Tunny ? FishClip.ShowBig : FishClip.Show;
                case Captain.RodState.Away: time = 0f; return FishClip.None;
            }
            if (s.Rod == Captain.RodState.Line && s.Phase == FishPhase.Fight) { if (s.Since < StrikeLasts) { time = s.Since; return FishClip.Strike; } time = s.Since - StrikeLasts; return FishClip.Pull; }
            time = cast + LetGo - Lead; if (time < CastLasts) return FishClip.Cast; time -= CastLasts; return FishClip.Wait;
        }

        /// The pole turns no faster than this, in degrees a second.
        const float Whip = 850f; const float Long = 2.3f, Butt = 0.28f, Apart = 0.2f; const int RodPoints = 9, LinePoints = 12;
        static readonly Color Wood = new Color(0.45f, 0.31f, 0.18f), Thread = new Color(0.86f, 0.84f, 0.76f), Cork = new Color(0.78f, 0.25f, 0.16f), Silver = new Color(0.62f, 0.68f, 0.72f), Red = new Color(0.72f, 0.3f, 0.24f), Dark = new Color(0.16f, 0.22f, 0.3f);
        readonly Transform _pivot, _all; readonly EatPose.Arm _right, _left; readonly LineRenderer _pole, _string; readonly GameObject _cork; readonly GameObject[] _fish = new GameObject[4];
        float _in, _up = 40f, _side, _bend, _clock, _shows, _back; Vector3 _shape; float _shapeYaw;
        /// For whoever checks it: where the hands should be, the tip, and whether there is a fish to be seen.
        internal Vector3 GripRight, GripLeft, Tip; internal bool Out, FishSeen;
        readonly ICaptainBody _body; readonly IAngler _angler; readonly Quaternion _restCarry; float _cast, _pulls, _onBone;
        /// The body does it with clips of its own.
        internal bool ByClip => _angler != null && _angler.Fishes && _body.Carry != null && _body.HandL != null && _body.HandR != null;

        public FishShow(Transform pivot, ICaptainBody body, Quaternion restCarry)
        {
            _pivot = pivot; _body = body; _angler = body as IAngler; _restCarry = restCarry; _right = EatPose.Find(body.HandR); _left = EatPose.Find(body.HandL); _all = new GameObject("fishing").transform;
            _pole = Line("pole", Wood, 0.034f, 0.009f, RodPoints); _string = Line("line", Thread, 0.006f, 0.006f, LinePoints);
            _cork = Art.Spawn("fish_float", _all, new Vector3(0.09f, 0.12f, 0.09f), Cork); _all.gameObject.SetActive(false);
        }

        LineRenderer Line(string name, Color c, float thick, float thin, int points)
        {
            var g = new GameObject(name); g.transform.SetParent(_all, false); var l = g.AddComponent<LineRenderer>(); l.useWorldSpace = true; l.sharedMaterial = Art.Paint(c); l.positionCount = points; l.startWidth = thick; l.endWidth = thin; return l;
        }

        public void Dispose() { if (_all != null) Object.Destroy(_all.gameObject); }

        GameObject Fish(FishKind k)
        {
            int i = (int)k; if (_fish[i] != null) return _fish[i];
            var g = k == FishKind.Tunny ? Art.Spawn("fish_tunny", _all, new Vector3(0.3f, 0.42f, 1.3f), Dark) : k == FishKind.Snapper ? Art.Spawn("fish_snapper", _all, new Vector3(0.12f, 0.24f, 0.5f), Red) : Art.Spawn("fish_silver", _all, new Vector3(0.06f, 0.11f, 0.3f), Silver);
            return _fish[i] = g;
        }

        internal void Tick(in State s, float dt)
        {
            bool on = s.Rod != Captain.RodState.Away; _in = Mathf.MoveTowards(_in, on ? 1f : 0f, dt * (on ? 8f : 5f)); FishSeen = false; Out = _in > 0f; _clock += dt;
            if (_all.gameObject.activeSelf != Out) { _all.gameObject.SetActive(Out); if (Out) { _up = 40f; _side = _bend = _shows = _back = 0f; _shape = s.Float; } }
            bool clip = ByClip; _cast = s.Rod == Captain.RodState.Draw || !on ? 0f : _cast + dt; if (s.Rod == Captain.RodState.Flying) _cast = s.Time; _pulls = Mathf.MoveTowards(_pulls, s.Pulls ? 1f : 0f, dt * 6f);
            if (clip) { var c = Clip(s, _cast, out float time); _angler.Fish(c, time, _pulls); }
            if (!Out) return;

            // How steep the pole stands, and how hard it bends.
            bool fight = s.Phase == FishPhase.Fight && s.Rod == Captain.RodState.Line; float up = 32f, quick = 7f, bend = 0.03f, side = 0f;
            if (s.Rod == Captain.RodState.Draw) { up = Mathf.Lerp(60f, 128f, s.Drawn); quick = 9f; } else if (s.Rod == Captain.RodState.Flying) { up = 18f; quick = 26f; bend = 0.12f * Mathf.Exp(-6f * s.Time); }
            else if (s.Rod == Captain.RodState.Show) up = 72f;
            else if (fight) { up = s.Pulls ? 62f : 40f; bend = 0.04f + 0.42f * s.Tension; side = s.Running ? s.Side * -14f : 0f; }
            else if (s.Phase == FishPhase.Bite) { up = 26f; bend = 0.12f; }
            float k = 1f - Mathf.Exp(-quick * dt); _up = Mathf.MoveTowards(_up, Mathf.Lerp(_up, up, k), Whip * dt); _side = Mathf.Lerp(_side, side, 1f - Mathf.Exp(-4f * dt)); _bend = Mathf.Lerp(_bend, bend, 1f - Mathf.Exp(-12f * dt));

            float shake = fight ? s.Danger * 1.6f : 0f; var way = _pivot.rotation * Quaternion.Euler(-_up + shake * Mathf.Sin(_clock * 71f), _side + shake * Mathf.Sin(_clock * 53f), 0f) * Vector3.forward;
            _back = Mathf.MoveTowards(_back, s.Rod == Captain.RodState.Draw ? 1f : 0f, dt * 5f); var hold = _pivot.TransformPoint(new Vector3(0.03f, 0.74f + 0.04f * _back, 0.25f - 0.06f * _back)); GripLeft = hold - way * (Apart * 0.5f); GripRight = hold + way * (Apart * 0.5f);
            bool show = s.Rod == Captain.RodState.Show; _shows = Mathf.MoveTowards(_shows, show ? 1f : 0f, dt * 4f); if (_shows > 0f) { float m = Mathf.SmoothStep(0f, 1f, _shows); GripRight = Vector3.Lerp(GripRight, _pivot.TransformPoint(new Vector3(0.17f, 0.72f, 0.2f)), m); hold = Vector3.Lerp(hold, GripRight, m); GripLeft = Vector3.Lerp(GripLeft, _pivot.TransformPoint(new Vector3(-0.1f, 0.92f, 0.34f)), m); }
            bool big = show && s.Kind == FishKind.Tunny, held = show; if (clip) OnBone(s, show, shake, ref way, ref hold); else { Reach(_right, GripRight, 1f); Reach(_left, GripLeft, -1f); }
            if (_pole.gameObject.activeSelf == (clip && big)) { _pole.gameObject.SetActive(!(clip && big)); _string.gameObject.SetActive(!(clip && big)); }

            var butt = hold - way * Butt; float grown = Mathf.SmoothStep(0f, 1f, _in) * Long; bool leads = s.Rod == Captain.RodState.Flying && s.Time < Lead; var straight = butt + way * grown; var to = s.Float - straight; float pulls = Mathf.Clamp01(to.magnitude / 3f - 0.2f) * _bend; to = to.sqrMagnitude > 1e-4f ? to.normalized : Vector3.down;
            for (int i = 0; i < RodPoints; i++) { float t = i / (RodPoints - 1f); Tip = butt + way * (grown * t) + (to - way * Vector3.Dot(to, way)) * (grown * pulls * t * t * t); _pole.SetPosition(i, Tip); }

            // The float, and what is under it.
            bool out_ = s.Rod == Captain.RodState.Flying && !leads || s.Rod == Captain.RodState.Line; var end = out_ ? s.Float : Tip + Vector3.down * 0.45f; float dip = 0f;
            if (s.Rod == Captain.RodState.Line && s.Afloat)
            {
                dip = 0.02f * Mathf.Sin(_clock * 2.1f); if (s.Phase == FishPhase.Nibble) dip -= 0.055f * Mathf.Max(0f, Mathf.Sin(s.Since * 11.4f)); else if (s.Phase == FishPhase.Bite || fight) dip = -0.3f;
                end += Vector3.up * dip;
            }
            if (_cork.activeSelf == show) _cork.SetActive(!show); _cork.transform.position = end;

            // Swung in on the line, and into the hand as it closes.
            float caught = clip ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Closes - 0.25f, Closes, s.Time)) : 1f; var palm = clip ? _body.HandL.position : GripLeft; if (held && clip && !big) end = Vector3.Lerp(end, palm, caught); _mouth = clip ? end : palm;

            // Slack hangs, tight is straight and trembles.
            float slack = fight ? Mathf.Clamp01(1f - s.Tension / 0.35f) : s.Rod == Captain.RodState.Line ? 0.55f : 0.15f, reach = (end - Tip).magnitude, low = ShipMotion.SeaLevel - 0.02f;
            for (int i = 0; i < LinePoints; i++)
            {
                float t = i / (LinePoints - 1f), hang = 4f * t * (1f - t); var p = Vector3.Lerp(Tip, end, t); p.y -= hang * slack * reach * 0.16f; if (fight) p += _pivot.right * (hang * s.Danger * 0.025f * Mathf.Sin(_clock * 90f + i)); if (out_ && s.Afloat) p.y = Mathf.Max(p.y, Mathf.Min(low, end.y)); _string.SetPosition(i, p);
            }
            ShowFish(s, fight, show, end, dt);
        }

        Vector3 _mouth;

        /// Where the clip has put it: butt a little below the right hand, which is at the carry bone. Until both hands are on it, and after, it is only in the right one.
        void OnBone(in State s, bool show, float shake, ref Vector3 way, ref Vector3 hold)
        {
            bool whole = s.Rod == Captain.RodState.Draw ? s.Time >= HandsOn : !show || s.Time < Lowers; _onBone = Mathf.MoveTowards(_onBone, whole ? 1f : 0f, _lastClock > 0f ? (_clock - _lastClock) * 6f : 0f); _lastClock = _clock; if (s.Rod == Captain.RodState.Away) _onBone = Mathf.Min(_onBone, _in);
            _pivot.rotation *= Quaternion.Euler(0f, _side * _in, _side * -0.4f * _in); // into the fight with the whole body, the pole with it
            var carry = _body.Carry; var along = carry.rotation * _restCarry * Quaternion.Euler(shake * Mathf.Sin(_clock * 71f), shake * Mathf.Sin(_clock * 53f), 0f) * Vector3.forward; var loose = _pivot.rotation * Quaternion.Euler(-40f, 0f, 0f) * Vector3.forward;
            way = Vector3.Slerp(loose, along, _onBone); GripRight = Vector3.Lerp(_body.HandR.position, carry.position, _onBone); GripLeft = _body.HandL.position; hold = GripRight + way * (Butt - ButtBelow);
        }
        const float ButtBelow = 0.27f; float _lastClock;

        void Reach(in EatPose.Arm a, Vector3 to, float side)
        {
            if (!a.Whole) return; EatPose.Bend(a, Vector3.Lerp(a.Hand.position, to, Mathf.SmoothStep(0f, 1f, _in)), _pivot.right * (0.7f * side) - _pivot.up * 0.6f - _pivot.forward * 0.2f);
        }

        /// A shape that comes to look, circles, bites, pulls, and at last is held up.
        void ShowFish(in State s, bool fight, bool show, Vector3 end, float dt)
        {
            bool near = s.Rod == Captain.RodState.Line && s.Afloat && (s.Looked || s.Phase == FishPhase.Nibble || s.Phase == FishPhase.Bite || fight); FishSeen = s.Kind != FishKind.None && (near || show);
            for (int i = 1; i < _fish.Length; i++) if (_fish[i] != null && _fish[i].activeSelf != (FishSeen && i == (int)s.Kind)) _fish[i].SetActive(FishSeen && i == (int)s.Kind);
            if (!FishSeen) { _shape = end + _pivot.forward * 3f; return; }
            var t = Fish(s.Kind).transform; if (show && s.Kind == FishKind.Tunny && ByClip) { t.SetPositionAndRotation(_body.Carry.position, _body.Carry.rotation * _restCarry * CarryPose.Across); return; }
            if (show) { t.SetPositionAndRotation(_mouth + Vector3.down * (s.Kind == FishKind.Snapper ? 0.22f : 0.14f), _pivot.rotation * Quaternion.Euler(-90f + 9f * Mathf.Sin(_clock * 17f) * Mathf.Exp(-1.2f * s.Time), 0f, 0f)); return; }
            Vector3 want; if (fight || s.Phase == FishPhase.Bite) want = end + Vector3.down * 0.3f; else { float a = _clock * 1.1f, r = s.Phase == FishPhase.Nibble ? 0.3f : 0.8f; want = end + new Vector3(Mathf.Cos(a) * r, -0.35f, Mathf.Sin(a) * r); }
            var was = _shape; _shape = Vector3.Lerp(_shape, want, 1f - Mathf.Exp(-(fight ? 10f : 2.5f) * dt)); var go = _shape - was; go.y = 0f;
            if (fight) go = _pivot.right * s.Side * (s.Running ? 1f : 0.2f) + _pivot.forward; if (go.sqrMagnitude > 1e-7f) _shapeYaw = Mathf.LerpAngle(_shapeYaw, Mathf.Atan2(go.x, go.z) * Mathf.Rad2Deg, 1f - Mathf.Exp(-6f * dt));
            t.SetPositionAndRotation(_shape, Quaternion.Euler(0f, _shapeYaw + 14f * Mathf.Sin(_clock * (fight ? 22f : 9f)), 0f));
        }
    }
}
