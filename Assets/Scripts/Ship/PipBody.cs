using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Ahoy
{
    public enum PipAct { Cling, Wave, Leap, Run, Sit, Cheer }

    /// <summary>
    /// Pip's looks. Plays the model's own clips through a playable mixer, or acts them out with simple shapes until
    /// the model is in the project.
    /// </summary>
    public sealed class PipBody
    {
        const float LeapTakeOff = 0.6f; // feet leave the ground at 0.63 s in the clip
        static readonly string[] Names = { "cling", "wave", "leap", "run", "sit", "cheer" };

        readonly Transform _root;
        PlayableGraph _graph;
        AnimationMixerPlayable _mixer;
        readonly AnimationClipPlayable[] _clips = new AnimationClipPlayable[Names.Length];
        readonly float[] _length = new float[Names.Length], _weight = new float[Names.Length];
        bool _animated;
        float _time;
        PipAct _act;

        // Stand-in joints
        Transform _body, _armL, _armR, _legL, _legR;

        public PipBody(Transform parent)
        {
            var prefab = Resources.Load<GameObject>("Models/Characters/pip");
            if (prefab != null)
            {
                _root = UnityEngine.Object.Instantiate(prefab, parent, false).transform;
                _root.name = "pip model";
                foreach (var r in _root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.updateWhenOffscreen = true;
                Animate(Resources.LoadAll<AnimationClip>("Models/Characters/pip"));
                return;
            }
            _root = new GameObject("pip (stand-in)").transform;
            _root.SetParent(parent, false);
            Shapes();
        }

        public void Dispose() { if (_graph.IsValid()) _graph.Destroy(); }

        void Animate(AnimationClip[] found)
        {
            var animator = _root.GetComponentInChildren<Animator>();
            if (animator == null) animator = _root.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = null;
            animator.applyRootMotion = false;
            _graph = PlayableGraph.Create("Pip");
            _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            _mixer = AnimationMixerPlayable.Create(_graph, Names.Length);
            foreach (var c in found)
            {
                if (c == null || c.legacy) continue;
                string name = c.name.Substring(c.name.LastIndexOf('|') + 1); // Blender exports "Armature|run"
                int i = Array.FindIndex(Names, n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase));
                if (i < 0 || _clips[i].IsValid()) continue;
                _clips[i] = AnimationClipPlayable.Create(_graph, c);
                _clips[i].SetApplyFootIK(false);
                _clips[i].SetSpeed(0d); // time is set by hand, so looping never depends on import settings
                _length[i] = Mathf.Max(0.01f, c.length);
                _graph.Connect(_clips[i], 0, _mixer, i);
                _animated = true;
            }
            AnimationPlayableOutput.Create(_graph, "Pip", animator).SetSourcePlayable(_mixer);
            _graph.Play();
            Snap(PipAct.Cling);
        }

        public void Snap(PipAct act)
        {
            _act = act; _time = 0f;
            for (int i = 0; i < _weight.Length; i++) _weight[i] = i == (int)act ? 1f : 0f;
        }

        /// `pace` scales the clip's speed. The leap plays once and holds; the rest go round.
        public void Tick(PipAct act, float pace, float dt)
        {
            // Every leap is already in the air when it starts, so the clip begins at the push-off, not the crouch before it.
            if (act != _act) { _act = act; _time = act == PipAct.Leap && _animated ? LeapTakeOff : 0f; }
            _time += dt * pace;
            if (_animated) Mix(dt);
            else if (_body != null) Pose(dt);
        }

        void Mix(float dt)
        {
            int now = (int)_act;
            if (!_clips[now].IsValid()) now = Mathf.Max(0, Array.FindIndex(_clips, c => c.IsValid()));
            float sum = 0f;
            for (int i = 0; i < _weight.Length; i++) { _weight[i] = Mathf.MoveTowards(_weight[i], i == now ? 1f : 0f, dt * 8f); if (_clips[i].IsValid()) sum += _weight[i]; }
            for (int i = 0; i < _weight.Length; i++) if (_clips[i].IsValid()) _mixer.SetInputWeight(i, sum > 0f ? _weight[i] / sum : i == now ? 1f : 0f);
            _clips[now].SetTime(_act == PipAct.Leap ? Mathf.Min(_time, _length[now] - 0.001f) : Mathf.Repeat(_time, _length[now]));
        }

        // ------------------------------------------------------------------ stand-in

        void Shapes()
        {
            Color coat = new Color(0.85f, 0.4f, 0.2f), skin = new Color(0.93f, 0.7f, 0.52f), hair = new Color(0.8f, 0.36f, 0.14f), dark = new Color(0.2f, 0.24f, 0.34f), white = new Color(0.95f, 0.93f, 0.88f);
            _body = Joint("body", _root, new Vector3(0f, 0.5f, 0f));
            Part(PrimitiveType.Capsule, _body, coat, new Vector3(0f, 0.22f, 0f), new Vector3(0.36f, 0.28f, 0.28f));
            Part(PrimitiveType.Sphere, _body, skin, new Vector3(0f, 0.72f, 0f), new Vector3(0.44f, 0.46f, 0.42f));
            Part(PrimitiveType.Sphere, _body, hair, new Vector3(0f, 0.82f, -0.05f), new Vector3(0.48f, 0.4f, 0.44f));
            foreach (float s in new[] { -1f, 1f })
            {
                Part(PrimitiveType.Sphere, _body, white, new Vector3(0.09f * s, 0.75f, 0.17f), new Vector3(0.11f, 0.12f, 0.08f));
                Part(PrimitiveType.Sphere, _body, dark, new Vector3(0.09f * s, 0.75f, 0.2f), new Vector3(0.05f, 0.06f, 0.04f));
            }
            _armL = Limb(new Vector3(-0.2f, 0.4f, 0f), _body, coat, skin, 0.36f);
            _armR = Limb(new Vector3(0.2f, 0.4f, 0f), _body, coat, skin, 0.36f);
            _legL = Limb(new Vector3(-0.1f, 0.5f, 0f), _root, dark, dark, 0.44f);
            _legR = Limb(new Vector3(0.1f, 0.5f, 0f), _root, dark, dark, 0.44f);
        }

        static Transform Limb(Vector3 at, Transform parent, Color sleeve, Color end, float length)
        {
            var j = Joint("limb", parent, at);
            Part(PrimitiveType.Capsule, j, sleeve, new Vector3(0f, -length * 0.5f, 0f), new Vector3(0.12f, length * 0.5f, 0.12f));
            Part(PrimitiveType.Sphere, j, end, new Vector3(0f, -length, 0.02f), new Vector3(0.13f, 0.12f, 0.15f));
            return j;
        }

        static Transform Joint(string name, Transform parent, Vector3 at)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            return t;
        }

        static readonly Dictionary<Color, Material> Paints = new Dictionary<Color, Material>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Paints.Clear();

        static void Part(PrimitiveType shape, Transform parent, Color tint, Vector3 at, Vector3 size)
        {
            var g = GameObject.CreatePrimitive(shape);
            var c = g.GetComponent<Collider>();
            c.enabled = false;
            UnityEngine.Object.Destroy(c);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = at;
            g.transform.localScale = size;
            if (!Paints.TryGetValue(tint, out var m) || m == null) Paints[tint] = m = Art.Paint(tint);
            g.GetComponent<Renderer>().sharedMaterial = m;
        }

        void Pose(float dt)
        {
            float t = _time, al = 0f, ar = 0f, ll = 0f, lr = 0f, lean = 0f, drop = 0f, side = 0f;
            switch (_act)
            {
                case PipAct.Cling: al = ar = -80f; ll = -35f; lr = -20f; lean = 4f + 2f * Mathf.Sin(t * 3f); break;
                case PipAct.Wave: al = -80f; ar = -170f; side = 28f * Mathf.Sin(t * 9f); ll = -30f; lr = -10f; break;
                case PipAct.Leap: al = ar = -165f; ll = 25f; lr = -40f; lean = 18f; break;
                case PipAct.Run: { float s = Mathf.Sin(t * 13f); al = 55f * s; ar = -55f * s; ll = -48f * s; lr = 48f * s; lean = 12f; drop = 0.05f * Mathf.Abs(Mathf.Cos(t * 13f)); break; }
                case PipAct.Sit: al = ar = -25f; ll = lr = -85f; drop = -0.38f; lean = 3f * Mathf.Sin(t * 2f); break;
                case PipAct.Cheer: al = ar = -165f + 18f * Mathf.Sin(t * 10f); drop = 0.1f * Mathf.Abs(Mathf.Sin(t * 7f)); break;
            }
            float k = 1f - Mathf.Exp(-16f * dt);
            Bend(_armL, al, 0f, k); Bend(_armR, ar, side, k); Bend(_legL, ll, 0f, k); Bend(_legR, lr, 0f, k); Bend(_body, lean, 0f, k);
            _body.localPosition = Vector3.Lerp(_body.localPosition, new Vector3(0f, 0.5f + drop, 0f), k);
            _legL.localPosition = Vector3.Lerp(_legL.localPosition, new Vector3(-0.1f, 0.5f + drop, 0f), k);
            _legR.localPosition = Vector3.Lerp(_legR.localPosition, new Vector3(0.1f, 0.5f + drop, 0f), k);
        }

        static void Bend(Transform j, float x, float z, float k) => j.localRotation = Quaternion.Slerp(j.localRotation, Quaternion.Euler(x, 0f, z), k);
    }
}
