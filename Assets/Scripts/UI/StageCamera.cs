using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Ahoy.UI
{
    /// <summary>
    /// The film camera for the title and the haul screen. It borrows the player camera's look, takes over drawing while it is on,
    /// and hands everything back afterwards. The horizon tips with the sea because the ship is what stays still.
    /// </summary>
    public sealed class StageCamera
    {
        public readonly Camera Camera;
        public bool Active { get; private set; }
        /// Raised on the haul screen to lean in as each thing is named.
        public float Closeness;

        readonly Transform _t;
        Camera _borrowed; float _time; Vector3 _centre; bool _fresh = true; bool _haul, _lost;
        Vector3 _up = Vector3.up;

        public StageCamera(Transform parent)
        {
            var go = new GameObject("Stage camera");
            _t = go.transform; _t.SetParent(parent, false);
            Camera = go.AddComponent<Camera>();
            Camera.enabled = false; Camera.nearClipPlane = 0.2f; Camera.farClipPlane = 1500f; Camera.fieldOfView = 38f;
            Camera.gameObject.AddComponent<UniversalAdditionalCameraData>();
        }

        public void OnState(RunState s)
        {
            bool on = s == RunState.Title || s == RunState.Haul;
            if (on) { _haul = s == RunState.Haul; _lost = _haul && !HaulResult.Survived; _time = 0f; _fresh = true; Closeness = 0f; Active = true; }
            else if (Active) Release();
        }

        void Release()
        {
            Active = false; Camera.enabled = false;
            if (_borrowed != null) _borrowed.enabled = true;
            if (Links.Camera == Camera) Links.Camera = _borrowed;
            _borrowed = null;
        }

        void Borrow()
        {
            var main = Links.Camera;
            if (main == Camera) return;
            if (main == null) { Camera.enabled = true; return; }
            _borrowed = main;
            Camera.clearFlags = main.clearFlags; Camera.backgroundColor = main.backgroundColor; Camera.cullingMask = main.cullingMask;
            Camera.farClipPlane = main.farClipPlane; Camera.allowHDR = main.allowHDR; Camera.allowMSAA = main.allowMSAA; Camera.depth = main.depth + 1f;
            var from = main.GetUniversalAdditionalCameraData(); var to = Camera.GetUniversalAdditionalCameraData();
            to.renderPostProcessing = from.renderPostProcessing; to.antialiasing = from.antialiasing; to.antialiasingQuality = from.antialiasingQuality;
            to.volumeLayerMask = from.volumeLayerMask; to.volumeTrigger = null; to.renderShadows = from.renderShadows; to.dithering = from.dithering;
            to.requiresDepthOption = from.requiresDepthOption; to.requiresColorOption = from.requiresColorOption; to.stopNaN = from.stopNaN;
            LookSettings.Dress(Camera); // picks the same renderer and quality options as the game camera
            main.enabled = false;
            Camera.enabled = true;
            Links.Camera = Camera; // rain, sea and sky follow whichever camera is drawing
        }

        public void Tick(float dt)
        {
            if (!Active) return;
            Borrow();
            _time += dt;
            _up = _fresh ? ShipMotion.WorldUp : Vector3.Slerp(_up, ShipMotion.WorldUp, 1f - Mathf.Exp(-6f * dt));
            if (_lost) Lost(dt); else if (_haul) Haul(dt); else Title();
            _fresh = false;
        }

        /// Far off the port bow, drifting, with the ship low in frame so the logo has the sky.
        void Title()
        {
            float a = (-128f + 24f * Mathf.Sin(_time * 0.075f)) * Mathf.Deg2Rad;
            var flat = new Vector3(Mathf.Sin(a), 0f, -Mathf.Cos(a));
            var pos = flat * 27f + _up * 5.5f;
            var look = new Vector3(0f, 0f, 0f) + _up * 7.2f;
            Place(pos, look, 40f);
        }

        /// Swings to and fro on the seaward side of the raft, so the wreck is always behind it and never in the way.
        void Haul(float dt)
        {
            var raft = Links.Raft?.Transform;
            var c = raft != null ? raft.position : ShipLayout.RaftEnd;
            _centre = _fresh ? c : Vector3.Lerp(_centre, c, 1f - Mathf.Exp(-3.5f * dt));
            float a = (-90f + 58f * Mathf.Sin(_time * 0.21f - 0.7f)) * Mathf.Deg2Rad;
            var flat = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            float far = Mathf.Lerp(12f, 7.4f, Ease.InOut(_time / 2.4f)) - 0.9f * Closeness;
            Place(_centre + flat * far + _up * (2.7f + 1.6f * (1f - Ease.InOut(_time / 2.4f))), _centre - _up * 0.35f, 42f);
        }

        /// Nobody at the helm: high and still, drawing back while the raft gets smaller and the ship goes down behind it.
        void Lost(float dt)
        {
            var raft = Links.Raft?.Transform;
            var c = raft != null ? raft.position : ShipLayout.RaftEnd;
            _centre = _fresh ? c : Vector3.Lerp(_centre, c, 1f - Mathf.Exp(-1.5f * dt));
            float back = 15f + 13f * (1f - Mathf.Exp(-_time / 9f));
            var flat = new Vector3(Mathf.Sin(-62f * Mathf.Deg2Rad), 0f, Mathf.Cos(-62f * Mathf.Deg2Rad));
            Place(_centre + flat * back + _up * (back * 0.36f), _centre + _up * 1.5f, 42f);
        }

        void Place(Vector3 pos, Vector3 look, float fov)
        {
            float wet = ShipMotion.SeaDepth(pos) + 1.1f; // never let a crest swallow the lens
            if (wet > 0f) pos += _up * wet;
            _t.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos, _up));
            Camera.fieldOfView = fov;
        }
    }
}
