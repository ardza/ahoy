using UnityEngine;

namespace Ahoy.AtSea
{
    /// What being hurt comes to.
    public enum HurtNow : byte { Limping, Down }

    /// <summary>
    /// One captain being hurt, on that captain's own PC. Every way of being hurt and every way of mending goes through here, so that Doc,
    /// his bag and rum have one place to help.
    /// </summary>
    public sealed class LegHurt
    {
        /// Seconds a limp lasts if nothing helps it, what it takes off the running, and what a meal is worth.
        public const float Limps = 240f, Pace = 0.7f, Meal = 30f, DarkSeconds = 3f;

        public float Left { get; private set; }
        /// Somebody has seen to it: it mends that much faster from then on.
        public float Treated { get; private set; } = 1f;
        public bool Limping => Left > 0f;
        public float Speed => Limping ? Pace : 1f;
        public bool Sprints => !Limping;

        /// Hurt, or hurt again.
        public HurtNow Hurt() { bool again = Limping; Left = Limps; Treated = 1f; return again ? BadlyHurt() : HurtNow.Limping; }

        /// The one place that says what happens to somebody who is hurt while they are hurt already. For now it goes dark for DarkSeconds and they
        /// come round on the raft. Going down, and being got up again by a friend or by Doc, would start here.
        static HurtNow BadlyHurt() => HurtNow.Down;

        /// Doc, his bag, or a swig of rum. times: how much faster it mends.
        public void Treat(float times) { if (Limping) Treated = Mathf.Max(Treated, times); }
        public void Ate() => Left = Mathf.Max(0f, Left - Meal);

        /// fed: neither hungry nor thirsty. rests: sitting or standing still.
        public void Step(float dt, bool fed, bool rests) { if (Left <= 0f) return; Left = Mathf.Max(0f, Left - dt * (fed ? 2f : 1f) * (rests ? 2f : 1f) * Treated); if (Left <= 0f) Treated = 1f; }
        /// With a body of their own (LegBody) this only says what that one says.
        internal void Follow(float left) { Left = left; }
        public void Forget() { Left = 0f; Treated = 1f; }
    }
}
