// What a crab looks like needs the engine. Here it only has a place, and says so if that isn't one.
using UnityEngine;
namespace Ahoy.AtSea
{
    sealed class CrabBody
    {
        readonly Transform root; LegCrabPhase was; internal Transform Load { get; }
        internal static void Ahead() { }
        internal CrabBody(Transform under) { root = new GameObject("crab").transform; root.SetParent(under, false); Load = new GameObject("load").transform; Load.SetParent(root, false); Load.localPosition = new Vector3(0f, 0.7f, 0.05f); }
        internal void End() { } internal void Hop() { }
        internal void Show(LegCrabPhase phase, bool laden, Vector3 at, Vector3 up, float yaw, float along, float dt)
        {
            if (float.IsNaN(at.x + at.y + at.z + yaw + along)) Engine.Errors.Add("a crab is nowhere"); root.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f)); was = phase;
        }
    }
}
