// What the shark looks like needs the engine. Here it only has a place, and says so if that isn't one.
using UnityEngine;
namespace Ahoy.AtSea
{
    sealed class SharkBody
    {
        readonly Transform root; internal Vector3 At { get; private set; } internal float Low => 0f; internal Vector3 Fin => At;
        internal static void Ahead() { }
        internal SharkBody(Transform under) { root = new GameObject("shark").transform; root.SetParent(under, false); }
        internal void End() { }
        internal void Show(LegSea sea, in SharkState s, Transform raft, float before, float dt) { if (s.Phase == SharkPhase.None) return; At = sea.Plan.World(s.At - Chart2.Dir(s.Heading) * 2.275f); if (float.IsNaN(At.x + At.y + At.z)) Debug.LogError("the shark is nowhere"); root.SetPositionAndRotation(At, Quaternion.Euler(0f, s.Heading, 0f)); }
    }
}
