using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// Eating and drinking: a hand goes out to the fruit, the food or the water, comes to the mouth, two bites or two swallows, and down again.
    /// Made in code on top of whatever the body's clip is doing, for either captain. Call after the body, the lean and the paddle, every frame.
    /// </summary>
    public sealed class EatPose
    {
        /// What it is, sent as the act's length.
        public const float Fruit = 0f, Biscuit = 1f, Spring = 2f, Cask = 3f, Lime = 4f, /* the thing itself, already in the hand that brings it up, or in both arms */ Held = 5f,
            /* with Eat, a shell that is shut: both hands strain at it, then the teeth, and it stays shut. The same number as the cask, which is only drunk from */ Shut = 3f;
        public const float Seconds = 1.5f, Taken = 0.3f, First = 0.72f, Second = 1.08f; const float Leave = 1.2f, Swallowed = 1.2f;
        /// From a fruit's stalk down to its middle.
        public const float Middle = 0.1f;

        readonly Transform _pivot; readonly ICaptainBody _body; readonly Arm _right, _left; readonly Transform _mouthL, _mouthR;
        float _in, _last = -1f; Vector3 _from; GameObject _thing, _bitten; float _kind = -1f; bool _useLeft;

        internal struct Arm { public Transform Upper, Fore, Hand; public bool Whole => Upper != null && Fore != null && Hand != null; }

        public EatPose(Transform pivot, ICaptainBody body)
        {
            _pivot = pivot; _body = body; _right = Find(body.HandR); _left = Find(body.HandL); _mouthL = Named(body.Root, "mouth_l"); _mouthR = Named(body.Root, "mouth_r");
        }

        internal static Arm Find(Transform hand)
        {
            var a = new Arm { Hand = hand };
            for (var t = hand != null ? hand.parent : null; t != null; t = t.parent)
            {
                var n = t.name.ToLowerInvariant().Replace('.', '_'); if (a.Fore == null && n.Contains("forearm") && !n.Contains("twist")) a.Fore = t; else if (n.Contains("upper_arm")) { a.Upper = t; break; }
            }
            return a;
        }
        static Transform Named(Transform t, string end)
        {
            if (t.name.ToLowerInvariant().Replace('.', '_').EndsWith(end, System.StringComparison.Ordinal)) return t;
            for (int i = 0; i < t.childCount; i++) { var f = Named(t.GetChild(i), end); if (f != null) return f; }
            return null;
        }

        Vector3 Mouth => _mouthL != null && _mouthR != null ? (_mouthL.position + _mouthR.position) * 0.5f + _pivot.forward * 0.02f : _body.Head != null ? _body.Head.position + _pivot.rotation * new Vector3(0f, 0.12f, 0.17f) : _pivot.position + _pivot.rotation * new Vector3(0f, 1.2f, 0.18f);

        /// The thing itself is in the hand, not a mouthful of it.
        public static bool InHand(BodyAct act, float kind) => (act == BodyAct.Eat || act == BodyAct.Drink) && (kind == Held || act == BodyAct.Eat && kind == Shut);

        /// at: what the hand goes to, in the world. left: the right hand has something in it already.
        public void Tick(in CaptainPose p, Vector3 at, bool left, float dt)
        {
            bool on = p.Act == BodyAct.Eat || p.Act == BodyAct.Drink; if (on) { _held = InHand(p.Act, p.ActLength); _shut = p.Act == BodyAct.Eat && p.ActLength == Shut; _both = p.TwoHanded; } _lift = 0f; float t = on ? p.ActTime : _last;
            _in = Mathf.MoveTowards(_in, on && t < Seconds - 0.25f ? 1f : 0f, dt * (on ? 7f : 5f));
            if (on)
            {
                if (_last < 0f || t < _last) { _useLeft = left && _left.Whole; _from = _held ? (_useLeft ? _left : _right).Whole ? (_useLeft ? _left : _right).Hand.position : _pivot.position + _pivot.up : at; Show(p); }
                // The friend's fruit may be known a moment after their hand has set out.
                if (t < Taken && !_held) _from = Vector3.MoveTowards(_from, at, dt * 6f);
                Heard(p, _last, t); _last = t;
            }
            else if (_last >= 0f) { Hide(); if (_in <= 0f) _last = -1f; }
            if (_in <= 0f) return;

            float k = Mathf.SmoothStep(0f, 1f, _in), up = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Taken, First - 0.12f, t)), down = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Leave, Seconds, t));
            // The back goes into the reach, more of it the lower it is.
            var l = Quaternion.Inverse(_pivot.rotation) * (_from - _pivot.position); float low = _held ? 0f : Mathf.InverseLerp(1.0f, 0.3f, l.y);
            _lift = up * (1f - down) * k;
            float bend = (_held ? 0f : 8f + 34f * low) * (1f - up) - 6f * up * (1f - down); _pivot.localPosition += new Vector3(0f, -0.16f * low * (1f - up) * k, 0f); _pivot.rotation *= Quaternion.Euler(bend * k, 0f, 0f);

            if (_held && _both) return; // the arms stay round it, and Tip does the rest
            var arm = _useLeft ? _left : _right; if (!arm.Whole) return;
            if (_shut) { Strain(arm, t, up, down, k); return; }
            if (_held) _from = arm.Hand.position;
            var mouth = Mouth - _pivot.up * 0.05f + _pivot.forward * ((_held ? 0.14f : 0.06f) - 0.03f * Bite(t)); var rest = arm.Hand.position; var there = _from - (_from - arm.Upper.position).normalized * 0.08f; // the wrist, so that the palm is at it
            var to = Vector3.Lerp(Vector3.Lerp(there, mouth, up), rest, down);
            to = Vector3.Lerp(rest, to, k); var bow = _pivot.right * (_useLeft ? -0.8f : 0.8f) - _pivot.up * 0.7f - _pivot.forward * 0.2f; Bend(arm, to, bow);

            if (_thing == null) return;
            if (t >= Swallowed) { Hide(); return; }
            bool held = t >= Taken - 0.05f, bit = _bitten != null && t >= First; var now = bit ? _bitten : _thing;
            if (_thing.activeSelf != (held && !bit)) _thing.SetActive(held && !bit); if (_bitten != null && _bitten.activeSelf != (held && bit)) _bitten.SetActive(held && bit); if (!held) return;
            var palm = arm.Hand.position + (arm.Hand.position - arm.Fore.position).normalized * 0.07f; float size = t < First ? 1f : t < Second ? (bit ? 1f : 0.78f) : (bit ? 0.72f : 0.5f);
            // Off its stalk and into the palm, not there from one frame to the next. The bite is on the side of the mouth.
            float hang = _bitten != null ? Middle * size : 0f; var middle = Vector3.Lerp(_from, palm + _pivot.up * 0.05f, Mathf.InverseLerp(Taken - 0.05f, Taken + 0.1f, t));
            now.transform.SetPositionAndRotation(middle + _pivot.up * hang, _pivot.rotation * Quaternion.Euler(0f, 180f, 0f)); now.transform.localScale = Vector3.one * size;
        }

        /// Before the chest, the other hand at it as well if there is nothing in that; then between the teeth; then a look at it, and a shake of the head.
        void Strain(in Arm arm, float t, float up, float down, float k)
        {
            var other = _useLeft ? _right : _left; float side = _useLeft ? -1f : 1f, teeth = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.86f, 1.02f, t)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.12f, 1.24f, t))), pull = Mathf.InverseLerp(0.5f, 0.6f, t) * (1f - Mathf.InverseLerp(0.8f, 0.88f, t));
            Vector3 right = _pivot.right, ahead = _pivot.forward, chest = _pivot.position + _pivot.up * 0.98f + ahead * 0.36f, mouth = Mouth - _pivot.up * 0.05f + ahead * 0.1f; float shiver = Mathf.Sin(t * 74f) * 0.008f * pull;
            var mid = Vector3.Lerp(chest, mouth, teeth) + _pivot.up * shiver; _pivot.rotation *= Quaternion.Euler(9f * pull * k, 0f, 0f);
            Bend(arm, Vector3.Lerp(arm.Hand.position, Vector3.Lerp(mid + right * (0.05f * side), arm.Hand.position, down), up * k), right * (0.9f * side) - _pivot.up * 0.4f);
            if (OtherFree && other.Whole) { float with = up * k * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.86f, 1f, t))); Bend(other, Vector3.Lerp(other.Hand.position, mid - right * ((0.06f + 0.02f * pull) * side), with), right * (-0.9f * side) - _pivot.up * 0.4f); }
            if (_body.Head != null) _body.Head.rotation = Quaternion.AngleAxis(Mathf.Sin(Mathf.InverseLerp(1.14f, Seconds, t) * Mathf.PI * 3f) * 16f * k, _pivot.up) * _body.Head.rotation;
        }

        bool _held, _both, _shut; float _lift;
        /// Nothing in the hand they don't eat with.
        public bool OtherFree;
        /// Which thing it comes out of, when that is in their hands: only for how it sounds.
        public string Of;
        /// The friend is heard more quietly.
        public float Loud = 1f;
        /// The cask, jug or tin at their mouth, once it has been put where the hands are: tipped, and in both arms brought up as well.
        public void Tip(Transform thing)
        {
            if (!_held || _shut || _lift <= 0f || thing == null) return;
            var right = _pivot.right; if (_both) thing.position += (_pivot.up * 0.34f - _pivot.forward * 0.02f) * _lift;
            var about = _both ? thing.position + _pivot.up * 0.4f : thing.position; var turn = Quaternion.AngleAxis(-(_both ? 62f : 70f) * _lift, right);
            thing.SetPositionAndRotation(about + turn * (thing.position - about), turn * thing.rotation);
        }

        /// 1 as the teeth close.
        static float Bite(float t) => Mathf.Max(0f, 1f - Mathf.Abs(t - First) / 0.09f) + Mathf.Max(0f, 1f - Mathf.Abs(t - Second) / 0.09f);

        void Heard(in CaptainPose p, float was, float now)
        {
            bool At(float t) => was < t && now >= t && now - t < 0.3f; bool wet = p.Act == BodyAct.Drink;
            if (At(Taken)) { if (_held) Sfx.PlayAt("grab", _from, 0.35f * Loud); else if (wet) { Sfx.PlayAt("splash_small", _from, 0.35f * Loud); Fx.Splash(_from, 0.15f); } else Sfx.PlayAt("grab", _from, 0.6f * Loud); }
            if (_shut) { if (At(First)) Sfx.PlayAt("grab", _from, 0.5f * Loud); if (At(Second)) Sfx.PlayAt("step_rock", Mouth, 0.6f * Loud); return; }
            if (!At(First) && !At(Second)) return;
            var m = Mouth; bool rum = wet && _held && Of == "rum", dry = !wet && (p.ActLength == Biscuit || _held && Of == "hardtack"); if (!rum || At(First)) Sfx.PlayAt(rum ? "swig" : wet ? "gulp" : dry ? "crunch" : "bite", m, 0.9f * Loud); if (wet) Fx.Splash(m - _pivot.up * 0.1f, 0.15f); else Fx.Puff(m, 0.12f, p.ActLength == Biscuit ? new Color(0.85f, 0.7f, 0.45f, 0.5f) : new Color(1f, 0.6f, 0.2f, 0.5f));
        }

        void Show(in CaptainPose p)
        {
            if (p.Act == BodyAct.Drink || InHand(p.Act, p.ActLength)) { Clear(); return; } // out of the hollow of the hand
            if (_thing == null || _kind != p.ActLength)
            {
                Clear(); _kind = p.ActLength; _thing = new GameObject("bite to eat"); _thing.transform.SetParent(_pivot.parent, false);
                if (_kind == Biscuit) Art.Spawn("biscuit", _thing.transform, new Vector3(0.09f, 0.025f, 0.09f), new Color(0.84f, 0.66f, 0.4f));
                else if (_kind == Lime) Art.Spawn("lime", _thing.transform, new Vector3(0.07f, 0.07f, 0.07f), new Color(0.56f, 0.75f, 0.25f));
                else
                {
                    Art.Spawn("isle_fruit", _thing.transform, new Vector3(0.2f, 0.2f, 0.2f), new Color(0.94f, 0.48f, 0.12f));
                    _bitten = new GameObject("bitten"); _bitten.transform.SetParent(_pivot.parent, false); Art.Spawn("isle_fruit_bitten", _bitten.transform, new Vector3(0.2f, 0.2f, 0.2f), new Color(0.94f, 0.48f, 0.12f)); _bitten.SetActive(false);
                }
            }
            _thing.SetActive(false);
        }
        void Hide() { if (_thing != null && _thing.activeSelf) _thing.SetActive(false); if (_bitten != null && _bitten.activeSelf) _bitten.SetActive(false); }
        public void Clear() { if (_thing != null) Object.Destroy(_thing); if (_bitten != null) Object.Destroy(_bitten); _thing = _bitten = null; _kind = -1f; }

        /// Two bones to a place, the elbow towards bow. What it can't reach it points at.
        internal static void Bend(in Arm a, Vector3 to, Vector3 bow)
        {
            Vector3 s = a.Upper.position, e = a.Fore.position, h = a.Hand.position, d = to - s; float l1 = (e - s).magnitude, l2 = (h - e).magnitude, l = Mathf.Clamp(d.magnitude, Mathf.Abs(l1 - l2) + 0.01f, (l1 + l2) * 0.995f);
            if (l1 < 1e-4f || l2 < 1e-4f || d.sqrMagnitude < 1e-8f) return; d.Normalize();
            float along = (l1 * l1 - l2 * l2 + l * l) / (2f * l), aside = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - along * along)); bow -= d * Vector3.Dot(bow, d); if (bow.sqrMagnitude < 1e-6f) return;
            var elbow = s + d * along + bow.normalized * aside; var wrist = s + d * l; var turn = a.Hand.rotation;
            a.Upper.rotation = Quaternion.FromToRotation(e - s, elbow - s) * a.Upper.rotation; a.Fore.rotation = Quaternion.FromToRotation(a.Hand.position - a.Fore.position, wrist - a.Fore.position) * a.Fore.rotation; a.Hand.rotation = Quaternion.Slerp(turn, a.Hand.rotation, 0.7f);
        }
    }
}
