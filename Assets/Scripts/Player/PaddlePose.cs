using UnityEngine;

namespace Ahoy
{
    /// A body with its own way of paddling. With an oar or with bare hands, pulling or only kneeling there.
    public interface IPaddler { bool Paddles(bool oar); bool WithOar { set; } bool Stroking { set; } }

    /// <summary>
    /// Kneeling at the edge of the raft and pulling. The captain's own clips do it, and the oar goes where their hands take it.
    /// For a body without them it works on top of whatever the body's own clip is doing: down on the knees, the back
    /// into each stroke, and a paddle in both hands that goes in ahead, is drawn aft and comes out again. For either captain.
    /// Call after the body and the lean have been set for the frame.
    /// </summary>
    public sealed class PaddlePose
    {
        const float Pulling = 0.62f; // the share of a stroke the blade is in the water

        readonly Transform _pivot; readonly ICaptainBody _body; readonly Quaternion _restC = Quaternion.identity;
        Transform _paddle; bool _oar, _held; float _in, _phase, _still;
        /// 0 standing .. 1 kneeling.
        public float Weight => _in;
        /// How the carry bone is turned at rest, for others who hang things on it and are made later.
        internal Quaternion RestCarry => _restC;

        /// pivot: what the whole body hangs from, at the feet, +Z the way it faces.
        /// Make this while the body is still in its rest pose.
        public PaddlePose(Transform pivot, ICaptainBody body)
        {
            _pivot = pivot; _body = body;
            if (body.Carry != null) _restC = Quaternion.Inverse(Quaternion.Inverse(pivot.rotation) * body.Carry.rotation);
        }

        /// oar: a real one is aboard. Otherwise it's a bit of plank.
        public void Tick(in CaptainPose p, bool oar, float dt)
        {
            bool on = p.Act == BodyAct.Paddle;
            _in = Mathf.MoveTowards(_in, on ? 1f : 0f, dt * (on ? 5f : 7f));
            if (_in <= 0f) { if (_paddle != null && _paddle.gameObject.activeSelf) _paddle.gameObject.SetActive(false); return; }
            if (_body is IPaddler m && m.Paddles(oar)) { ByClip(m, p, on, oar, dt); return; }
            float k = Mathf.SmoothStep(0f, 1f, _in), side = p.ActLength < 0.5f ? 1f : -1f; // facing out over the edge, the bow is to the right of someone at the port side
            float reach = Reach(p.ActTime), deep = Deep(p.ActTime);
            // Down on the knees; reach towards the bow, then lean back into it.
            _pivot.localPosition += new Vector3(0f, -0.24f * k, 0f);
            _pivot.rotation *= Quaternion.Euler((13f + 7f * deep) * k, reach * side * 24f * k, -reach * side * 6f * k);

            if (_paddle == null || _oar != oar || _held) Make(oar);
            if (!_paddle.gameObject.activeSelf) _paddle.gameObject.SetActive(true);
            // Upright at the edge, the grip by the chest and the blade out over the side.
            var body = _pivot.parent;
            var grip = new Vector3(reach * side * 0.20f, Mathf.Lerp(1.12f, 0.98f, deep), 0.50f);
            var blade = new Vector3(reach * side * 0.62f, Mathf.Lerp(0.16f, -0.42f, deep), 0.92f);
            var along = (blade - grip).normalized;
            _paddle.SetPositionAndRotation(body.TransformPoint(grip), body.rotation * Quaternion.FromToRotation(Vector3.down, along));
            _paddle.localScale = Vector3.one * k;
        }

        void ByClip(IPaddler m, in CaptainPose p, bool on, bool oar, float dt)
        {
            // Kneeling with the oar held clear once no stroke has moved for a moment.
            _still = !on || p.ActTime != _phase ? 0f : _still + dt; _phase = p.ActTime;
            m.Stroking = _still < 0.12f && p.ActTime > 0f; m.WithOar = oar;
            if (!oar) { if (_paddle != null) _paddle.gameObject.SetActive(false); return; }
            if (_paddle == null || !_held)
            {
                Clear(_in); _held = true; _oar = true;
                _paddle = new GameObject("Paddle").transform; _paddle.SetParent(_pivot.parent, false);
                Art.Spawn("item_oar", _paddle, new Vector3(0.18f, 0.14f, 1.9f), new Color(0.6f, 0.44f, 0.27f));
            }
            // In their hands as they go down, and away as they get up.
            bool show = on ? _in > 0.35f : _in > 0.6f;
            if (_paddle.gameObject.activeSelf != show) _paddle.gameObject.SetActive(show);
            _paddle.localScale = Vector3.one * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 0.75f, _in));
            _paddle.SetPositionAndRotation(_body.Carry.position, _body.Carry.rotation * _restC);
        }

        /// 1 well forward .. -1 well aft. Quickly forward again once it's out of the water.
        static float Reach(float phase) => phase < Pulling ? Mathf.Cos(Mathf.PI * phase / Pulling) : -Mathf.Cos(Mathf.PI * (phase - Pulling) / (1f - Pulling));
        static float Deep(float phase) => phase < Pulling ? Mathf.Sin(Mathf.PI * phase / Pulling) : 0f;

        void Make(bool oar)
        {
            Clear(_in); _oar = oar; _held = false;
            _paddle = new GameObject("Paddle").transform; _paddle.SetParent(_pivot.parent, false);
            // Both models lie or stand their own way: the holder's down is the way the blade points.
            if (oar) { var g = Art.Spawn("item_oar", _paddle, new Vector3(0.18f, 0.14f, 1.9f), new Color(0.6f, 0.44f, 0.27f)); g.transform.localPosition = new Vector3(0f, -0.55f, 0f); g.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); }
            else { var g = Art.Spawn("sea_plank", _paddle, new Vector3(0.26f, 0.06f, 1.8f), new Color(0.6f, 0.44f, 0.27f)); g.transform.localPosition = new Vector3(0f, -0.5f, 0f); g.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); g.transform.localScale = new Vector3(0.7f, 0.7f, 0.8f); }
        }

        void Clear(float to) { Clear(); _in = to; }
        public void Clear() { if (_paddle != null) Object.Destroy(_paddle.gameObject); _paddle = null; _in = 0f; }
    }
}
