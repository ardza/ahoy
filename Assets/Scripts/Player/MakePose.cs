using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// Both hands brought together in front, and at work: for either captain, on top of whatever the body's clip is doing. Eager: a small turn of the hands towards what
    /// would fit, and nothing more. Call after the body and the lean and before what is carried is put in the hands, every frame.
    /// </summary>
    public sealed class MakePose
    {
        const float Beat = 0.62f;
        readonly Transform _pivot; readonly EatPose.Arm _right, _left; float _in, _hint, _time, _low, _read; Vector3 _at; GameObject _book;

        public MakePose(Transform pivot, ICaptainBody body) { _pivot = pivot; _right = EatPose.Find(body.HandR); _left = EatPose.Find(body.HandL); }

        /// at: the other part, in the world. eager: it would fit.
        public void Tick(in CaptainPose p, Vector3 at, bool eager, float dt)
        {
            bool on = p.Act == BodyAct.Make; _in = Mathf.MoveTowards(_in, on ? 1f : 0f, dt * (on ? 5f : 6f)); _hint = Mathf.MoveTowards(_hint, eager && !on ? 1f : 0f, dt * 3f);
            if (on) { _time = p.ActTime; _at = at; _low = Mathf.MoveTowards(_low, p.ActLength > 0.5f ? 1f : 0f, dt * 4f); } else { _time += dt; if (eager) _at = at; }
            Read(p, dt); if (_in <= 0f && _hint <= 0f) return;
            float k = Mathf.SmoothStep(0f, 1f, _in), h = Mathf.SmoothStep(0f, 1f, _hint) * (1f - k), beat = Mathf.Sin(_time / Beat * 2f * Mathf.PI), pull = Mathf.Cos(_time / Beat * 2f * Mathf.PI);
            _pivot.rotation *= Quaternion.Euler((6f + 22f * _low) * k + 2f * beat * k + 3f * h, 2.5f * pull * k, 0f); _pivot.localPosition += Vector3.up * (-0.10f * _low * k);

            // Where the work is: before the chest, or lower and further out if the other part lies there.
            var work = _pivot.position + _pivot.rotation * new Vector3(0f, Mathf.Lerp(0.98f, 0.72f, _low), Mathf.Lerp(0.34f, 0.44f, _low)); var there = _at - work; if (there.sqrMagnitude > 0.0001f) work += Vector3.ClampMagnitude(there, 0.12f);
            if (p.TwoHanded) return; // the arms stay round it, and lean with the back
            Bring(_right, work + _pivot.rotation * new Vector3(0.07f + 0.045f * Mathf.Abs(pull), 0.035f * beat, 0.02f * pull), 1f, k + 0.16f * h);
            Bring(_left, work + _pivot.rotation * new Vector3(-0.07f - 0.045f * Mathf.Abs(pull), -0.035f * beat, -0.02f * pull), -1f, k + 0.16f * h);
        }

        /// The notebook, held open in front of them, with the head bent over it by a little.
        void Read(in CaptainPose p, float dt)
        {
            bool on = p.Act == BodyAct.Read; _read = Mathf.MoveTowards(_read, on ? 1f : 0f, dt * 5f); if (_book != null) _book.SetActive(_read > 0.3f && !p.TwoHanded); if (_read <= 0f) return; if (p.TwoHanded) return;
            float k = Mathf.SmoothStep(0f, 1f, _read); _pivot.rotation *= Quaternion.Euler(5f * k, 0f, 0f); var at = _pivot.position + _pivot.rotation * new Vector3(0f, 1.02f, 0.36f); var turn = _pivot.rotation * Quaternion.Euler(-38f, 0f, 0f);
            Bring(_right, at + turn * new Vector3(0.13f, -0.015f, -0.03f), 1f, k); Bring(_left, at + turn * new Vector3(-0.13f, -0.015f, -0.03f), -1f, k); if (_read <= 0.3f) return;
            if (_book == null)
            {
                _book = new GameObject("notebook"); _book.transform.SetParent(_pivot, false);
                if (Art.Has("loose_notebook")) Art.Spawn("loose_notebook", _book.transform, new Vector3(0.3f, 0.04f, 0.22f), new Color(0.92f, 0.85f, 0.70f));
                else for (int i = -1; i <= 1; i += 2) for (int j = 0; j < 2; j++) { var g = Art.Spawn("notebook_half", _book.transform, j == 0 ? new Vector3(0.145f, 0.012f, 0.21f) : new Vector3(0.13f, 0.018f, 0.19f), j == 0 ? new Color(0.44f, 0.27f, 0.17f) : new Color(0.92f, 0.85f, 0.70f)).transform; g.localRotation = Quaternion.Euler(0f, 0f, i * 9f); g.localPosition = new Vector3(i * 0.07f, 0.011f + j * 0.013f, 0f); foreach (var c in g.GetComponentsInChildren<Collider>()) Object.Destroy(c); }
            }
            _book.transform.SetPositionAndRotation(at, turn); _book.SetActive(true);
        }

        void Bring(in EatPose.Arm a, Vector3 to, float side, float k)
        {
            if (!a.Whole || k <= 0.001f) return; EatPose.Bend(a, Vector3.Lerp(a.Hand.position, to, k), _pivot.right * (0.8f * side) - _pivot.up * 0.7f - _pivot.forward * 0.2f);
        }
    }
}
