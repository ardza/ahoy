using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Ahoy
{
    /// <summary>
    /// Owns the game camera. Picks the view for the moment, keeps the horizon level so the ship is seen to heel,
    /// and adds shake and lens changes on top. Ticked by Captain, after everything has moved.
    /// The title and the haul screen have their own film camera in the UI section, which borrows this one's settings.
    /// </summary>
    public sealed class CameraRig : MonoBehaviour
    {
        /// Set true to drive Links.Camera yourself for a while (a cutscene, say). Cleared on restart.
        public static bool Released;

        public Captain Subject { get; private set; }
        public Camera Lens { get; private set; }
        /// Which way is up on screen, in ship space.
        public Vector3 Up { get; private set; } = Vector3.up;
        /// Degrees. Yaw 0 looks at the bow; positive pitch looks down.
        public float Yaw, Pitch = 12f;
        public bool FirstPerson;

        public Quaternion LookRotation => Quaternion.FromToRotation(Vector3.up, Up) * Quaternion.Euler(Pitch, Yaw, 0f);

        readonly ICameraMode _orbit = new OrbitView(), _first = new FirstPersonView(), _drowned = new DrownedView(), _friend = new FriendView(), _spy = new SpyView(), _chart = new ChartView();
        const float BlendSeconds = 0.6f;
        ICameraMode _mode, _was;
        CameraPose _pose, _shown, _from;
        float _blend = 1f, _trauma, _fov = 60f, _seed;
        bool _snap = true;

        public static CameraRig Create(Transform parent, Captain subject)
        {
            var go = new GameObject("Camera") { tag = "MainCamera" };
            go.transform.SetParent(parent, false);
            var rig = go.AddComponent<CameraRig>();
            rig.Subject = subject;
            var cam = rig.Lens = go.AddComponent<Camera>();
            cam.nearClipPlane = 0.06f; cam.farClipPlane = 600f; cam.fieldOfView = 60f;
            cam.clearFlags = CameraClearFlags.Skybox; cam.allowHDR = true;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
            if (Object.FindFirstObjectByType<AudioListener>() == null) go.AddComponent<AudioListener>();
            rig._seed = Random.value * 100f;
            return rig;
        }

        /// Straight to where it should be next frame, with no blend.
        public void Snap(float? yaw = null)
        {
            _snap = true; _trauma = 0f;
            if (yaw.HasValue) { Yaw = yaw.Value; Pitch = 12f; }
        }

        public void AddShake(float amount) => _trauma = Mathf.Min(1f, _trauma + amount);

        /// Where the captain would go if the stick were pushed forward, flat on the deck.
        public Quaternion Heading
        {
            get
            {
                var f = LookRotation * Quaternion.Euler(-Pitch, 0f, 0f) * Vector3.forward;
                return Quaternion.Euler(0f, Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, 0f);
            }
        }

        ICameraMode Wanted()
        {
            if (Run.State == RunState.Drowned) return Net.Duo.Watching ? _friend : _drowned;
            if (Subject.GlassUp) return _spy;
            if (Captain.Reading && !FirstPerson) return _chart;
            return FirstPerson ? _first : _orbit;
        }

        const float MostTurn = 90f; // degrees a second
        Vector2 _bearing; bool _following;

        /// Turns the view with a moving thing, so a player who has it in their sights keeps it there while the ship and the sea
        /// heave about. grip: 0 not at all .. 1 completely. Call before Tick, every frame.
        public void Follow(Vector3 head, Vector3 thing, float grip, float dt)
        {
            if (grip <= 0f || dt <= 0f) { _following = false; return; }
            var d = Quaternion.Inverse(Quaternion.FromToRotation(Vector3.up, Up)) * (thing - head);
            var now = new Vector2(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
            if (_following)
            {
                float most = MostTurn * dt;
                Yaw = Mathf.Repeat(Yaw + Mathf.Clamp(Mathf.DeltaAngle(_bearing.x, now.x), -most, most) * grip, 360f);
                Pitch = Mathf.Clamp(Pitch + Mathf.Clamp(now.y - _bearing.y, -most, most) * grip, -42f, 74f);
            }
            _bearing = now; _following = true;
        }

        public void Tick(Vector2 look, float dt)
        {
            Up = _snap ? ShipMotion.WorldUp : DeckFooting.Damp(Up, ShipMotion.WorldUp, 14f, dt).normalized;

            var want = Wanted();
            if (want != _mode || _snap)
            {
                bool first = _mode == null || want == _spy || _mode == _spy; // the spyglass goes up and down in the dark: no blend
                _mode = want;
                _from = _shown;
                _mode.Enter(this, first ? new CameraPose { Position = transform.position, Rotation = transform.rotation } : _shown);
                _blend = _snap || first ? 1f : 0f;
            }

            if (_mode == _spy) look *= SpyView.Fov / ControlSettings.FieldOfView; // a degree is a long way through it
            if (_mode.Steers)
            {
                Yaw = Mathf.Repeat(Yaw + look.x, 360f);
                Pitch = Mathf.Clamp(Pitch - look.y, -42f, 74f);
            }

            _pose.HideCaptain = false;
            _mode.Tick(this, ref _pose, dt);

            _blend = Mathf.MoveTowards(_blend, 1f, dt / BlendSeconds);
            _shown = _pose;
            if (_blend < 1f)
            {
                float k = Mathf.SmoothStep(0f, 1f, _blend);
                _shown.Position = Vector3.Lerp(_from.Position, _pose.Position, k);
                _shown.Rotation = Quaternion.Slerp(_from.Rotation, _pose.Rotation, k);
                _shown.HideCaptain = _pose.HideCaptain && k > 0.8f;
            }
            _fov = _snap || _mode == _spy || _was == _spy ? _pose.Fov : DeckFooting.Damp(_fov, _pose.Fov, 7f, dt);
            _snap = false; _was = _mode;

            Subject.ShowBody(!_shown.HideCaptain);
            Shake(dt, out var nudge, out var twist);
            if (Released) return;
            transform.SetPositionAndRotation(_shown.Position + _shown.Rotation * nudge, _shown.Rotation * twist);
            Lens.fieldOfView = _fov;
        }

        void Shake(float dt, out Vector3 nudge, out Quaternion twist)
        {
            _trauma = Mathf.MoveTowards(_trauma, 0f, dt * 1.25f);
            float t = Time.time, s = ControlSettings.CameraShake;
            // The storm is always there under the bigger knocks, but slow and slight.
            float storm = ShipMotion.Violence * 0.35f;
            float hit = _trauma * _trauma;
            var slow = new Vector3(Noise(0, t * 0.8f), Noise(1, t * 0.7f), Noise(2, t * 0.6f)) * (storm * s);
            var fast = new Vector3(Noise(3, t * 21f), Noise(4, t * 21f), Noise(5, t * 17f)) * (hit * s);
            if (_mode == _spy) { slow *= 0.2f; fast *= 0.2f; }
            twist = Quaternion.Euler(slow.x + fast.x * 3.4f, slow.y + fast.y * 3.4f, slow.z * 0.8f + fast.z * 4.5f);
            nudge = new Vector3(fast.y, fast.x, 0f) * 0.06f; // small, so shaking near a wall can't look through it
        }

        float Noise(int row, float t) => Mathf.PerlinNoise(_seed + row * 7.3f, t) * 2f - 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Released = false;
    }
}
