using UnityEngine;

namespace Ahoy
{
    public struct CameraPose
    {
        public Vector3 Position;
        public Quaternion Rotation;
        public float Fov;
        /// Too close to the captain to show them.
        public bool HideCaptain;
    }

    /// <summary>
    /// One way of looking at the game. The rig owns the camera and handles leaning with the sea, shake, lens
    /// and blending; a mode only says where the camera should be. Add a view by adding one of these.
    /// </summary>
    public interface ICameraMode
    {
        /// True if the look stick turns this view.
        bool Steers { get; }
        /// Called when the view becomes current. `from` is where the camera is now.
        void Enter(CameraRig rig, in CameraPose from);
        void Tick(CameraRig rig, ref CameraPose pose, float dt);
    }

    /// <summary>The main view: behind the captain, over the shoulder to aim, tucked in close indoors.</summary>
    public sealed class OrbitView : ICameraMode
    {
        const float Ball = 0.2f;
        float _distance = 4f, _indoors, _aim, _idleLook, _hide;
        Vector3 _follow;

        public bool Steers => true;

        public void Enter(CameraRig rig, in CameraPose from)
        {
            _follow = rig.Subject.Eyeline;
            _distance = 2.5f; _aim = 0f; _hide = 0f; _idleLook = 0f;
            _indoors = ShipProbe.Indoors(rig.Subject.transform.position);
        }

        public void Tick(CameraRig rig, ref CameraPose pose, float dt)
        {
            var who = rig.Subject;
            var body = who.Eyeline;
            // Follow a touch behind, more softly up and down than sideways.
            _follow.x = DeckFooting.Damp(_follow.x, body.x, 20f, dt); _follow.z = DeckFooting.Damp(_follow.z, body.z, 20f, dt);
            _follow.y = DeckFooting.Damp(_follow.y, body.y, 11f, dt);
            var lag = Vector3.ClampMagnitude(_follow - body, 0.9f); _follow = body + lag;

            _indoors = DeckFooting.Damp(_indoors, ShipProbe.Indoors(who.transform.position), 4f, dt);
            _aim = DeckFooting.Damp(_aim, who.Aiming ? 1f : 0f, 11f, dt);

            Recentre(rig, who, dt);

            var up = rig.Up;
            var rot = rig.LookRotation;
            float height = Mathf.Lerp(Mathf.Lerp(0.62f, 0.45f, _indoors), 0.66f, _aim);
            float back = Mathf.Lerp(Mathf.Lerp(4.4f, 2.5f, _indoors), Mathf.Lerp(2.2f, 1.6f, _indoors), _aim) + who.Haste * 0.45f * (1f - _indoors);
            float side = Mathf.Lerp(0.22f, Mathf.Lerp(0.68f, 0.5f, _indoors), _aim);
            // Looking up from the deck would drive the camera into the planks: come in close instead.
            back *= Mathf.Lerp(1f, 0.6f, Mathf.InverseLerp(-5f, -40f, rig.Pitch));

            // Body -> above the shoulder -> back. Every leg is swept, so no part of the path passes through a wall.
            var pivot = Sweep(_follow - lag, _follow + up * height, out _);
            pivot = Sweep(pivot, pivot + rot * Vector3.right * side, out _);
            Sweep(pivot, pivot - rot * Vector3.forward * back, out float free);
            // In at once, out gently: a passing post shouldn't make the view pump.
            _distance = free < _distance ? free : Mathf.Min(free, DeckFooting.Damp(_distance, back, 5f, dt));

            pose.Position = DryOff(pivot - rot * Vector3.forward * _distance, up, who.Swimming);
            pose.Rotation = rot;
            pose.Fov = Mathf.Lerp(ControlSettings.FieldOfView + 7f * who.Haste, ControlSettings.FieldOfView - 13f, _aim);

            float gap = Vector3.Distance(pose.Position, who.transform.position + Vector3.up * 1.35f);
            _hide = gap < 0.72f ? 1f : gap > 0.9f ? 0f : _hide;
            pose.HideCaptain = _hide > 0.5f;
        }

