using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// Pulls a throw that would nearly land on the raft onto it. It never drags a throw the player clearly
    /// meant for somewhere else: the pull fades to nothing `Reach` metres outside the edge.
    /// </summary>
    public static class AimAssist
    {
        public const float Reach = 2.4f;
        /// How far in from the edge an assisted throw is aimed.
        public const float Inset = 0.55f;

        /// x, z are the aim point in the raft's own frame; half is half the raft's size.
        /// Returns the corrected point and how strongly it was pulled, 0..1.
        public static Vector2 Pull(Vector2 aim, Vector2 half, float strength, out float pull)
        {
            float outside = Outside(aim, half);
            pull = Mathf.Clamp01(strength) * Mathf.SmoothStep(1f, 0f, Mathf.Clamp01(outside / Reach));
            var safe = new Vector2(
                Mathf.Clamp(aim.x, -(half.x - Inset), half.x - Inset),
                Mathf.Clamp(aim.y, -(half.y - Inset), half.y - Inset));
            return Vector2.Lerp(aim, safe, pull);
        }

        /// Metres outside the raft's edge, 0 if over it.
        public static float Outside(Vector2 p, Vector2 half)
        {
            float dx = Mathf.Max(0f, Mathf.Abs(p.x) - half.x), dy = Mathf.Max(0f, Mathf.Abs(p.y) - half.y);
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        /// How much to slow the stick as the raft passes under the aim point: 1 = not at all.
        public static float Friction(float outside, float strength) =>
            Mathf.Lerp(1f, 0.5f, Mathf.Clamp01(strength) * (1f - Mathf.Clamp01(outside / 1.2f)));
    }
}
