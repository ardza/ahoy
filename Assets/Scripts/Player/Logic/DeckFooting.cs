using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// Feet on a tilting deck: uphill is hard work, downhill runs away with you, and past a point you slide
    /// on your back and can only steer. All in the deck plane (x, z). Pure maths, tested outside Unity.
    /// </summary>
    public static class DeckFooting
    {
        public struct State
        {
            public bool Sliding;
            /// Seconds without grip. A moment's grace so a quick roll doesn't sweep the legs away.
            public float Slipping;
            public float SlideTime;
        }

        public struct Input
        {
            /// Wanted direction, length 0..1.
            public Vector2 Stick;
            /// Top speed on the level, already slowed by load, water and so on.
            public float Speed;
            /// Sideways part of WorldUp is uphill: pass (WorldUp.x, WorldUp.z).
            public Vector2 WorldUpFlat;
            public float Gravity;
            /// 0 light .. 1 the Bell. Heavy loads lose their footing sooner.
            public float Burden;
            /// 0..1. Wet decks are slippery.
            public float Wet;
            /// Stairs, nets and the raft: treads and lashings give grip.
            public bool GoodGrip;
            public bool Ducking;
        }

        public const float SlideAngle = 25f, RegainAngle = 15f, Grace = 0.18f, MaxSlide = 9.5f;

        /// Degrees of tilt at which these feet go.
        public static float SlipAngle(in Input i)
        {
            float a = SlideAngle - 7f * i.Burden - 3f * i.Wet;
            if (i.Ducking) a += 9f;
            if (i.GoodGrip) a += 30f;
            // Digging in uphill holds on far longer than running down.
            float steep = i.WorldUpFlat.magnitude;
            if (steep > 1e-3f)
            {
                float up = Vector2.Dot(i.Stick, i.WorldUpFlat / steep);
                a += up > 0f ? 13f * up : 5f * up;
            }
            return a;
        }

        /// Fraction of level speed when walking in a direction.
        public static float SlopeFactor(Vector2 dir, Vector2 worldUpFlat)
        {
            float s = Vector2.Dot(dir, worldUpFlat); // sine of the climb
            return s > 0f ? Mathf.Max(0.34f, 1f - 1.25f * s) : 1f - 0.45f * s;
        }

        /// Share of level speed kept going up stairs. `rise` is metres up per metre forward.
        public static float StairFactor(float rise) => Mathf.Lerp(1f, 0.82f, Mathf.InverseLerp(0f, 0.6f, rise));

        /// How far below a standing capsule the ground probe reads on a slope. A round foot on a ramp touches off to one side,
        /// so the drop straight down is never zero there; pulling it closed would drag the captain back down the stairs.
        public static float RestGap(float normalY, float skin, float radius, float ball) => (skin + radius - ball) / Mathf.Max(0.5f, normalY) - (radius - ball);

        /// Next deck velocity.
        public static Vector2 Step(ref State st, Vector2 v, in Input i, float dt)
        {
            float sin = Mathf.Min(1f, i.WorldUpFlat.magnitude);
            float angle = Mathf.Asin(sin) * Mathf.Rad2Deg;
            var down = sin > 1e-3f ? -i.WorldUpFlat / sin : Vector2.zero;
            float slip = SlipAngle(i);

            if (st.Sliding)
            {
                st.SlideTime += dt;
                float along = Vector2.Dot(v, down);
                bool grip = angle < Mathf.Min(RegainAngle, slip - 6f);
                bool stopped = angle < slip - 2f && along < 0.6f && st.SlideTime > 0.35f;
                if (grip && v.magnitude < 5.5f || stopped) { st.Sliding = false; st.Slipping = 0f; }
            }
            else
            {
                st.Slipping = angle > slip ? st.Slipping + dt : Mathf.Max(0f, st.Slipping - 2f * dt);
                if (st.Slipping > Grace) { st.Sliding = true; st.SlideTime = 0f; }
            }

            if (st.Sliding)
            {
                var side = new Vector2(-down.y, down.x);
                float along = Vector2.Dot(v, down), across = Vector2.Dot(v, side);
                float steer = Vector2.Dot(i.Stick, side), brake = Mathf.Max(0f, -Vector2.Dot(i.Stick, down));
                float grade = i.Gravity * (sin - 0.13f);
                along += (grade - brake * 3.2f) * dt;
                along -= along * 0.35f * dt;
                across = Damp(across, steer * 4.6f, 5.5f, dt);
                var s = down * along + side * across;
                return s.magnitude > MaxSlide ? s * (MaxSlide / s.magnitude) : s;
            }

            float len = Mathf.Min(1f, i.Stick.magnitude);
            var dir = len > 1e-3f ? i.Stick / i.Stick.magnitude : Vector2.zero;
            float hill = SlopeFactor(dir, i.WorldUpFlat);
            if (i.GoodGrip && hill < 1f) hill = Mathf.Lerp(hill, 1f, 0.6f); // a tread to push off beats a wet plank
            var want = dir * (i.Speed * len * hill);
            // Drift: a tilt you'd shrug off standing still starts to walk you down it.
            float drift = Mathf.InverseLerp(7f, 27f, angle) * (i.GoodGrip ? 0.25f : 1f) * (i.Ducking ? 0.2f : 1f);
            want += down * (drift * (1.1f + 0.9f * i.Burden));

            float speeding = Vector2.Dot(want, v) > 0f && want.sqrMagnitude > v.sqrMagnitude ? 1f : 0f;
            float rate = len > 0.05f ? Mathf.Lerp(15f, 10.5f, speeding) : 13f;
            rate *= Mathf.Lerp(1f, 0.55f, i.Burden);
            return Damp(v, want, rate, dt);
        }

        public static float Damp(float a, float b, float rate, float dt) => Mathf.Lerp(b, a, Mathf.Exp(-rate * dt));
        public static Vector2 Damp(Vector2 a, Vector2 b, float rate, float dt) => Vector2.Lerp(b, a, Mathf.Exp(-rate * dt));
        public static Vector3 Damp(Vector3 a, Vector3 b, float rate, float dt) => Vector3.Lerp(b, a, Mathf.Exp(-rate * dt));
    }
}