        /// On a stick, swing gently round behind a running captain if the player hasn't touched the view for a while.
        void Recentre(CameraRig rig, Captain who, float dt)
        {
            _idleLook = Controls.Look.sqrMagnitude > 0.0001f || who.Aiming || !Controls.UsingGamepad ? 0f : _idleLook + dt;
            if (_idleLook < 0.9f) return;
            var v = who.Velocity; v.y = 0f;
            if (v.magnitude < 2.5f || who.Bracing) return;
            float off = Mathf.DeltaAngle(rig.Yaw, Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg);
            // Running at the camera means they want to see where they've been. Leave it.
            if (Mathf.Abs(off) > 130f) return;
            rig.Yaw += Mathf.Sin(off * Mathf.Deg2Rad) * 65f * Mathf.InverseLerp(0.9f, 1.7f, _idleLook) * dt;
            rig.Pitch = DeckFooting.Damp(rig.Pitch, 13f, 0.7f, dt);
        }

        internal static Vector3 Sweep(Vector3 a, Vector3 b, out float free)
        {
            var d = b - a; float len = d.magnitude; free = len;
            if (len < 0.001f) return a;
            d /= len;
            if (ShipProbe.Sphere(a, Ball, d, len, false, out var h)) free = Mathf.Max(0f, h.distance - 0.03f);
            // The ball ignores anything it starts out touching; the thin ray doesn't.
            if (ShipProbe.Ray(a, d, free + Ball, false, out h)) free = Mathf.Clamp(h.distance - Ball, 0f, free);
            return a + d * free;
        }

        /// Keep the lens out of the water, unless there is no air to put it in.
        internal static Vector3 DryOff(Vector3 p, Vector3 up, bool swimming)
        {
            float under = ShipProbe.Depth(p) + 0.32f;
            if (under <= 0f || under > 3f) return p;
            if (ShipProbe.Sphere(p, Ball * 0.8f, up, under, false, out var h)) under = Mathf.Max(0f, h.distance - 0.03f);
            return p + up * under;
        }
    }

    /// <summary>Simple first person, for trying out. F3 swaps to it and back.</summary>
    public sealed class FirstPersonView : ICameraMode
    {
        float _y;
        public bool Steers => true;
        public void Enter(CameraRig rig, in CameraPose from) => _y = rig.Subject.Eyeline.y;

        public void Tick(CameraRig rig, ref CameraPose pose, float dt)
        {
            var who = rig.Subject;
            var eye = who.Eyeline;
            _y = Mathf.Abs(_y - eye.y) > 1f ? eye.y : DeckFooting.Damp(_y, eye.y, 22f, dt);
            pose.Position = new Vector3(eye.x, _y + 0.38f, eye.z);
            pose.Rotation = rig.LookRotation;
            pose.Fov = ControlSettings.FieldOfView + 12f + 5f * who.Haste - (who.Aiming ? 16f : 0f);
            pose.HideCaptain = true;
        }
    }

    /// <summary>Through the spyglass: from the eye, narrow, and never quite still.</summary>
    public sealed class SpyView : ICameraMode
    {
        public const float Fov = 13f;
        float _y, _t;
        public bool Steers => true;
        public void Enter(CameraRig rig, in CameraPose from) { _y = rig.Subject.Eyeline.y; _t = 0f; }

        public void Tick(CameraRig rig, ref CameraPose pose, float dt)
        {
            var eye = rig.Subject.Eyeline; _t += dt; _y = Mathf.Abs(_y - eye.y) > 1f ? eye.y : DeckFooting.Damp(_y, eye.y, 6f, dt); // the swell comes through softened
            float s = ControlSettings.CameraShake; var breath = Quaternion.Euler(0.16f * s * Mathf.Sin(_t * 1.3f), 0.12f * s * Mathf.Sin(_t * 0.83f + 1f), 0f);
            pose.Position = new Vector3(eye.x, _y + 0.38f, eye.z); pose.Rotation = rig.LookRotation * breath; pose.Fov = Fov; pose.HideCaptain = true;
        }
    }

