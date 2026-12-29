using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// The pump's handle in the store. While Oda works it goes where her hands go, so the two can never drift apart. She lets
    /// go of it at the top of a stroke, and there it stays. With nobody at the pump all run it hangs at the bottom.
    /// </summary>
    public sealed class PumpHandle : MonoBehaviour
    {
        /// The pin it turns on, in the ship. The same numbers are in tools/art/ship.
        static readonly Vector3 Pin = new Vector3(2.98f, -1.96f, -4.65f);
        /// Degrees about X at the top and bottom of the stroke.
        const float Top = -16f, Bottom = 16.5f, Slow = 45f;
        /// Her hand bones are at the wrists, above the grip: from the angle they make to the angle of the handle.
        const float WristScale = 0.902f, WristOff = 6.35f;

        CrewFigure _oda;
        Transform _left, _right;
        float _angle;

        public static PumpHandle Build(Transform ship, CrewFigure oda)
        {
            if (!Art.Has("prop_pump_handle")) return null;
            var h = Art.Spawn("prop_pump_handle", ship, Vector3.one, Color.white).AddComponent<PumpHandle>();
            h.transform.localPosition = Pin;
            h._oda = oda;
            foreach (var t in oda.GetComponentsInChildren<Transform>(true))
                if (t.name == "hand_L") h._left = t; else if (t.name == "hand_R") h._right = t;
            h._angle = Bottom;
            h.Turn();
            return h;
        }

        // After her clip has moved her hands.
        void LateUpdate()
        {
            var at = _oda.Mind.Now.Phase;
            bool held = _left != null && _right != null && (at == CrewPhase.Working || at == CrewPhase.Calling);
            float to = _oda.Mind.Away ? Bottom : Top;
            if (held)
            {
                var hands = transform.parent.InverseTransformPoint((_left.position + _right.position) * 0.5f) - Pin;
                float up = Mathf.Atan2(hands.y, Mathf.Max(0.05f, hands.z)) * Mathf.Rad2Deg;
                to = Mathf.Clamp(WristOff - WristScale * up, Top, Bottom);
            }
            // Quick enough to stay in her grip, but no jump as she takes hold.
            _angle = Mathf.MoveTowards(_angle, to, (held ? 240f : Slow) * Time.deltaTime);
            Turn();
        }

        void Turn() => transform.localRotation = Quaternion.Euler(_angle, 0f, 0f);
    }
}
