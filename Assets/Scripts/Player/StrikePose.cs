using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// A blow, made in code on top of whatever the body's clip is doing, for either captain: drawn back, landed at StrikeRules.Contact, and down again.
    /// The hands and the thing in them are moved by one and the same motion, so they can't come apart. Call after the body and the lean, every frame.
    /// </summary>
    public sealed class StrikePose
    {
        readonly Transform _pivot; readonly EatPose.Arm _right, _left; readonly Transform _thigh, _shin;
        float _in, _time; SwingKind _kind; bool _both, _useLeft; Vector3 _about, _move; Quaternion _turn = Quaternion.identity;

        public StrikePose(Transform pivot, ICaptainBody body)
        {
            _pivot = pivot; _right = EatPose.Find(body.HandR); _left = EatPose.Find(body.HandL); _thigh = Named(body.Root, "thigh_r"); _shin = Named(body.Root, "shin_r");
        }
        static Transform Named(Transform t, string end)
        {
            if (t == null) return null; if (t.name.ToLowerInvariant().Replace('.', '_').EndsWith(end, System.StringComparison.Ordinal)) return t;
            for (int i = 0; i < t.childCount; i++) { var f = Named(t.GetChild(i), end); if (f != null) return f; }
            return null;
        }

        // Drawn back and landed: forward, up, and the tip's way down in degrees. The body leans with it.
        static void Shape(SwingKind k, out Vector2 back, out float backTip, out Vector2 hit, out float hitTip, out float lean, out float twist)
        {
            switch (k)
            {
                case SwingKind.Slash: back = new Vector2(-0.10f, 0.34f); backTip = -75f; hit = new Vector2(0.30f, 0.05f); hitTip = 55f; lean = 14f; twist = 28f; break;
                case SwingKind.Stab: back = new Vector2(-0.20f, 0.10f); backTip = 10f; hit = new Vector2(0.30f, -0.02f); hitTip = 22f; lean = 14f; twist = 10f; break;
                case SwingKind.Beat: back = new Vector2(-0.10f, 0.30f); backTip = -38f; hit = new Vector2(0.24f, 0f); hitTip = 26f; lean = 14f; twist = 8f; break;
                case SwingKind.Shove: back = new Vector2(-0.12f, 0.06f); backTip = -8f; hit = new Vector2(0.38f, 0.02f); hitTip = 10f; lean = 14f; twist = 12f; break;
                default: back = hit = Vector2.zero; backTip = hitTip = 0f; lean = -12f; twist = 0f; break;
            }
        }

        /// left: what they strike with is in the left hand.
        public void Tick(in CaptainPose p, bool left, float dt)
        {
            bool on = p.Act == BodyAct.Strike; if (on) { _kind = (SwingKind)Mathf.Clamp(Mathf.RoundToInt(p.ActLength), 0, (int)SwingKind.Beat); _both = p.TwoHanded; _useLeft = left && !_both; _time = p.ActTime; } else _time += dt;
            _in = Mathf.MoveTowards(_in, on ? 1f : 0f, dt * (on ? 30f : 8f)); if (_in <= 0f) { _move = Vector3.zero; _turn = Quaternion.identity; return; }

            Shape(_kind, out var back, out float backTip, out var hit, out float hitTip, out float lean, out float twist); const float Drawn = 0.06f;
            // Slowly back, fast through, a moment there, and down.
            float draw = Mathf.SmoothStep(0f, 1f, _time / Drawn), go = Mathf.Clamp01((_time - Drawn) / (StrikeRules.Contact - Drawn)); go *= go; float rest = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(StrikeRules.Contact + 0.06f, StrikeRules.Seconds, _time));
            float k = _in * rest; var at = Vector2.Lerp(back * draw, hit, go) * k; float tip = Mathf.Lerp(backTip * draw, hitTip, go) * k, through = (go - 0.4f * draw * (1f - go)) * k;
            float side = _useLeft ? 1f : -1f; _pivot.rotation *= Quaternion.Euler(lean * through, twist * side * through, 0f);

            if (_kind == SwingKind.Boot) { Kick(through); _move = Vector3.zero; _turn = Quaternion.identity; return; }
            var hand = _useLeft ? _left : _right; _about = _both && _right.Hand != null && _left.Hand != null ? (_right.Hand.position + _left.Hand.position) * 0.5f : hand.Hand != null ? hand.Hand.position : _pivot.position + _pivot.up;
            // Long things are carried slantwise; for the blow the tip comes round to the front.
            float round = _both ? -24f * Mathf.Max(draw * 0.5f, go) * k : 0f; _move = _pivot.forward * at.x + _pivot.up * at.y; _turn = Quaternion.AngleAxis(round, _pivot.up) * Quaternion.AngleAxis(tip, _pivot.right);
            if (_both) { Bring(_right, 1f); Bring(_left, -1f); } else Bring(hand, _useLeft ? -1f : 1f);
        }

        void Bring(in EatPose.Arm a, float side) { if (a.Whole) EatPose.Bend(a, _about + _turn * (a.Hand.position - _about) + _move, _pivot.right * (0.7f * side) - _pivot.up * 0.6f - _pivot.forward * 0.2f); }

        /// The right boot, up and out over the edge.
        void Kick(float k)
        {
            if (_thigh == null || _shin == null) return; float up = Mathf.Max(0f, k);
            _thigh.rotation = Quaternion.AngleAxis(-82f * up, _pivot.right) * _thigh.rotation; _shin.rotation = Quaternion.AngleAxis(12f * up, _pivot.right) * _shin.rotation;
        }

        /// What they strike with, once it has been put where the hands were.
        public void Hold(Transform thing)
        {
            if (thing == null || _in <= 0f || _kind == SwingKind.Boot) return;
            // Follow has put it at the hand, which has moved already: only the turn is left. In both arms it hangs from the body, and gets all of it.
            if (_both) thing.position = _about + _turn * (thing.position - _about) + _move; thing.rotation = _turn * thing.rotation;
        }
    }
}
