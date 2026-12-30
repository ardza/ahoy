using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Ahoy.AtSea
{
    /// <summary>The shark as it is seen: the model with its own movements, or a grey box in its place until the model is there. Where it is, how steep and how deep comes from the rules; the clips only bend it.</summary>
    sealed class SharkBody
    {
        enum Act { Cruise, CruiseHurt, TurnL, TurnR, Rush, Hang, DeadStill, Dive, Bite, Slide, Shoved, Wounded, Dead }
        static readonly string[] Names = { "cruise", "cruise_hurt", "turn_l", "turn_r", "rush", "hang", "dead_still", "dive", "bite", "slide", "shoved", "wounded", "dead" };
        /// The nose is this far ahead of the middle of the body, and its back this far above it.
        const float Nose = 2.275f, Back = 0.62f;
        /// Thrown back it takes this long to be under, so that one sees the blow.
        const float Sinks = 0.8f;
        /// From so many degrees a second on it bends into the turn.
        const float Bends = 35f;
        const string Path = "Models/Characters/shark";
        static readonly int Marks = Shader.PropertyToID("_SharkMarks");

        readonly Transform root, turn; readonly Transform whole, torn; readonly Material skin;
        readonly AnimationClipPlayable[] clips = new AnimationClipPlayable[Names.Length]; readonly float[] length = new float[Names.Length], weight = new float[Names.Length];
        PlayableGraph graph; AnimationMixerPlayable mixer; bool animated, shown, hit, cut; float depth = 3f, roll, up, high, swum, since, struck = 9f, way, veer, rush; Vector3 before_; SharkPhase was; int wounds, scrapes, told = -1;

        internal Vector3 At { get; private set; }
        /// From the surface down to its back. Below zero: out of the water.
        internal float Low { get; private set; }
        internal Vector3 Fin => At + root.rotation * new Vector3(0f, 0.9f, -0.2f);

        /// And the raft's bitten edges, or the first bite makes the picture catch.
        internal static void Ahead() => Art.Ahead("Characters/shark", "raft_wear");

        internal SharkBody(Transform under)
        {
            root = new GameObject("shark").transform; root.SetParent(under, false); turn = new GameObject("turn").transform; turn.SetParent(root, false);
            var model = Art.Spawn("Characters/shark", turn, new Vector3(1.45f, 1.2f, 4.5f), new Color(0.17f, 0.21f, 0.24f)); var skins = model.GetComponentsInChildren<Renderer>(true);
            foreach (var r in skins) { if (r is SkinnedMeshRenderer s) s.updateWhenOffscreen = true; if (r.name == "shark_fin") whole = r.transform; else if (r.name == "shark_fin_torn") torn = r.transform; }
            // One material of its own for all of it: the marks are written on that, and nobody else's changes.
            if (skins.Length > 0 && skins[0].sharedMaterial != null) { skin = new Material(skins[0].sharedMaterial); foreach (var r in skins) r.sharedMaterial = skin; }
            Animate(model, Resources.LoadAll<AnimationClip>(Path)); root.gameObject.SetActive(false);
        }

        void Animate(GameObject model, AnimationClip[] found)
        {
            if (found.Length == 0) return; var animator = model.GetComponentInChildren<Animator>(); if (animator == null) animator = model.AddComponent<Animator>();
            animator.runtimeAnimatorController = null; animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create("shark"); graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime); mixer = AnimationMixerPlayable.Create(graph, Names.Length);
            foreach (var c in found)
            {
                if (c == null || c.legacy) continue; string name = c.name.Substring(c.name.LastIndexOf('|') + 1); int i = Array.FindIndex(Names, n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase)); if (i < 0 || length[i] > 0f) continue;
                clips[i] = AnimationClipPlayable.Create(graph, c); clips[i].SetApplyFootIK(false); clips[i].SetSpeed(0d); length[i] = Mathf.Max(0.01f, c.length); graph.Connect(clips[i], 0, mixer, i); animated = true;
            }
            AnimationPlayableOutput.Create(graph, "shark", animator).SetSourcePlayable(mixer); graph.Play();
        }

        internal void End() { if (graph.IsValid()) graph.Destroy(); if (skin != null) UnityEngine.Object.Destroy(skin); }

        static float Depth(SharkPhase p) => p == SharkPhase.Fin || p == SharkPhase.Swimmer ? 0.35f : p == SharkPhase.Under ? 2.2f : p == SharkPhase.Bump ? 1.6f : p == SharkPhase.Rush ? 0.5f : p == SharkPhase.Hold ? 0f : p == SharkPhase.Turn ? 1.8f : p == SharkPhase.Dead ? -0.1f : 3f;

        /// before: seconds until the jaws close.
        internal void Show(LegSea sea, in SharkState s, Transform raft, float before, float dt)
        {
            bool on = s.Phase != SharkPhase.None, begins = on && !shown;
            if (on != shown) { shown = on; root.gameObject.SetActive(on); depth = s.Phase == SharkPhase.Dead ? 0f : 1.5f; roll = s.Phase == SharkPhase.Dead ? 1f : 0f; up = 0f; struck = 9f; way = s.Heading; since = s.Phase == SharkPhase.Dead ? 99f : 0f; was = s.Phase; wounds = s.Wounds; scrapes = s.Scrapes; told = -1; }
            if (!on) return;
            depth += (Depth(s.Phase) - depth) * (1f - Mathf.Exp(-(s.Phase == SharkPhase.Rush || s.Phase == SharkPhase.Hold ? 9f : 2.2f) * dt)); roll = Mathf.MoveTowards(roll, s.Phase == SharkPhase.Dead ? 1f : 0f, dt * 0.6f); up = s.Comes && !s.Low ? SharkRules.Up(before) : Mathf.MoveTowards(up, 0f, dt / Sinks);
            // Up, everything goes by its nose: in over the edge, as high above the deck as it is there, on both PCs. The rest of it hangs down from that into the sea.
            float steep = SharkRules.Steep * up, level = Mathf.Cos(steep * Mathf.Deg2Rad); var d = Chart2.Dir(s.Heading); var at = sea.Plan.World(s.At - d * (Nose * level)); float top = sea.SeaAt(at);
            if (s.Comes) { var o = SharkRules.Coming(s, Mathf.Min(before, 0f)); high = raft.TransformPoint(new Vector3(o.x, 0f, o.y)).y + SharkRules.High - Nose * Mathf.Sin(SharkRules.Steep * Mathf.Deg2Rad) - top; }
            at.y = top + Mathf.Lerp(-depth - Back, high, up); float moved = begins ? 0f : Vector3.Distance(at, before_); before_ = At = at; Low = top - at.y - Back;
            root.SetPositionAndRotation(at, Quaternion.Euler(-steep, s.Heading, 0f)); turn.localRotation = Quaternion.Euler(0f, 0f, 160f * Mathf.SmoothStep(0f, 1f, roll) + (s.Wounds == 2 && s.Phase != SharkPhase.Dead ? 9f : 0f));
            Move(s, before, moved, dt, begins); Wear(s);
        }

        /// The first two bits are the wounds, the slash and the torn fin; the other six the scrapes. Fresh for as long as that visit lasts, and a scar from the next one on.
        void Wear(in SharkState s)
        {
            if (whole != null && torn != null) { Set(whole.gameObject, s.Wounds < 2); Set(torn.gameObject, s.Wounds >= 2); }
            // As the picture shark_marks numbers them: 0 the slash, 1 to 6 the scrapes. A bit for each; x: what it has, y: what of that is fresh.
            int has = (s.Wounds > 0 ? 1 : 0) | s.Scrapes << 1, fresh = s.Fresh & 1 | s.Fresh >> 2 << 1, both = has | fresh << 8; if (both == told || skin == null) return; told = both;
            skin.SetVector(Marks, new Vector4(has, has & fresh, 0f, 0f));
        }
        static void Set(GameObject g, bool on) { if (g.activeSelf != on) g.SetActive(on); }

        void Move(in SharkState s, float before, float moved, float dt, bool begins)
        {
            if (!animated || dt <= 0f) return;
            if (s.Phase != was) { since = 0f; was = s.Phase; } else since += dt;
            struck += dt; if (s.Wounds > wounds || s.Scrapes > scrapes) { struck = 0f; hit = true; cut = s.Wounds > wounds; } wounds = s.Wounds; scrapes = s.Scrapes;
            veer = Mathf.Lerp(veer, Chart2.Turn(way, s.Heading) / dt, 1f - Mathf.Exp(-8f * dt)); way = s.Heading;
            // Its tail beats as fast as it swims, within reason. One beat for everything that swims, so that it can go over from one to the other at any time.
            float pace = moved / dt; swum += dt * Mathf.Clamp(pace / 4f, 0.6f, 1.8f); rush += dt;

            var now = s.Wounds >= 2 ? Act.CruiseHurt : Act.Cruise; float t = swum, blend = 0.2f; bool loops = true;
            if (Mathf.Abs(veer) > Bends) { now = veer > 0f ? Act.TurnR : Act.TurnL; blend = 0.3f; }
            if (s.Phase == SharkPhase.Dead) { loops = since >= length[(int)Act.Dead]; now = loops ? Act.DeadStill : Act.Dead; t = loops ? since - length[(int)Act.Dead] : since; blend = 0.15f; }
            else if (hit && struck < length[(int)(cut ? Act.Wounded : Act.Shoved)]) { now = cut ? Act.Wounded : Act.Shoved; t = struck; loops = false; blend = 0.05f; }
            else if (s.Phase == SharkPhase.Rush || s.Phase == SharkPhase.Hold)
            {
                now = Act.Rush; t = rush; blend = 0.12f;
                if (!s.Low && before <= SharkRules.RiseSeconds) { blend = 0.05f; loops = false; if (before > 0f) { now = Act.Bite; t = SharkRules.RiseSeconds - before; } else if (before > -SharkRules.HangSeconds) { now = Act.Hang; t = -before; loops = true; blend = 0.02f; } else { now = Act.Slide; t = -before - SharkRules.HangSeconds; blend = 0.1f; } }
            }
            // Down beneath the boards, and away with whatever it has.
            else if ((s.Phase == SharkPhase.Under || s.Phase == SharkPhase.Leaving) && since < length[(int)Act.Dive]) { now = Act.Dive; t = since; loops = false; }
            if (length[(int)now] <= 0f) { now = Act.Cruise; t = swum; loops = true; }

            // Everything else keeps the pose it had while it fades; what swims goes on swimming.
            float step = begins ? 1f : dt / blend, others = 0f; int n = (int)now; weight[n] = Mathf.MoveTowards(weight[n], 1f, step); for (int i = 0; i < weight.Length; i++) if (i != n) others += weight[i];
            float left = 1f - weight[n]; for (int i = 0; i < weight.Length; i++) if (i != n) weight[i] = others > 1e-4f ? weight[i] * left / others : 0f;
            if (others <= 1e-4f) weight[n] = 1f;
            for (int i = 0; i < weight.Length; i++)
            {
                if (length[i] <= 0f) continue; mixer.SetInputWeight(i, weight[i]);
                if (i == n) clips[i].SetTime(loops ? Mathf.Repeat(t, length[i]) : Mathf.Clamp(t, 0f, length[i])); else if (i <= (int)Act.TurnR) clips[i].SetTime(Mathf.Repeat(swum, length[i]));
            }
        }
    }
}
