using UnityEngine;

namespace Ahoy
{
    /// <summary>Ballistics for throws. Works with gravity in any direction, since the ship's gravity leans.</summary>
    public static class ThrowArc
    {
        public struct Shot
        {
            public Vector3 Velocity;
            /// Seconds until it reaches Target.
            public float Time;
            /// The point the throw is really going for, after the range limit.
            public Vector3 Target;
            /// True if the wanted point was further than this item can be thrown.
            public bool OutOfRange;
        }

        public static Vector3 At(Vector3 origin, Vector3 velocity, Vector3 gravity, float t) =>
            origin + velocity * t + gravity * (0.5f * t * t);

        /// How high above the feet the middle of a thrown thing leaves the hands. Big things are lifted until their underside
        /// clears the rail, or they would hit it. Heavy ones stay at the waist: they go through the gap in it.
        public static float ReleaseHeight(ItemDef def)
        {
            if (def.Size == ItemSize.Heavy) return 0.95f;
            if (def.Size == ItemSize.Big) return Mathf.Max(1.15f, ShipLayout.RailHeight + 0.1f + def.Bounds.y * 0.5f);
            return 1.5f;
        }

        /// Launch angle in degrees: small things are lobbed, heavy things are shoved.
        public static float Loft(ItemSize size, float distance01)
        {
            if (size == ItemSize.Heavy) return 14f;
            if (size == ItemSize.Big) return Mathf.Lerp(32f, 42f, distance01);
            return Mathf.Lerp(12f, 38f, distance01);
        }

        /// The throw that lands on `target`, or as near as `range` (measured level, along the ground) allows.
        public static Shot Solve(Vector3 origin, Vector3 target, Vector3 gravity, ItemSize size, float range)
        {
            float g = gravity.magnitude;
            var up = -gravity / g;
            var d = target - origin;
            float h = Vector3.Dot(d, up);
            var flat = d - up * h;
            float x = flat.magnitude;
            var dir = x > 1e-4f ? flat / x : Any(up);

            var shot = new Shot { OutOfRange = x > range + 0.01f };
            x = Mathf.Clamp(x, 0.35f, range);
            h = Mathf.Min(h, range * 0.35f, x * 1.5f);

            float tan = Mathf.Tan(Loft(size, x / range) * Mathf.Deg2Rad);
            // The line of launch must pass clear above the target, or no speed is enough.
            tan = Mathf.Max(tan, (h + 0.25f * x) / x);
            float cos2 = 1f / (1f + tan * tan);
            float speed = Mathf.Sqrt(g * x * x / (2f * cos2 * (x * tan - h)));
            float cos = Mathf.Sqrt(cos2);

            shot.Velocity = dir * (speed * cos) + up * (speed * cos * tan);
            shot.Time = x / (speed * cos);
            shot.Target = origin + dir * x + up * h;
            return shot;
        }

        /// Same, for a target drifting at a steady speed.
        public static Shot SolveMoving(Vector3 origin, Vector3 target, Vector3 targetVelocity, Vector3 gravity, ItemSize size, float range)
        {
            var shot = Solve(origin, target, gravity, size, range);
            for (int i = 0; i < 3; i++) shot = Solve(origin, target + targetVelocity * shot.Time, gravity, size, range);
            return shot;
        }

        static Vector3 Any(Vector3 up)
        {
            var v = Vector3.Cross(up, Vector3.right);
            return v.sqrMagnitude > 1e-4f ? v.normalized : Vector3.forward;
        }
    }
}