    /// <summary>Over the shoulder and down at the map in their hands. It turns with the look, and the view they had comes back afterwards.</summary>
    public sealed class ChartView : ICameraMode
    {
        /// From the middle of the map, in the way they face. Their own head and hat would be in the way: Captain.Bare sees to that.
        static readonly Vector3 From = new Vector3(0.12f, 0.61f, -0.54f); const float Fov = 46f;
        float _pitch, _y, _free;
        public bool Steers => true;
        public void Enter(CameraRig rig, in CameraPose from) { _pitch = rig.Pitch; _y = rig.Subject.Eyeline.y; _free = 9f; }

        public void Tick(CameraRig rig, ref CameraPose pose, float dt)
        {
            rig.Pitch = _pitch; var eye = rig.Subject.Eyeline; _y = Mathf.Abs(_y - eye.y) > 1f ? eye.y : DeckFooting.Damp(_y, eye.y, 14f, dt); eye.y = _y;
            var way = rig.Heading; var map = eye + way * new Vector3(0f, ChartPose.Middle.y - 1.05f, ChartPose.Middle.z); var head = eye + rig.Up * 0.6f;
            var to = map + way * From; OrbitView.Sweep(head, to, out float free); _free = free < _free ? free : Mathf.Min(free, DeckFooting.Damp(_free, free, 5f, dt)); var d = to - head;
            pose.Position = head + d.normalized * Mathf.Min(_free, d.magnitude); pose.Rotation = Quaternion.LookRotation(map + way * new Vector3(0.03f, 0.06f, 0f) - pose.Position, rig.Up); pose.Fov = Fov; pose.HideCaptain = false;
        }
    }

    /// <summary>Lost, with a friend still at it: over their shoulder, turning as you like.</summary>
    public sealed class FriendView : ICameraMode
    {
        Vector3 _at; float _distance; bool _fresh;
        public bool Steers => true;
        public void Enter(CameraRig rig, in CameraPose from) { _fresh = true; _distance = 2.5f; }

        public void Tick(CameraRig rig, ref CameraPose pose, float dt)
        {
            var who = Net.Duo.Friend;
            if (who != null) _at = _fresh ? who.Eyeline : Vector3.Lerp(who.Eyeline, _at, Mathf.Exp(-14f * dt));
            _fresh = false;
            var rot = rig.LookRotation;
            var pivot = OrbitView.Sweep(_at, _at + rig.Up * 0.6f, out _);
            OrbitView.Sweep(pivot, pivot - rot * Vector3.forward * Mathf.Lerp(4.4f, 2.5f, ShipProbe.Indoors(_at)), out float free);
            _distance = free < _distance ? free : Mathf.Min(free, DeckFooting.Damp(_distance, free, 5f, dt));
            pose.Position = OrbitView.DryOff(pivot - rot * Vector3.forward * _distance, rig.Up, false);
            pose.Rotation = rot;
            pose.Fov = ControlSettings.FieldOfView;
        }
    }

    /// <summary>Lost at sea. The camera lifts its eyes to the horizon and leaves them their dignity.</summary>
    public sealed class DrownedView : ICameraMode
    {
        Vector3 _p; Quaternion _r; float _t;
        public bool Steers => false;
        public void Enter(CameraRig rig, in CameraPose from) { _p = from.Position; _r = from.Rotation; _t = 0f; }

        public void Tick(CameraRig rig, ref CameraPose pose, float dt)
        {
            _t += dt;
            var up = rig.Up;
            _p += up * (Mathf.SmoothStep(0f, 1f, _t / 2f) * 0.7f * dt);
            float under = ShipProbe.Depth(_p) + 0.5f;
            if (under > 0f && under < 6f) _p += up * (under * (1f - Mathf.Exp(-3f * dt)));
            var ahead = Vector3.ProjectOnPlane(_r * Vector3.forward, up);
            if (ahead.sqrMagnitude < 0.01f) ahead = Vector3.ProjectOnPlane(_r * Vector3.up, up);
            var away = Quaternion.AngleAxis(38f, up) * Quaternion.LookRotation(ahead, up) * Quaternion.Euler(-16f, 0f, 0f);
            pose.Position = _p;
            pose.Rotation = Quaternion.Slerp(_r, away, Mathf.SmoothStep(0f, 1f, _t / 2.6f));
            pose.Fov = 56f;
        }
    }
}
