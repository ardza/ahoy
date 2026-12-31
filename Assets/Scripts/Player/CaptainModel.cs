using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Ahoy
{
    /// <summary>
    /// The finished captain. Blends the model's own clips with the Playables API, so there is no controller asset:
    /// one full-body layer, a carrying/aiming layer from the chest up, and a throw/grab layer over that.
    /// Every clip's time is set by hand, so looping doesn't depend on import settings and walk, run, sprint and
    /// carry-run stay in step with each other.
    /// </summary>
    public sealed class CaptainModel : ICaptainBody, IPaddler, IAngler, IFaller
    {
        const string Path = "Models/Characters/captain";
        const int Full = 0, Upper = 1, Action = 2;

        sealed class Track
        {
            public AnimationClip Clip;
            public AnimationClipPlayable Playable;
            public float Weight, Time;
        }

        public Transform Root { get; private set; }
        public Transform HandL { get; private set; }
        public Transform HandR { get; private set; }
        public Transform Carry { get; private set; }
        public Transform Head { get; private set; }

        PlayableGraph _graph;
        AnimationLayerMixerPlayable _layers;
        AnimationMixerPlayable[] _mixers;
        readonly Track[] _full = new Track[FirstEmote + EmoteTable.All.Length], _upper = new Track[5], _action = new Track[3];
        float _upperWeight, _actionWeight, _actionLeft, _idleTime;
        int _actionNow;
        bool _animated;
        AvatarMask _mask;

        // Order of the full-body tracks.
        const int Idle = 0, RunT = 1, Sprint = 2, Fall = 3, Slide = 4, Swim = 5, Stumble = 6, Brace = 7, Cheer = 8, Ride = 9, Pull = 10, PaddleL = 11, PaddleR = 12, HandsL = 13, HandsR = 14, KneelL = 15, KneelR = 16, Kneel = 17, LimpT = 18, LimpWalk = 19, FirstFish = 20, FishClips = 9, FirstBody = 29, /* one for each act from Down to PullUp, and the beginning of a leak */ PeeStart = 38, Collapse = 39, /* the same out of a fall */ Lands = 40, FirstEmote = 41;
        const int CarryIdle = 0, CarryRun = 1, Aim = 2, LiftIdle = 3, LiftRun = 4;
        const int ThrowT = 0, GrabT = 1, ReachUp = 2;

        /// Null if the model isn't in the project yet. friend: the second captain, in the other coat and hat.
        public static CaptainModel TryLoad(Transform parent, bool friend = false)
        {
            var prefab = Resources.Load<GameObject>(Path);
            if (prefab == null) return null;
            var body = new CaptainModel();
            var go = UnityEngine.Object.Instantiate(prefab, parent, false);
            go.name = "captain";
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.Destroy(c);
            // Bounds come from the rest pose; without this the captain blinks out when a big pose leaves them.
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.updateWhenOffscreen = true;
            body.Root = go.transform; body._rootAt = go.transform.localPosition; body._rootTurn = go.transform.localRotation;
            if (friend) FriendCoat.PutOn(go);
            body.FindBones();
            body.BuildGraph(Resources.LoadAll<AnimationClip>(Path));
            if (!friend) foreach (var d in EmoteTable.All) Emotes.Missing[d.Number] = body.EmoteTrack(d) < 0;
            return body;
        }

        void FindBones()
        {
            HandL = Bone(Root, "hand_L"); HandR = Bone(Root, "hand_R"); Carry = Bone(Root, "carry"); Head = Bone(Root, "head");
        }

        /// Exporters add prefixes, change case and swap separators, so compare loosely.
        static Transform Bone(Transform t, string name)
        {
            if (Same(t.name, name)) return t;
            for (int i = 0; i < t.childCount; i++) { var f = Bone(t.GetChild(i), name); if (f != null) return f; }
            return null;
        }

        static bool Same(string a, string b)
        {
            int c = a.LastIndexOf(':');
            if (c >= 0) a = a.Substring(c + 1);
            return string.Equals(a.Replace('.', '_'), b, StringComparison.OrdinalIgnoreCase);
        }

        // ------------------------------------------------------------------ setting up

        void BuildGraph(AnimationClip[] clips)
        {
            var found = new Dictionary<string, AnimationClip>(StringComparer.OrdinalIgnoreCase);
            foreach (var c in clips)
            {
                if (c == null || c.legacy || c.name.StartsWith("__preview__", StringComparison.Ordinal)) continue;
                int bar = c.name.LastIndexOf('|'); // Blender exports "Armature|run"
                found[bar >= 0 ? c.name.Substring(bar + 1) : c.name] = c;
            }
            if (found.Count == 0) { Debug.LogWarning("Ahoy: the captain model has no usable animation clips."); return; }

            var animator = Root.GetComponentInChildren<Animator>();
            if (animator == null) animator = Root.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = null;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            _graph = PlayableGraph.Create("Captain");
            _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            _layers = AnimationLayerMixerPlayable.Create(_graph, 3);
            _mixers = new[]
            {
                Fill(_full, found, Full, WithEmotes("idle", "run", "sprint", "fall", "slide", "swim", "stumble", "brace", "cheer", "ride", "pull", "paddle_l", "paddle_r", "paddle_hands_l", "paddle_hands_r", "kneel_l", "kneel_r", "kneel", "limp", "limp_walk", "fish_draw", "fish_hold", "fish_cast", "fish_wait", "fish_strike", "fish_pull", "fish_give", "fish_show", "fish_show_big", "knocked_out", "wake_wet", "wake_dry", "pulled_up", "wake_alone", "pee", "pee_end", "shake_slap", "pull_up", "pee_start", "collapse", "collapse_hard")),
                Fill(_upper, found, Upper, "carry_idle", "carry_run", "aim", "lift_idle", "lift_run"),
                Fill(_action, found, Action, "throw", "grab", "reach_up"),
            };
            _layers.SetInputWeight(Full, 1f);
            var mask = _mask = UpperBodyMask(animator.transform);
            if (mask != null)
            {
                _layers.SetLayerMaskFromAvatarMask(Upper, mask);
                _layers.SetLayerMaskFromAvatarMask(Action, mask);
            }
            var output = AnimationPlayableOutput.Create(_graph, "Captain", animator);
            output.SetSourcePlayable(_layers);
            _animated = true;
            Snap();
            _graph.Play();
        }

        AnimationMixerPlayable Fill(Track[] tracks, Dictionary<string, AnimationClip> found, int layer, params string[] names)
        {
            var mixer = AnimationMixerPlayable.Create(_graph, names.Length);
            for (int i = 0; i < names.Length; i++)
            {
                var t = tracks[i] = new Track();
                if (!found.TryGetValue(names[i], out t.Clip)) continue;
                t.Playable = AnimationClipPlayable.Create(_graph, t.Clip);
                t.Playable.SetApplyFootIK(false);
                t.Playable.SetSpeed(0d); // time is set by hand
                _graph.Connect(t.Playable, 0, mixer, i);
            }
            _graph.Connect(mixer, 0, _layers, layer);
            return mixer;
        }

        /// The emotes come last, in the order of their table.
        static string[] WithEmotes(params string[] names)
        {
            var all = new List<string>(names);
            foreach (var d in EmoteTable.All) all.Add("emote_" + d.Id);
            return all.ToArray();
        }

        /// Everything from the chest up. Paths are written out relative to the Animator, which is how clips name bones.
        AvatarMask UpperBodyMask(Transform animatorRoot)
        {
            var chest = Bone(animatorRoot, "chest");
            if (chest == null) chest = CommonParent(HandL, HandR);
            if (chest == null) { Debug.LogWarning("Ahoy: no chest bone, so carrying will play on the whole body."); return null; }

            var all = animatorRoot.GetComponentsInChildren<Transform>(true);
            var mask = new AvatarMask { transformCount = all.Length };
            for (int i = 0; i < all.Length; i++)
            {
                mask.SetTransformPath(i, PathFrom(animatorRoot, all[i]));
                mask.SetTransformActive(i, all[i].IsChildOf(chest));
            }
            return mask;
        }

        static Transform CommonParent(Transform a, Transform b)
        {
            if (a == null || b == null) return null;
            for (var t = a.parent; t != null; t = t.parent) if (b.IsChildOf(t)) return t;
            return null;
        }

        static string PathFrom(Transform root, Transform t)
        {
            if (t == root) return "";
            string p = t.name;
            for (t = t.parent; t != null && t != root; t = t.parent) p = t.name + "/" + p;
            return p;
        }

        // ------------------------------------------------------------------ every frame

        const float ThrowRelease = 0.2f; // the hand opens here in the clip

        /// Starts partway in, so the hand opens at the moment the item really leaves.
        public void Throw(float releaseIn)
        {
            float skip = Mathf.Max(0f, ThrowRelease - releaseIn);
            Play(ThrowT);
            if (!_animated || _action[ThrowT].Clip == null) return;
            _action[ThrowT].Time = skip;
            _actionLeft -= skip;
        }
        /// From a friend's shoulders the hand goes up. What falls into it on the way doesn't start the reach again.
        public void Grab()
        {
            bool up = _sit > 0f && _animated && _action[ReachUp].Clip != null;
            if (up && _actionNow == ReachUp && _actionLeft > 0f) return;
            Play(up ? ReachUp : GrabT);
        }

        void Play(int which)
        {
            if (!_animated || _action[which].Clip == null) return;
            _actionNow = which;
            _action[which].Time = 0f;
            _actionLeft = _action[which].Clip.length;
        }

        public void Tick(in CaptainPose p, float dt)
        {
            if (!_animated) return;
            _idleTime += dt;

            // Full body: one act at a time, except that standing, running and sprinting are one smooth range.
            int act = p.Act == BodyAct.Emote ? EmoteTrack(p.Emote) : (p.Act == BodyAct.Paddle ? PaddleTrack(p.ActLength >= 0.5f) : Track0(p.Act)); if (Fell(p.Act)) act = BodyTrack(p.Act, p.ActTime, p.ActLength > 0.5f); bool fish = _fish != FishClip.None && p.Act == BodyAct.Move; if (fish) act = FirstFish + (int)_fish;
            float idle = 0f, run = 0f, sprint = 0f;
            if (act < 0)
            {
                idle = 1f - Mathf.InverseLerp(0.15f, 2.2f, p.Speed);
                sprint = Mathf.InverseLerp(5.7f, 6.8f, p.Speed) * (1f - idle);
                run = 1f - idle - sprint;
                if (_full[Sprint].Clip == null) { run += sprint; sprint = 0f; }
                if (_full[Idle].Clip == null) { run += idle; idle = 0f; }
            }
            // Hurt, the running range is two clips of its own, each made for its own speed.
            float limp = 0f, limpWalk = 0f; if (act < 0 && p.Limps && _full[LimpT].Clip != null) { float go = run + sprint; limp = go * (_full[LimpWalk].Clip != null ? Mathf.InverseLerp(1.1f, 3.9f, p.Speed) : 1f); limpWalk = go - limp; run = sprint = 0f; }
            float rate = p.Act == BodyAct.Stumble || fish || act == Collapse ? 22f : act == Lands ? 60f : act == FirstBody && p.ActTime < 1f && _full[Collapse].Clip == null ? 5f : act == FirstBody && p.ActTime < 2f ? 999f /* it goes on from the last frame of the fall */ : act >= FirstEmote ? p.Emote.Blend : 11f, sum = 0f;
            for (int i = 0; i < _full.Length; i++)
            {
                float want = fish && _fish == FishClip.Pull ? (i == act ? _pulls : i == act + 1 ? 1f - _pulls : 0f) : act >= 0 ? (i == act ? 1f : 0f) : i == Idle ? idle : i == RunT ? run : i == Sprint ? sprint : i == LimpT ? limp : i == LimpWalk ? limpWalk : 0f;
                var t = _full[i];
                t.Weight = t.Clip == null ? 0f : DeckFooting.Damp(t.Weight, want, rate, dt);
                sum += t.Weight;
            }
            _full[Idle].Time = _idleTime;
            _full[RunT].Time = Phase(_full[RunT], p.Stride);
            _full[Sprint].Time = Phase(_full[Sprint], p.Stride);
            _full[LimpT].Time = Phase(_full[LimpT], p.Stride); _full[LimpWalk].Time = Phase(_full[LimpWalk], p.Stride);
            if (_full[Stumble].Clip != null) _full[Stumble].Time = act == Stumble && p.Act == BodyAct.Down ? p.ActTime : Fit(_full[Stumble], p.ActTime, p.ActLength);
            _full[Swim].Time += dt * Mathf.Lerp(0.7f, 1.5f, p.Speed / 4.5f);
            _full[Fall].Time += dt; _full[Slide].Time += dt; _full[Brace].Time += dt; _full[Cheer].Time += dt; _full[Ride].Time += dt; if (p.Act == BodyAct.Pull) _full[Pull].Time = p.ActTime;
            for (int i = PaddleL; i <= HandsR; i++) _full[i].Time = Phase(_full[i], p.ActTime);
            for (int i = KneelL; i <= Kneel; i++) _full[i].Time = _idleTime;
            if (act >= FirstEmote) _full[act].Time = p.ActTime; else if (act == FirstBody) _full[act].Time = p.ActTime < 1.6f ? 0f : _full[act].Time + dt; else if (act == FirstBody + (int)(BodyAct.Pee - BodyAct.Down)) _full[act].Time = Mathf.Max(0f, p.ActTime - StartSeconds); else if (act > FirstBody) _full[act].Time = p.ActTime;
            if (fish) { _full[act].Time = _fishTime; if (_fish == FishClip.Pull) _full[act + 1].Time = _fishTime; }
            Sit(p.Act == BodyAct.Ride, dt);
            for (int i = 0; i < _full.Length; i++) Apply(_mixers[Full], i, _full[i], sum, i != Stumble && i < FirstEmote && !OnceFish(i) && !OnceBody(i));

            // Arms: carrying something big, or lining up a throw one-handed.
            bool busy = p.Act == BodyAct.Stumble || p.Act == BodyAct.Swim || p.Act == BodyAct.Brace || p.Act == BodyAct.Cheer || p.Act == BodyAct.Pull || p.Act == BodyAct.Paddle || p.Act == BodyAct.Emote || Fell(p.Act) || fish;
            bool aim = p.Aiming && !p.TwoHanded && _upper[Aim].Clip != null, carry = p.TwoHanded && _upper[CarryIdle].Clip != null;
            float moving = Mathf.InverseLerp(0.3f, 1.8f, p.Speed);
            // Holding a friend up there has its own two clips; without them, carrying something big is near enough.
            bool hold = p.Lifting && _upper[LiftIdle].Clip != null; int still = hold ? LiftIdle : CarryIdle, walk = hold ? LiftRun : CarryRun;
            sum = 0f;
            for (int i = 0; i < _upper.Length; i++)
            {
                float want = i == Aim ? (aim ? 1f : 0f) : aim ? 0f : i == walk ? moving : i == still ? 1f - moving : 0f;
                if (_upper[walk].Clip == null && i == still) want = aim ? 0f : 1f;
                var t = _upper[i];
                t.Weight = t.Clip == null ? 0f : DeckFooting.Damp(t.Weight, want, 13f, dt);
                sum += t.Weight;
            }
            _upper[CarryIdle].Time = _idleTime; _upper[Aim].Time += dt;
            _upper[CarryRun].Time = Phase(_upper[CarryRun], p.Stride);
            _upper[LiftIdle].Time = _idleTime; _upper[LiftRun].Time = Phase(_upper[LiftRun], p.Stride);
            for (int i = 0; i < _upper.Length; i++) Apply(_mixers[Upper], i, _upper[i], sum, true);
            _upperWeight = DeckFooting.Damp(_upperWeight, !busy && (aim || carry) ? 1f : 0f, 14f, dt);
            _layers.SetInputWeight(Upper, _upperWeight);

            // One-shots.
            _actionLeft -= dt;
            for (int i = 0; i < _action.Length; i++)
            {
                var t = _action[i];
                t.Weight = t.Clip != null && i == _actionNow ? 1f : 0f;
                t.Time += dt;
                Apply(_mixers[Action], i, t, 1f, false);
            }
            bool acting = _actionLeft > 0.12f && p.Act != BodyAct.Stumble && p.Act != BodyAct.Emote && !Fell(p.Act);
            _actionWeight = DeckFooting.Damp(_actionWeight, acting ? 1f : 0f, acting ? 30f : 12f, dt);
            _layers.SetInputWeight(Action, _actionWeight);
        }

        int EmoteTrack(EmoteDef d) { int i = FirstEmote + Array.IndexOf(EmoteTable.All, d); return i >= FirstEmote && _full[i] != null && _full[i].Clip != null ? i : -1; }

        const float StartSeconds = 0.6f;
        static bool Fell(BodyAct a) => a >= BodyAct.Down && a <= BodyAct.PullUp;
        /// Each of these for itself: until it is there, BodyPose makes do.
        public bool Has(BodyAct a) => _animated && Fell(a) && _full[FirstBody + (int)(a - BodyAct.Down)].Clip != null;
        int BodyTrack(BodyAct a, float time, bool hard) => !Has(a) ? -1 : a == BodyAct.Pee && time < StartSeconds && _full[PeeStart].Clip != null ? PeeStart : a == BodyAct.Down ? Falls(time, hard) : FirstBody + (int)(a - BodyAct.Down);
        /// Going down: from standing onto the back. While there is no clip for it, the knees give first, and then they sink.
        int Falls(float time, bool hard) => hard && _full[Lands].Clip != null ? time < _full[Lands].Clip.length ? Lands : FirstBody : _full[Collapse].Clip != null ? time < _full[Collapse].Clip.length ? Collapse : FirstBody : time < 0.3f && _full[Stumble].Clip != null ? Stumble : FirstBody;
        static bool OnceBody(int i) => i > FirstBody && i < FirstEmote && i != FirstBody + (int)(BodyAct.Pee - BodyAct.Down);

        /// All nine or none: half a cast is worse than the one made in code.
        public bool Fishes { get { if (!_animated) return false; for (int i = FirstFish; i < FirstFish + FishClips; i++) if (_full[i].Clip == null) return false; return true; } }
        public void Fish(FishClip clip, float time, float pulls) { _fish = clip; _fishTime = time; _pulls = pulls; }
        FishClip _fish = FishClip.None; float _fishTime, _pulls;
        static bool OnceFish(int i) { var c = (FishClip)(i - FirstFish); return i >= FirstFish && i < FirstBody && c != FishClip.Hold && c != FishClip.Wait && c != FishClip.Pull && c != FishClip.Give; }

        /// Set by PaddlePose: whether there is an oar in the hands, and whether a stroke is being pulled or they only kneel there.
        public bool WithOar { private get; set; } public bool Stroking { private get; set; }
        /// The model has its own way of paddling like this.
        public bool Paddles(bool oar) => _animated && _full[oar ? PaddleL : HandsL].Clip != null && _full[oar ? PaddleR : HandsR].Clip != null;

        /// Its left: the bow is on the captain's left, at the starboard edge.
        int PaddleTrack(bool starboard)
        {
            int stroke = (WithOar ? PaddleL : HandsL) + (starboard ? 0 : 1), wait = WithOar ? KneelL + (starboard ? 0 : 1) : Kneel;
            return !Stroking && _full[wait].Clip != null ? wait : _full[stroke].Clip != null ? stroke : -1;
        }

        int Track0(BodyAct act)
        {
            int i;
            switch (act)
            {
                case BodyAct.Fall: i = Fall; break;
                case BodyAct.Slide: i = Slide; break;
                case BodyAct.Swim: i = Swim; break;
                case BodyAct.Stumble: i = Stumble; break;
                case BodyAct.Brace: i = Brace; break;
                case BodyAct.Cheer: i = Cheer; break;
                case BodyAct.Ride: i = _full[Ride].Clip != null ? Ride : Slide; break;
                case BodyAct.Pull: i = _full[Pull].Clip != null ? Pull : Brace; break;
                default: return -1; // moving and climbing use the running range
            }
            return _full[i].Clip != null ? i : -1;
        }

        /// On somebody's shoulders the body is drawn in the seat its clip was made for. Without that clip: the one for sliding on the seat, set upright.
        void Sit(bool on, float dt)
        {
            if (!on && _sit <= 0f) return;
            _sit = Mathf.MoveTowards(_sit, on ? 1f : 0f, dt * 5f);
            bool clip = _full[Ride].Clip != null;
            Root.localPosition = _rootAt + (clip ? Lifting.Seat - Vector3.up * Lifting.Shoulder : new Vector3(0f, -0.30f, 0f)) * _sit;
            Root.localRotation = Quaternion.Euler(clip ? 0f : 28f * _sit, 0f, 0f) * _rootTurn;
        }
        float _sit; Vector3 _rootAt; Quaternion _rootTurn;

        static float Phase(Track t, float stride) => t.Clip == null ? 0f : stride * t.Clip.length;

        static float Fit(Track t, float time, float length) =>
            Mathf.Min(t.Clip.length * 0.999f, time * t.Clip.length / Mathf.Max(0.3f, length));

        static void Apply(AnimationMixerPlayable mixer, int input, Track t, float sum, bool loop)
        {
            if (t.Clip == null) return;
            float len = Mathf.Max(0.01f, t.Clip.length);
            t.Playable.SetTime(loop ? Mathf.Repeat(t.Time, len) : Mathf.Min(t.Time, len));
            mixer.SetInputWeight(input, sum > 1e-4f ? t.Weight / sum : 0f);
        }

        public void Snap()
        {
            if (!_animated) return;
            foreach (var t in _full) t.Weight = 0f;
            _full[_full[Idle].Clip != null ? Idle : RunT].Weight = 1f;
            _upperWeight = _actionWeight = 0f; _actionLeft = 0f; _fish = FishClip.None;
            Tick(default, 0f);
        }

        public void Dispose()
        {
            if (_graph.IsValid()) _graph.Destroy();
            if (_mask != null) UnityEngine.Object.Destroy(_mask);
            if (Root != null) UnityEngine.Object.Destroy(Root.gameObject);
        }
    }
}
