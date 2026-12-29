using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// A chart, pan or bottle that slides with the tilt, drops off the edge of its table and fetches up against
    /// something. For show: nothing bumps into it and it blocks nobody.
    /// </summary>
    public sealed class LooseThing
    {
        /// What it starts on: a table top, or a hook when the rectangle has no size.
        public Rect Top;
        public Vector3 Start;
        /// The floor space it can end up in.
        public Rect Room;
        /// The slope that sets it going, as a sine. A hung thing jumps off its hook at this slope.
        public float Grip = 0.2f;
        public bool Floats;

        public Vector3 At;
        public float Spin;
        /// Hit the floor or a wall this step, at this speed.
        public float Knock;
        public bool OnHook => _hung;

        Vector3 _v;
        bool _hung, _moving;

        public void Reset() { At = Start; _v = Vector3.zero; Spin = Knock = 0f; _hung = Top.width <= 0f; _moving = false; }

        public void Step(float dt, Vector3 gravity)
        {
            Knock = 0f;
            float slope = Mathf.Sqrt(gravity.x * gravity.x + gravity.z * gravity.z) / ShipMotion.GravityStrength;
            if (_hung) { if (slope < Grip) return; _hung = false; _moving = true; }

            bool top = Top.width > 0f && At.y >= Start.y - 0.01f && Top.Contains(new Vector2(At.x, At.z));
            float floor = top ? Start.y : 0f, wet = Floats ? ShipSolids.SeaHeight(At.x, At.z) - 0.04f : float.NegativeInfinity;
            bool afloat = wet > floor;
            if (afloat) floor = Mathf.Min(wet, 1.9f);
            if (!_moving && !afloat && slope < Grip) return;
            _moving = true;

            if (At.y > floor + 0.01f) _v.y -= ShipMotion.GravityStrength * dt;
            else
            {
                if (_v.y < -1f) Knock = -_v.y;
                _v.y = 0f;
                At.y = afloat ? Mathf.MoveTowards(At.y, floor, 1.2f * dt) : floor;
                float rub = (afloat ? 0.02f : Grip * 0.8f) * ShipMotion.GravityStrength, push = afloat ? 0.15f : 1f;
                _v.x += gravity.x * push * dt;
                _v.z += gravity.z * push * dt;
                float speed = Mathf.Sqrt(_v.x * _v.x + _v.z * _v.z), kept = Mathf.Clamp(speed - rub * dt, 0f, afloat ? 0.8f : 4f);
                if (speed > 1e-4f) { _v.x *= kept / speed; _v.z *= kept / speed; }
                if (kept < 0.02f && slope < Grip) _moving = false;
            }
            Spin += (_v.x - _v.z) * 40f * dt;
            At.y = Mathf.Max(floor, At.y + _v.y * dt);
            Slide(ref At.x, ref _v.x, _v.x * dt, true);
            Slide(ref At.z, ref _v.z, _v.z * dt, false);
        }

        void Slide(ref float at, ref float v, float by, bool across)
        {
            float was = at;
            at += by;
            float lo = across ? Room.xMin : Room.yMin, hi = across ? Room.xMax : Room.yMax;
            if (at >= lo && at <= hi && !ShipSolids.Inside(new Vector3(At.x, At.y + 0.06f, At.z))) return;
            at = Mathf.Clamp(was, lo, hi);
            if (Mathf.Abs(v) > 1f) Knock = Mathf.Max(Knock, Mathf.Abs(v));
            v *= -0.25f;
        }
    }
}
