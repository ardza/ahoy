using UnityEngine;
using Ahoy.AtSea;

namespace Ahoy
{
    /// A body with clips of its own for lying there, waking, being woken and the rest.
    public interface IFaller { bool Has(BodyAct act); }

    /// <summary>
    /// How hunger, thirst and being hurt show on either captain, on top of whatever the body's clip is doing: they droop, their hands shake, an arm is held after a fall.
    /// And lying on ground that slopes. Without the clips for lying there and getting up, it makes do with the whole body tipped over. Call after the body, the lean and the other poses.
    /// </summary>
    public sealed class BodyPose
    {
        readonly Transform _pivot, _head; readonly IFaller _clips; readonly EatPose.Arm _right, _left; float _droop, _shake, _hold, _time, _slope, _look, _flat, _reach;
        public BodyPose(Transform pivot, ICaptainBody body) { _pivot = pivot; _head = body.Head; _clips = body as IFaller; _right = EatPose.Find(body.HandR); _left = EatPose.Find(body.HandL); }

        static bool Low(BodyAct a) => a >= BodyAct.Down && a <= BodyAct.WakeAlone;

        /// free: nothing in either hand.
        public void Tick(in CaptainPose p, in BodyNow b, bool free, float dt)
        {
            _time += dt; Lie(p, dt); bool stands = p.Act == BodyAct.Move && !p.TwoHanded && !p.Aiming;
            _droop = Mathf.MoveTowards(_droop, stands ? BodyRules.Droops(b) : 0f, dt * 0.8f); _shake = Mathf.MoveTowards(_shake, stands || p.Act == BodyAct.Eat || p.Act == BodyAct.Drink ? BodyRules.Shakes(b) : 0f, dt * 0.8f); _hold = Mathf.MoveTowards(_hold, stands && free && BodyRules.HoldsArm(b) && p.Speed < 4.5f ? 1f : 0f, dt * 2.5f);
            if (_droop > 0f)
            {
                float k = Mathf.SmoothStep(0f, 1f, _droop); _pivot.rotation *= Quaternion.Euler(9f * k + 1.2f * k * Mathf.Sin(_time * 1.7f), 0f, 1.5f * k * Mathf.Sin(_time * 0.83f));
                if (_head != null) _head.rotation = Quaternion.AngleAxis(15f * k, _pivot.right) * _head.rotation;
            }
            if (_hold > 0f && _right.Whole && _left.Whole)
            {
                float k = Mathf.SmoothStep(0f, 1f, _hold); // the right arm across the belly, the left hand round it above the wrist
                EatPose.Bend(_right, Vector3.Lerp(_right.Hand.position, _pivot.position + _pivot.rotation * new Vector3(-0.02f, 0.80f, 0.24f), k), _pivot.right * 0.8f - _pivot.up * 0.5f);
                EatPose.Bend(_left, Vector3.Lerp(_left.Hand.position, Vector3.Lerp(_right.Hand.position, _right.Fore.position, 0.45f) + _pivot.forward * 0.05f, k), -_pivot.right * 0.8f - _pivot.up * 0.5f);
            }
            if (_shake > 0f) { Shiver(_right, 0f); Shiver(_left, 1.9f); }
        }

        /// Quick and small, and never quite even.
        void Shiver(in EatPose.Arm a, float off)
        {
            if (!a.Whole) return; float s = Mathf.Sin(_time * 47f + off) * (0.6f + 0.4f * Mathf.Sin(_time * 3.1f + off)) * _shake; a.Fore.rotation = Quaternion.AngleAxis(2.2f * s, _pivot.right) * a.Fore.rotation; a.Hand.rotation = Quaternion.AngleAxis(5f * s, _pivot.forward) * a.Hand.rotation;
        }

        void Lie(in CaptainPose p, float dt)
        {
            bool low = Low(p.Act), made = _clips != null && _clips.Has(p.Act); float flat = p.Act == BodyAct.Down ? 1f : !low ? 0f : 1f - Mathf.Clamp01(p.ActTime / Up(p.Act)); if (p.Act == BodyAct.WakeWet || p.Act == BodyAct.WakeDry) flat = 1f; if (p.Act == BodyAct.PulledUp && !made) flat = 1f - Mathf.SmoothStep(0f, 1f, p.ActTime / 1.8f);
            // The clips lie on level ground: turned to go with the slope, from the feet to the head.
            if (low && (_look -= dt) <= 0f) { _look = 0.4f; var at = _pivot.position; var head = at - _pivot.parent.forward * 0.9f; _slope = ShipProbe.Ray(head + Vector3.up * 0.7f, Vector3.down, 1.6f, false, out var h) ? Mathf.Clamp(Mathf.Atan2(h.point.y - at.y, 0.9f) * Mathf.Rad2Deg, -32f, 32f) : 0f; }
            _flat = Mathf.MoveTowards(_flat, flat, dt * 3f); if (_flat > 0.001f) _pivot.rotation *= Quaternion.Euler(_slope * _flat, 0f, 0f); else _look = 0f;
            // Without clips.
            if (low && !made || _tip > 0f) { _tip = Mathf.MoveTowards(_tip, low && !made ? flat : 0f, dt * 3f); float k = Mathf.SmoothStep(0f, 1f, _tip); _pivot.rotation *= Quaternion.Euler(-86f * k, 0f, 0f); _pivot.position += Vector3.up * (0.16f * k); }
            bool hands = p.Act == BodyAct.Pee || p.Act == BodyAct.PeeEnd || p.Act == BodyAct.ShakeSlap || p.Act == BodyAct.PullUp; made = _clips != null && _clips.Has(p.Act); _reach = Mathf.MoveTowards(_reach, hands && !made ? 1f : 0f, dt * 4f); if (_reach <= 0f || !_right.Whole || !_left.Whole) return;
            float r = Mathf.SmoothStep(0f, 1f, _reach); bool leak = p.Act == BodyAct.Pee || p.Act == BodyAct.PeeEnd; if (!leak && hands) _pivot.rotation *= Quaternion.Euler(38f * r, 0f, 0f); var to = _pivot.position + _pivot.rotation * (leak ? new Vector3(0f, 0.6f, 0.2f) : new Vector3(0f, 0.55f, 0.42f)); float jog = leak ? 0f : 0.05f * Mathf.Sin(_time * 14f);
            EatPose.Bend(_right, Vector3.Lerp(_right.Hand.position, to + _pivot.right * (leak ? 0.03f : 0.12f) + _pivot.forward * jog, r), _pivot.right * 0.8f - _pivot.up * 0.4f); EatPose.Bend(_left, Vector3.Lerp(_left.Hand.position, to - _pivot.right * (leak ? 0.03f : 0.12f) - _pivot.forward * jog, r), -_pivot.right * 0.8f - _pivot.up * 0.4f);
        }
        float _tip;
        /// When they stand upright in it.
        static float Up(BodyAct a) => a == BodyAct.WakeAlone ? 3.8f : 1.87f;
    }

