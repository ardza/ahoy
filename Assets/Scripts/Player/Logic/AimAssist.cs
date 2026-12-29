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

        /// How far off the raft the camera may point for a quick throw to still go there.
        public const float QuickCone = 40f;

        /// A throw without lining it up: roughly facing the raft and close enough means it goes aboard. Everything is in the raft's
        /// own frame. At the raft's side of the ship it doesn't matter which way anyone looks (`alongside`). Picks a spot a little in from the near side, or the near side itself at full stretch.
        public static bool Quick(Vector2 from, Vector2 look, Vector2 half, float range, bool alongside, out Vector2 spot)
        {
            var safe = half - Vector2.one * Inset;
            var near = new Vector2(Mathf.Clamp(from.x, -safe.x, safe.x), Mathf.Clamp(from.y, -safe.y, safe.y));
            spot = near * 0.6f;
            if ((spot - from).magnitude > range) spot = near;
            var way = spot - from;
            if (way.magnitude > range) return false;
            return alongside || way.magnitude < 0.5f || Vector2.Angle(look, way) <= QuickCone;
        }

        /// Standing at the port side, on any deck: that is where loading is done.
        public static bool Alongside(Vector3 feet) => feet.y > -0.3f && feet.x < -ShipLayout.DeckHalfWidth + 2f && feet.x > -ShipLayout.DeckHalfWidth - 0.6f;

        /// From there the raft stays in reach however far it drifts, except for the heaviest things, which have to go early.
        public static float LoadingRange(ItemDef def) => def.Size == ItemSize.Heavy ? 6f : 14f;

        /// Speed that brings a thing flying at `pos` to `target` in `left` seconds, whatever the target has done since it was thrown.
        public static Vector3 Homing(Vector3 pos, Vector3 target, Vector3 gravity, float left) => (target - pos) / left - gravity * (0.5f * left);

        /// Metres outside the raft's edge, 0 if over it.
        public static float Outside(Vector2 p, Vector2 half)
        {
            float dx = Mathf.Max(0f, Mathf.Abs(p.x) - half.x), dy = Mathf.Max(0f, Mathf.Abs(p.y) - half.y);
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        /// How firmly an aim on the raft moves with it: fully over the boards, letting go a little way outside.
        public static float Grip(float outside, float strength) =>
            Mathf.Clamp01(strength * 2f) * Mathf.SmoothStep(1f, 0f, Mathf.Clamp01(outside / 1.6f));

        /// How much to slow the stick as the raft passes under the aim point: 1 = not at all.
        public static float Friction(float outside, float strength) =>
            Mathf.Lerp(1f, 0.5f, Mathf.Clamp01(strength) * (1f - Mathf.Clamp01(outside / 1.2f)));
    }
}
