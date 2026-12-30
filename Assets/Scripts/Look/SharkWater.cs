using Ahoy.AtSea;
using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// What the shark does to the sea: the long dark shape under it, the water it pushes up in the rush, the wake of its fin, and the
    /// smooth patch it leaves where it goes down. Whoever shows the shark calls Show once a frame; everything else follows from its phase.
    /// </summary>
    public static class SharkWater
    {
        /// Metres from the raft where the shape begins to be lost, and where it is.
        const float LostFrom = 20f, LostAt = 31f;
        static readonly int At = Shader.PropertyToID("_AhoyShark"), Go = Shader.PropertyToID("_AhoySharkGo"), Do = Shader.PropertyToID("_AhoySharkDo"),
            Slick = Shader.PropertyToID("_AhoySlick"), Dark = Shader.PropertyToID("_AhoySlickDark");

        static bool _shown, _idle; static SharkPhase _phase; static Vector2 _at, _dir = Vector2.up;
        static float _deep, _there, _bend, _tail, _hump, _wake, _shape, _boil, _before, _far, _up, _run, _fall, _fallSize; static byte _wounds; static bool _low, _snapped; static Vector3 _body;
        static Vector2 _calmAt; static float _calmAge = 99f, _calmLasts = 1f, _calmTo, _cloud;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => Forget();

        /// at: the middle of its body in ship space, as the raft's place is. heading in degrees. deep: metres from the surface down to its back.
        /// time: the voyage's clock, the one BiteAt is told in.
        public static void Show(in SharkState s, float time, Vector3 at, float heading, float deep)
        {
            var p = ShipMotion.ShipToWorld(at); var to = new Vector2(p.x, p.z); float a = heading * Mathf.Deg2Rad; var dir = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
            float moved = (to - _at).magnitude;
            _body = at;
            if (_there <= 0f) _bend = _hump = _wake = _shape = 0f;     // here for the first time
            else if (moved > 1e-3f) _bend = Mathf.Lerp(_bend, Mathf.Clamp(Mathf.DeltaAngle(Mathf.Atan2(_dir.x, _dir.y) * Mathf.Rad2Deg, heading) * Mathf.Deg2Rad / moved, -0.35f, 0.35f), 1f - Mathf.Exp(-Time.deltaTime * 3f));
            if (s.Phase != _phase) { Turned(_phase, s.Phase, to); Thrown(_phase, s); _phase = s.Phase; }
            _wounds = s.Wounds;
            _at = to; _dir = dir; _deep = deep; _far = Raft.Current == null ? 0f : Flat(at - Raft.Current.transform.position); _before = s.BiteAt - time; _low = s.Low; _shown = true; _idle = false;
        }

        /// Hit while it was up: the sea leaps where it leaves the boards, and again where it falls back in.
        static void Thrown(SharkPhase from, in SharkState s)
        {
            if (from != SharkPhase.Rush && from != SharkPhase.Hold || s.Phase == SharkPhase.Rush || s.Phase == SharkPhase.Hold || _up < 0.25f) return;
            bool wound = s.Wounds > _wounds; Fx.Heave(Side(0.4f), wound ? 1.1f : 0.6f, Ahead * -1.2f); _fall = 0.45f; _fallSize = wound ? 3f : 1.8f;
        }

        /// The place where its body goes into the sea, in ship space; so many metres further towards its nose.
        static Vector3 Side(float ahead) => ShipMotion.SeaPoint(_body + Ahead * (ahead - 0.35f));
        static Vector3 Ahead => ShipMotion.WorldToShipPoint(new Vector3(_dir.x, 0f, _dir.y));

        static float Flat(Vector3 v) => Mathf.Sqrt(v.x * v.x + v.z * v.z);

        /// It is gone. What it left on the water fades by itself.
        public static void Clear() => _shown = false;

        static void Turned(SharkPhase from, SharkPhase to, Vector2 at)
        {
            if (to == SharkPhase.Dead) Calm(at, 45f, 90f);
            else if (to == SharkPhase.Under) Calm(at, 3.2f, 7f);     // the fin goes down, and the sea closes over it
            else if ((from == SharkPhase.Rush || from == SharkPhase.Hold) && (to == SharkPhase.Turn || to == SharkPhase.Leaving)) Calm(at, 7f, 9f);
        }

        static void Calm(Vector2 at, float to, float lasts) { _calmAt = at; _calmTo = to; _calmLasts = lasts; _calmAge = 0f; }

        internal static void Forget() { _shown = _idle = false; _there = _hump = _wake = _shape = _boil = _cloud = _up = _run = _fall = 0f; _wounds = 0; _low = _snapped = false; _calmAge = 99f; _phase = SharkPhase.None; }

        internal static void Tick(float dt)
        {
            if (_idle) return;
            _calmAge += dt; bool rush = _phase == SharkPhase.Rush, hold = _phase == SharkPhase.Hold, dead = _phase == SharkPhase.Dead;
            _there = Mathf.MoveTowards(_there, _shown ? 1f : 0f, dt * (rush ? 8f : 1.6f));
            // In the rush it swells all the way, so that the last metres are the highest.
            float run = rush ? Mathf.Clamp01(1f - _before / SharkRules.RushSeconds) : 0f;
            bool below = _shown && _low && hold; if (below && !_snapped) Fx.Heave(Side(2.6f), 0.5f, Vector3.zero); _snapped = below;   // it bites from below: only a spurt at the edge
            float was = _up; _up = _shown && (rush || hold) && !_low ? SharkRules.Up(_before) : Mathf.MoveTowards(_up, 0f, dt / 0.8f);
            Pours(dt, was < 0.6f && _up >= 0.6f && (rush || hold));
            Ease(ref _hump, !_shown ? 0f : rush ? Mathf.Lerp(0.28f, 0.58f, run) * (1f - 0.75f * _up) : hold ? 0.12f : 0f, rush ? 9f : 4f, dt);
            Ease(ref _wake, !_shown || dead ? 0f : rush ? 1f : _deep < 0.8f && !hold ? 0.8f : 0f, 3f, dt);
            // One can follow the shape for as long as it is about the raft, fainter while it is down. It is lost only far out, before the visit ends.
            float follow = (_deep > 1f && !hold ? 0.9f : 1f) * (1f - Mathf.SmoothStep(0f, 1f, (_far - LostFrom) / (LostAt - LostFrom)));
            Ease(ref _shape, _shown ? follow : 0f, 2f, dt);
            Ease(ref _boil, !_shown ? 0f : hold || rush ? Mathf.Max(below ? 0.7f : run * 0.5f, _up) : 0f, below || _up > 0f && (hold || rush) ? 14f : 2.5f, dt);
            _tail = Mathf.Repeat(_tail + dt * (dead ? 0f : rush ? 17f : _phase == SharkPhase.Swimmer ? 11f : 5f), 200f * Mathf.PI);

            if (dead && _shown) _calmAt = _at;
            float age = _calmAge / _calmLasts, smooth = age >= 1f ? 0f : Mathf.SmoothStep(0f, 1f, age * 8f) * (1f - Mathf.SmoothStep(0f, 1f, (age - 0.45f) / 0.55f));
            float left = 1f - Mathf.Clamp01(age * 1.4f), wide = _calmTo * (1f - 0.65f * left * left);
            _cloud = Mathf.MoveTowards(_cloud, dead && _shown ? 1f : 0f, dt * 0.2f);

            Shader.SetGlobalVector(At, new Vector4(_at.x, _at.y, _deep, _there));
            Shader.SetGlobalVector(Go, new Vector4(_dir.x, _dir.y, _bend, _tail));
            Shader.SetGlobalVector(Do, new Vector4(_hump, _wake, _shape, _boil));
            Shader.SetGlobalVector(Slick, new Vector4(_calmAt.x, _calmAt.y, wide, smooth));
            Shader.SetGlobalVector(Dark, new Vector4(1.2f + 2.2f * _cloud, _cloud, 1f + 0.35f * Mathf.SmoothStep(0f, 1f, (_far - 7f) / 11f), _up));
            _idle = !_shown && _there <= 0f && smooth <= 0f && _cloud <= 0f;
        }

        /// Water thrown up as it breaks out, running off it while it hangs there, and leaping where it falls back.
        static void Pours(float dt, bool breaks)
        {
            if (breaks) { Fx.Heave(Side(1.4f), 1.3f, Ahead * 0.5f); Fx.Heave(Side(0f), 0.8f, Vector3.zero); }
            if (_fall > 0f && (_fall -= dt) <= 0f) { Fx.Heave(Side(0.6f), _fallSize, Vector3.zero); _boil = _fallSize > 2f ? 1.3f : 1f; }   // and the sea stays white there for a moment
            if (_up < 0.5f || !_shown) return;
            // Much of it at first; after a second it only drips.
            _run += dt * (_before > -0.5f ? 90f : 45f);
            var fore = Ahead; var side = Vector3.Cross(ShipMotion.WorldUp, fore);
            for (; _run >= 1f; _run -= 1f)
            {
                float z = Random.Range(0.2f, 2.1f), x = Random.Range(-1f, 1f);
                Fx.Drip(_body + fore * (z * 0.87f) + ShipMotion.WorldUp * (z * 0.5f + 0.35f - 0.6f * Mathf.Abs(x)) + side * (x * 0.7f), side * (x * 0.8f) - fore * 0.5f);
            }
        }

        static void Ease(ref float v, float to, float rate, float dt) => v = Mathf.Abs(v - to) < 0.002f ? to : Mathf.Lerp(v, to, 1f - Mathf.Exp(-rate * dt));
    }
}