    /// <summary>The stream, and where it comes down. One line and a few drops; it falls as water does, over the edge of a raft as well.</summary>
    public sealed class PeeStream
    {
        const int Points = 14; const float G = 9.8f, Up = 0.58f, Ahead = 0.29f;
        readonly Transform _pivot; readonly LineRenderer _line; float _time, _drop, _sound, _hiss; bool _on;
        /// Where it comes down, in the world. / It comes down somewhere.
        public Vector3 At { get; private set; } public bool Lands { get; private set; }

        public PeeStream(Transform pivot)
        {
            _pivot = pivot; var g = new GameObject("stream"); g.transform.SetParent(pivot, false); _line = g.AddComponent<LineRenderer>(); _line.useWorldSpace = true; _line.positionCount = Points; _line.widthMultiplier = 1f; _line.startWidth = 0.014f; _line.endWidth = 0.024f;
            _line.sharedMaterial = Art.Paint(new Color(0.93f, 0.85f, 0.45f)); _line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; _line.enabled = false;
        }

        public void Off() { if (!_on) return; _on = Lands = false; _line.enabled = false; _sound = 0f; }
        /// It is a fire that it comes down on.
        public void Hiss() { if ((_hiss -= Time.deltaTime) > 0f) return; _hiss = 0.5f; Sfx.PlayAt("sizzle", At, 0.8f); Fx.Puff(At, 0.3f, new Color(0.95f, 0.95f, 0.95f, 0.4f)); }

        /// face: somebody's, that it is meant for. Otherwise it goes ahead of them, and down.
        public void Tick(Vector3? face, float dt)
        {
            if (!_on) { _on = true; _line.enabled = true; _time = 0f; } _time += dt; var ahead = _pivot.parent.forward; var from = _pivot.position + Vector3.up * Up + ahead * Ahead; float wave = 0.05f * Mathf.Sin(_time * 2.3f) + 0.03f * Mathf.Sin(_time * 5.9f); Vector3 v; float lasts;
            if (face.HasValue) { lasts = 0.32f; v = (face.Value - from) / lasts + Vector3.up * (0.5f * G * lasts); v += Vector3.Cross(Vector3.up, ahead) * wave; }
            else
            {
                v = (ahead + Vector3.Cross(Vector3.up, ahead) * wave) * 2.1f + Vector3.up * 0.75f; lasts = 1.1f; var was = from; float sea = ShipMotion.SeaLevel + ShipMotion.WaveHeight(from.x, from.z, ShipMotion.SeaTime);
                for (int i = 1; i <= 8; i++)
                {
                    float t = i * 1.1f / 8f; var now = Point(from, v, t); var d = now - was; float l = d.magnitude; if (l > 1e-4f && ShipProbe.Ray(was, d / l, l, true, out var h)) { lasts = t - 1.1f / 8f * (1f - h.distance / l); break; }
                    if (now.y < sea) { lasts = t - 1.1f / 8f * Mathf.Clamp01((sea - now.y) / Mathf.Max(0.001f, was.y - now.y)); break; }
                    was = now;
                }
            }
            lasts = Mathf.Min(lasts, _time * 1.6f); for (int i = 0; i < Points; i++) _line.SetPosition(i, Point(from, v, lasts * i / (Points - 1f))); At = Point(from, v, lasts); Lands = _time * 1.6f > lasts;
            if (!Lands) return; if ((_drop -= dt) <= 0f) { _drop = 0.14f; Fx.Splash(At, 0.15f); } if ((_sound -= dt) <= 0f) { _sound = 0.85f; Sfx.PlayAt("pee", At, 0.6f); }
        }
        static Vector3 Point(Vector3 from, Vector3 v, float t) => from + v * t + Vector3.down * (0.5f * G * t * t);
    }
}
