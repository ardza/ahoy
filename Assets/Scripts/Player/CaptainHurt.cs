using UnityEngine;

namespace Ahoy
{
    /// Being knocked into the sea, and what a limp does to the walking. How hurt they are is the leg's to know: LegSea.Hurt.
    public sealed partial class Captain
    {
        static bool Limps => AtSea.LegSea.Current != null && AtSea.LegSea.Current.Hurt.Limping;

        /// Off the raft and into the water, at this speed. What was in the hands stays aboard.
        internal void KnockIn(Vector3 away)
        {
            if (!_motor.OnRaft) return;
            EndEmote(); CancelCargo(); if (Net.Duo.Lift.On) Net.Duo.EndLift();
            Aiming = false; _throwIn = -1f; _hold = HoldProgress = 0f; _hands.DropHands(Vector3.zero, true, 0f);
            _motor.ThrownOff(away + Vector3.up * 3f, 0.7f);
            Rig.AddShake(0.5f); Controls.Rumble(0.9f, 0.6f, 0.4f); _squashSpeed -= 2f; Sfx.Bark("wren", "stumble");
        }
    }
}
