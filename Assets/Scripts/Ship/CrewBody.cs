using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Ahoy
{
    /// The clips the crew have between them, by name. Nobody needs every one.
    public enum CrewAct { Cling, Wave, Leap, Run, Sit, Cheer, Work, Turn, Down, Swim, Refuse, Haul, Jig, Smooth, GiveUp, /* walking with something in their arms */ Carry, /* both arms out, and drawing something in to the chest */ Take, /* Pip, about his pillow: PipSad */ SadStart, Sad, SadEnd, SadLeftStart, SadLeft, SadLeftEnd }

    /// <summary>What sets one of them apart to look at: the model, and the simple shapes that stand in until there is one.</summary>
    public sealed class CrewLook
    {
        public string Model;
        /// Ground speed the run clip is made for, or 0 to play it at its own pace.
        public float RunSpeed, SwimSpeed;
        /// The same for carrying one end of something, going backwards.
        public float HaulSpeed = 2.2f;
        /// The same for walking with something in their arms.
        public float CarrySpeed = 3.2f;
        /// Pump strokes in one round of the work clip, and how far into each the sound of it starts.
        public int Strokes; public float StrokeAt;
        // The stand-in. Hip is the length of the legs; the rest are sizes and places above the hip.
        public float Hip = 0.5f, Arm = 0.36f, Thick = 0.12f, Shoulder = 0.2f, ShoulderUp = 0.4f, Feet = 0.1f, Head = 0.72f, Stoop, Swing = 48f, Beat = 13f;
        public Vector3 Torso = new Vector3(0.36f, 0.28f, 0.28f), Skull = new Vector3(0.44f, 0.46f, 0.42f);
        public Color Coat, Skin, Hair, Legs;
        public Action<Transform> Extras;

        public static readonly CrewLook Oda = new CrewLook
        {
            Model = "oda", Strokes = 2, StrokeAt = 0.12f, RunSpeed = 5.2f, SwimSpeed = 2.6f, Hip = 0.72f, Arm = 0.58f, Thick = 0.19f, Shoulder = 0.35f, ShoulderUp = 0.56f, Feet = 0.17f, Head = 0.82f, Beat = 14f,
            Torso = new Vector3(0.66f, 0.4f, 0.48f), Skull = new Vector3(0.42f, 0.44f, 0.42f),
            Coat = new Color(0.9f, 0.76f, 0.45f), Skin = new Color(0.52f, 0.3f, 0.19f), Hair = new Color(0.17f, 0.11f, 0.09f), Legs = new Color(0.28f, 0.33f, 0.44f),
            Extras = b =>
            {
                var apron = new Color(0.55f, 0.28f, 0.16f);
                CrewBody.Part(PrimitiveType.Cube, b, apron, new Vector3(0f, 0.16f, 0.2f), new Vector3(0.46f, 0.52f, 0.12f));
                CrewBody.Part(PrimitiveType.Capsule, b, new Color(0.24f, 0.15f, 0.1f), new Vector3(0f, 0.04f, 0f), new Vector3(0.7f, 0.05f, 0.52f)); // belt
                CrewBody.Part(PrimitiveType.Cube, b, new Color(0.56f, 0.58f, 0.61f), new Vector3(0.33f, -0.08f, 0.05f), new Vector3(0.07f, 0.24f, 0.07f)); // hammer
            },
        };

        public static readonly CrewLook Doc = new CrewLook
        {
            Model = "doc", RunSpeed = 3.3f, SwimSpeed = 2.1f, Hip = 0.92f, Arm = 0.62f, Thick = 0.12f, Shoulder = 0.23f, ShoulderUp = 0.6f, Feet = 0.1f, Head = 0.86f, Stoop = 12f, Swing = 28f, Beat = 11.5f,
            Torso = new Vector3(0.4f, 0.42f, 0.3f), Skull = new Vector3(0.34f, 0.42f, 0.36f),
            Coat = new Color(0.17f, 0.3f, 0.34f), Skin = new Color(0.88f, 0.68f, 0.55f), Hair = new Color(0.86f, 0.85f, 0.82f), Legs = new Color(0.25f, 0.22f, 0.22f),
            Extras = b =>
            {
                var brass = new Color(0.85f, 0.65f, 0.28f);
                foreach (float s in new[] { -1f, 1f }) CrewBody.Part(PrimitiveType.Sphere, b, brass, new Vector3(0.08f * s, 0.87f, 0.18f), new Vector3(0.11f, 0.11f, 0.03f));
                CrewBody.Part(PrimitiveType.Capsule, b, new Color(0.17f, 0.3f, 0.34f), new Vector3(0f, -0.12f, -0.04f), new Vector3(0.38f, 0.26f, 0.26f)); // coat tails
            },
        };
    }

    /// <summary>
    /// How one of the crew looks. Plays the model's own clips through a playable mixer, or acts them out with simple shapes
    /// until the model is in the project. A clip the model hasn't got is replaced by the nearest one it has.
    /// </summary>
    public sealed class CrewBody
    {
        const float LeapTakeOff = 0.6f; // feet leave the ground at 0.63 s in the clip
        static readonly string[] Names = { "cling", "wave", "leap", "run", "sit", "cheer", "work", "turn", "down", "swim", "refuse", "haul", "emote_jig", "emote_smooth", "giveup", "carry", "take", "sad_start", "sad", "sad_end", "sad_left_start", "sad_left", "sad_left_end" };
        /// What to show instead, by CrewAct.
        static readonly CrewAct[] Instead = { CrewAct.Work, CrewAct.Cheer, CrewAct.Run, CrewAct.Turn, CrewAct.Down, CrewAct.Sit, CrewAct.Turn, CrewAct.Run, CrewAct.Sit, CrewAct.Run, CrewAct.Work, CrewAct.Run, CrewAct.Cheer, CrewAct.Cheer, CrewAct.Turn, CrewAct.Run, CrewAct.Turn, CrewAct.Sit, CrewAct.Sit, CrewAct.Sit, CrewAct.Sit, CrewAct.Sit, CrewAct.Sit };

        readonly Transform _root;
        readonly CrewLook _look;
        PlayableGraph _graph;
        AnimationMixerPlayable _mixer;
        readonly AnimationClipPlayable[] _clips = new AnimationClipPlayable[Names.Length];
        readonly bool[] _has = new bool[Names.Length];
        readonly float[] _length = new float[Names.Length], _weight = new float[Names.Length];
        bool _animated;
        float _time;
        CrewAct _act;

        // Stand-in joints
        Transform _body, _armL, _armR, _legL, _legR;

        /// A stroke of the pump began this frame.
        public bool Stroke { get; private set; }

        public CrewBody(Transform parent, CrewLook look, CrewAct first)
        {
            _look = look;
            string path = "Models/Characters/" + look.Model;
            var prefab = Resources.Load<GameObject>(path);
            if (prefab != null)
            {
                _root = UnityEngine.Object.Instantiate(prefab, parent, false).transform;
                _root.name = look.Model + " model";
                foreach (var r in _root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.updateWhenOffscreen = true;
                Animate(Resources.LoadAll<AnimationClip>(path), first);
                return;
            }
            _root = new GameObject(look.Model + " (stand-in)").transform;
            _root.SetParent(parent, false);
            Shapes();
        }

        public void Dispose() { if (_graph.IsValid()) _graph.Destroy(); }

        void Animate(AnimationClip[] found, CrewAct first)
        {
            var animator = _root.GetComponentInChildren<Animator>();
            if (animator == null) animator = _root.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = null;
            animator.applyRootMotion = false;
            _graph = PlayableGraph.Create(_look.Model);
            _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            _mixer = AnimationMixerPlayable.Create(_graph, Names.Length);
            foreach (var c in found)
            {
                if (c == null || c.legacy) continue;
                string name = c.name.Substring(c.name.LastIndexOf('|') + 1); // Blender exports "Armature|run"
                int i = Array.FindIndex(Names, n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase));
                if (i < 0 || _has[i]) continue;
                _clips[i] = AnimationClipPlayable.Create(_graph, c);
                _clips[i].SetApplyFootIK(false);
                _clips[i].SetSpeed(0d); // time is set by hand, so looping never depends on import settings
                _length[i] = Mathf.Max(0.01f, c.length);
                _graph.Connect(_clips[i], 0, _mixer, i);
                _has[i] = _animated = true;
            }
            AnimationPlayableOutput.Create(_graph, _look.Model, animator).SetSourcePlayable(_mixer);
            _graph.Play();
            Snap(first);
        }

        public void Snap(CrewAct act)
        {
            _act = act; _time = 0f;
            int now = Shown(act);
            for (int i = 0; i < _weight.Length; i++) _weight[i] = i == now ? 1f : 0f;
        }

        /// Moving over the ground: the clip keeps step with the speed, so the feet never slide.
        public void Stride(CrewAct act, float speed, float dt)
        {
            // Until there is a clip for hauling: the run, the other way round.
            if (act == CrewAct.Haul && !_has[(int)act]) { act = CrewAct.Run; speed = -speed; }
            if (act == CrewAct.Carry && !_has[(int)act]) act = CrewAct.Run;
            float made = act == CrewAct.Carry ? _look.CarrySpeed : act == CrewAct.Swim ? _look.SwimSpeed : act == CrewAct.Haul ? _look.HaulSpeed : _look.RunSpeed;
            Tick(act, made > 0f ? Mathf.Clamp(speed / made, act == CrewAct.Swim ? 0.5f : -1.6f, act == CrewAct.Haul ? 2f : 1.6f) : 1f, dt);
        }

        /// `pace` scales the clip's speed. Leaping, turning, being sat down and refusing play once and hold; the rest go round.
        public void Tick(CrewAct act, float pace, float dt)
        {
            // Every leap is already in the air when it starts, so the clip begins at the push-off, not the crouch before it.
            if (act != _act) { _act = act; _time = act == CrewAct.Leap && _animated ? LeapTakeOff : 0f; }
            float was = _time;
            _time += dt * pace;
            float round = _animated ? _length[Shown(act)] : Round;
            Stroke = act == CrewAct.Work && _look.Strokes > 0 && round > 0f && Mathf.FloorToInt(_time / round * _look.Strokes - _look.StrokeAt) != Mathf.FloorToInt(was / round * _look.Strokes - _look.StrokeAt);
            if (_animated) Mix(dt);
            else if (_body != null) Pose(dt);
        }

        /// Has a clip of its own for this.
        public bool Has(CrewAct act) => _animated && _has[(int)act];

        /// This far round the clip, 0..1, whatever came before: for keeping time with somebody else.
        /// share: how much of it, 0..1; the rest is standing.
        public void At(CrewAct act, float round, float share, float dt)
        {
            _act = act; _time = Mathf.Repeat(round, 1f) * (_animated ? _length[Shown(act)] : Round); Stroke = false;
            if (_animated) Mix(dt, share); else if (_body != null) Pose(dt);
        }

        /// The clip that will do for this: its own, the nearest thing to it, or any at all.
        int Shown(CrewAct act)
        {
            int i = (int)act;
            for (int tries = 0; tries < 5 && !_has[i]; tries++) i = (int)Instead[i];
            for (int j = 0; j < _has.Length && !_has[i]; j++) if (_has[j]) i = j;
            return i;
        }

        static bool Once(CrewAct a) => a == CrewAct.Leap || a == CrewAct.Turn || a == CrewAct.Down || a == CrewAct.Refuse || a == CrewAct.GiveUp || a == CrewAct.Take || a == CrewAct.SadStart || a == CrewAct.SadEnd || a == CrewAct.SadLeftStart || a == CrewAct.SadLeftEnd;

        void Mix(float dt, float share = 1f)
        {
            int now = Shown(_act), rest = share < 1f ? Shown(CrewAct.Turn) : now;
            float sum = 0f;
            for (int i = 0; i < _weight.Length; i++) { _weight[i] = Mathf.MoveTowards(_weight[i], i == now ? share : i == rest ? 1f - share : 0f, dt * 8f); if (_has[i]) sum += _weight[i]; }
            for (int i = 0; i < _weight.Length; i++) if (_has[i]) _mixer.SetInputWeight(i, sum > 0f ? _weight[i] / sum : i == now ? 1f : 0f);
            if (rest != now) _clips[rest].SetTime(_length[rest] - 0.001f); // the end of the turn is standing
            _clips[now].SetTime(Once((CrewAct)now) ? Mathf.Min(_time, _length[now] - 0.001f) : Mathf.Repeat(_time, _length[now]));
        }

        // ------------------------------------------------------------------ stand-in

        void Shapes()
        {
            var l = _look;
            Color white = new Color(0.95f, 0.93f, 0.88f), dark = new Color(0.2f, 0.24f, 0.34f);
            _body = Joint("body", _root, new Vector3(0f, l.Hip, 0f));
            Part(PrimitiveType.Capsule, _body, l.Coat, new Vector3(0f, l.ShoulderUp * 0.55f, 0f), l.Torso);
            Part(PrimitiveType.Sphere, _body, l.Skin, new Vector3(0f, l.Head, 0f), l.Skull);
            Part(PrimitiveType.Sphere, _body, l.Hair, new Vector3(0f, l.Head + 0.1f, -0.05f), Vector3.Scale(l.Skull, new Vector3(1.09f, 0.87f, 1.05f)));
            foreach (float s in new[] { -1f, 1f })
            {
                Part(PrimitiveType.Sphere, _body, white, new Vector3(0.2f * l.Skull.x * s, l.Head + 0.03f, 0.4f * l.Skull.z), new Vector3(0.11f, 0.12f, 0.08f));
                Part(PrimitiveType.Sphere, _body, dark, new Vector3(0.2f * l.Skull.x * s, l.Head + 0.03f, 0.4f * l.Skull.z + 0.03f), new Vector3(0.05f, 0.06f, 0.04f));
            }
            _armL = Limb(new Vector3(-l.Shoulder, l.ShoulderUp, 0f), _body, l.Coat, l.Skin, l.Arm, l.Thick);
            _armR = Limb(new Vector3(l.Shoulder, l.ShoulderUp, 0f), _body, l.Coat, l.Skin, l.Arm, l.Thick);
            float leg = l.Hip - 0.06f;
            _legL = Limb(new Vector3(-l.Feet, l.Hip, 0f), _root, l.Legs, l.Legs, leg, l.Thick);
            _legR = Limb(new Vector3(l.Feet, l.Hip, 0f), _root, l.Legs, l.Legs, leg, l.Thick);
            l.Extras?.Invoke(_body);
        }

        static Transform Limb(Vector3 at, Transform parent, Color sleeve, Color end, float length, float thick)
        {
            var j = Joint("limb", parent, at);
            Part(PrimitiveType.Capsule, j, sleeve, new Vector3(0f, -length * 0.5f, 0f), new Vector3(thick, length * 0.5f, thick));
            Part(PrimitiveType.Sphere, j, end, new Vector3(0f, -length, 0.02f), new Vector3(thick + 0.01f, 0.12f, thick + 0.03f));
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

        internal static void Part(PrimitiveType shape, Transform parent, Color tint, Vector3 at, Vector3 size)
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

        /// Seconds the stand-in takes over one turn of its work.
        const float Round = 2.8f;

        void Pose(float dt)
        {
            float t = _time, al = 0f, ar = 0f, ll = 0f, lr = 0f, lean = 0f, drop = 0f, side = 0f, hip = _look.Hip, tall = hip * 2f;
            switch (_act)
            {
                case CrewAct.Cling: al = ar = -80f; ll = -35f; lr = -20f; lean = 4f + 2f * Mathf.Sin(t * 3f); break;
                case CrewAct.Wave: al = -80f; ar = -170f; side = 28f * Mathf.Sin(t * 9f); ll = -30f; lr = -10f; break;
                case CrewAct.Leap: al = ar = -165f; ll = 25f; lr = -40f; lean = 18f; break;
                case CrewAct.Run:
                {
                    float s = Mathf.Sin(t * _look.Beat), a = _look.Swing;
                    al = (a + 7f) * s; ar = -(a + 7f) * s; ll = -a * s; lr = a * s; lean = 12f; drop = 0.05f * tall * Mathf.Abs(Mathf.Cos(t * _look.Beat));
                    break;
                }
                case CrewAct.Sit: al = ar = -25f; ll = lr = -85f; drop = -0.38f * tall; lean = 3f * Mathf.Sin(t * 2f); break;
                case CrewAct.Cheer: al = ar = -165f + 18f * Mathf.Sin(t * 10f); drop = 0.1f * Mathf.Abs(Mathf.Sin(t * 7f)); break;
                case CrewAct.Work: { float s = Mathf.Sin(t / Round * Mathf.PI * 4f); al = -72f + 24f * s; ar = -72f + (_look.Stoop > 0f ? -14f : 24f) * s; lean = 10f + 9f * s; break; }
                case CrewAct.Turn: al = ar = -20f * Mathf.Max(0f, 1f - t * 2f); break;
                case CrewAct.Down: { float k = Mathf.Clamp01((t - 0.7f) / 0.5f); ll = lr = -85f * (1f - k); al = ar = 30f * (1f - k); drop = -0.38f * tall * (1f - k); lean = -10f * (1f - k); break; }
                case CrewAct.Swim: { float s = Mathf.Sin(t * 5f); al = ar = -120f + 45f * s; ll = 25f * s; lr = -25f * s; lean = 55f; drop = 0.1f; break; }
                case CrewAct.GiveUp: al = ar = t < 0.8f ? -60f : -35f; side = t < 0.8f ? 30f : 0f; break;
                case CrewAct.Refuse: side = 0f; ar = t > 0.7f ? -75f : -15f; lean = 4f; break;
            }
            float f = 1f - Mathf.Exp(-16f * dt);
            Bend(_armL, al, 0f, f); Bend(_armR, ar, side, f); Bend(_legL, ll, 0f, f); Bend(_legR, lr, 0f, f); Bend(_body, lean + _look.Stoop, 0f, f);
            _body.localPosition = Vector3.Lerp(_body.localPosition, new Vector3(0f, hip + drop, 0f), f);
            _legL.localPosition = Vector3.Lerp(_legL.localPosition, new Vector3(-_look.Feet, hip + drop, 0f), f);
            _legR.localPosition = Vector3.Lerp(_legR.localPosition, new Vector3(_look.Feet, hip + drop, 0f), f);
        }

        static void Bend(Transform j, float x, float z, float k) => j.localRotation = Quaternion.Slerp(j.localRotation, Quaternion.Euler(x, 0f, z), k);
    }
}
