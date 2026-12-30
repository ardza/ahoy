using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Ahoy.AtSea
{
    /// <summary>One crab as it is seen: the model with its own movements, or a red box in its place until the model is there. It runs sideways.</summary>
    sealed class CrabBody
    {
        enum Act { Idle, Run, CarryIdle, CarryRun, Hop, Burrow, Emerge }
        static readonly string[] Names = { "idle", "run", "carry_idle", "carry_run", "hop", "burrow", "emerge" };
        /// Ground speed the two runs are made for.
        const float RunPace = 1.6f, LadenPace = 1.1f, Blend = 9f;
        const string Path = "Models/Characters/isle_crab";

        readonly Transform root; readonly AnimationClipPlayable[] clips = new AnimationClipPlayable[Names.Length]; readonly float[] length = new float[Names.Length], weight = new float[Names.Length], time = new float[Names.Length];
        PlayableGraph graph; AnimationMixerPlayable mixer; bool animated; LegCrabPhase was; float since, hop = 9f; bool shown = true;
        /// Things it carries stand on this: over its back, clear of the claws that hold them.
        internal Transform Load { get; }
        internal bool Seen => shown;

        internal static void Ahead() => Art.Ahead("Characters/isle_crab", "isle_crab_pile");

        internal CrabBody(Transform under)
        {
            root = new GameObject("crab").transform; root.SetParent(under, false); Load = new GameObject("load").transform; Load.SetParent(root, false); Load.localPosition = new Vector3(0f, 0.7f, 0.05f);
            var model = Art.Spawn("Characters/isle_crab", root, new Vector3(0.7f, 0.28f, 0.45f), new Color(0.75f, 0.24f, 0.13f), new Vector3(0f, 0.2f, 0f));
            foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.updateWhenOffscreen = true;
            Animate(model, Resources.LoadAll<AnimationClip>(Path)); Hide();
        }

        void Animate(GameObject model, AnimationClip[] found)
        {
            if (found.Length == 0) return; var animator = model.GetComponentInChildren<Animator>(); if (animator == null) animator = model.AddComponent<Animator>();
            animator.runtimeAnimatorController = null; animator.applyRootMotion = false;
            graph = PlayableGraph.Create("crab"); graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime); mixer = AnimationMixerPlayable.Create(graph, Names.Length);
            foreach (var c in found)
            {
                if (c == null || c.legacy) continue; string name = c.name.Substring(c.name.LastIndexOf('|') + 1); int i = Array.FindIndex(Names, n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase)); if (i < 0 || length[i] > 0f) continue;
                clips[i] = AnimationClipPlayable.Create(graph, c); clips[i].SetApplyFootIK(false); clips[i].SetSpeed(0d); length[i] = Mathf.Max(0.01f, c.length); graph.Connect(clips[i], 0, mixer, i); animated = true;
            }
            AnimationPlayableOutput.Create(graph, "crab", animator).SetSourcePlayable(mixer); graph.Play();
        }

        internal void End() { if (graph.IsValid()) graph.Destroy(); }
        void Hide() { if (shown) { shown = false; root.gameObject.SetActive(false); } }
        /// It starts, or reaches up for something.
        internal void Hop() => hop = 0f;

        /// along: metres a second over the ground towards its own right, less than nothing to its left.
        internal void Show(LegCrabPhase phase, bool laden, Vector3 at, Vector3 up, float yaw, float along, float dt)
        {
            if (phase != was) { since = 0f; if (phase == LegCrabPhase.Fleeing) hop = 0f; was = phase; }
            since += dt; hop += dt;
            // Gone into the sand, once it has finished digging.
            if (phase == LegCrabPhase.Buried && (since > (length[(int)Act.Burrow] > 0f ? length[(int)Act.Burrow] : 0.8f) || !shown)) { Hide(); return; }
            if (!shown) { shown = true; root.gameObject.SetActive(true); for (int i = 0; i < weight.Length; i++) weight[i] = 0f; hop = 9f; }
            // Without the model there is nothing that digs: the box goes up and down.
            if (!animated) at -= up * (phase == LegCrabPhase.Buried ? since * 0.5f : phase == LegCrabPhase.Stirring ? Mathf.Max(0f, 0.5f - since * 0.45f) : 0f);
            root.SetPositionAndRotation(at, Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0f, yaw, 0f));
            if (!animated) return;
            bool runs = Mathf.Abs(along) > 0.12f, hops = hop < length[(int)Act.Hop] && !runs;
            int now = (int)(phase == LegCrabPhase.Buried ? Act.Burrow : phase == LegCrabPhase.Stirring ? Act.Emerge : hops ? Act.Hop : laden ? runs ? Act.CarryRun : Act.CarryIdle : runs ? Act.Run : Act.Idle);
            if (length[now] <= 0f) now = (int)Act.Idle;
            // What happens once starts at its beginning, and at once if it was hidden.
            time[(int)Act.Burrow] = time[(int)Act.Emerge] = since; time[(int)Act.Hop] = hop;
            time[(int)Act.Idle] += dt; time[(int)Act.CarryIdle] += dt; time[(int)Act.Run] += dt * along / RunPace; time[(int)Act.CarryRun] += dt * along / LadenPace;
            float all = 0f; for (int i = 0; i < weight.Length; i++) { weight[i] = Mathf.MoveTowards(weight[i], i == now ? 1f : 0f, dt * Blend); all += weight[i]; }
            if (all < 0.99f && since < 0.05f) { for (int i = 0; i < weight.Length; i++) weight[i] = i == now ? 1f : 0f; all = 1f; }
            for (int i = 0; i < weight.Length; i++)
            {
                if (length[i] <= 0f) continue; mixer.SetInputWeight(i, all > 0f ? weight[i] / all : i == now ? 1f : 0f);
                bool once = i >= (int)Act.Hop; clips[i].SetTime(once ? Mathf.Min(time[i], length[i]) : Mathf.Repeat(time[i], length[i]));
            }
        }
    }
}
