// What the real Captain and CameraRig ask of Unity beyond the stand-in engine, and the looks of the crew and the island.
using System;
using System.Diagnostics;
using Ahoy.AtSea;
using UnityEngine;
namespace UnityEngine
{
    public sealed class ControllerColliderHit { public Collider collider; public Vector3 normal, point, moveDirection; public GameObject gameObject => collider.gameObject; public Rigidbody rigidbody => null; }
    public struct GradientColorKey { public GradientColorKey(Color c, float t) { } } public struct GradientAlphaKey { public GradientAlphaKey(float a, float t) { } }
    public sealed class Gradient { public void SetKeys(GradientColorKey[] c, GradientAlphaKey[] a) { } }
}
namespace UnityEngine.Rendering.Universal
{
    public enum AntialiasingMode { None, SubpixelMorphologicalAntiAliasing } public enum AntialiasingQuality { Low, High }
    public sealed class UniversalAdditionalCameraData { public bool renderPostProcessing; public AntialiasingMode antialiasing; public AntialiasingQuality antialiasingQuality; }
    public static class CameraMore { public static UniversalAdditionalCameraData GetUniversalAdditionalCameraData(this Camera c) => new UniversalAdditionalCameraData(); }
}
namespace Ahoy { public static class Look { public static Vector3? SunOverride; public static float? StormOverride, RainOverride; public static void Cut() { } } }
namespace Ahoy.AtSea
{
    public sealed class IslandView : MonoBehaviour
    {
        public Find Find { get; private set; } public IslandShape Shape { get; private set; } public bool Solid => true;
        public static IslandView Create(Find f, IslandShape shape, Transform parent)
        {
            var v = new GameObject("Island").AddComponent<IslandView>(); v.transform.SetParent(parent, false); v.transform.localPosition = new Vector3(f.At.x, 0f, f.At.y); v.transform.localRotation = Quaternion.Euler(0f, f.Facing, 0f); v.Find = f; v.Shape = shape; return v;
        }
        public void Watch(float d) { } public bool Work(Stopwatch c, double ms) => false;
    }
}
namespace Ahoy
{
    public enum CrewAct { Cling, Wave, Leap, Run, Sit, Cheer, Work, Turn, Down, Swim, Refuse }
    public sealed class CrewLook { public string Model; public Color Coat, Skin, Hair, Legs; public Action<Transform> Extras; public float RunSpeed, SwimSpeed, StrokeAt, Hip, Arm, Thick, Shoulder, ShoulderUp, Feet, Head, Stoop, Swing, Beat; public int Strokes; public Vector3 Torso, Skull; public static readonly CrewLook Oda = new CrewLook(), Doc = new CrewLook(); }
    public sealed class CrewBody { public bool Stroke => false; public CrewBody(Transform p, CrewLook l, CrewAct a) { } public void Dispose() { } public void Snap(CrewAct a) { } public void Stride(CrewAct a, float s, float dt) { } public void Tick(CrewAct a, float s, float dt) { } }
    public static class CaptainModel { public static ICaptainBody TryLoad(Transform p, bool friend = false) => null; }
    /// Nobody touches anything unless the test says so.
    public sealed class InputReader { public static bool JumpHeld, ThrowHeld, DebugViewDown; public static float LookFriction = 1f; }
    public static class FriendCoat { public static void PutOn(GameObject g) { } }
    public sealed class CaptainStandIn : ICaptainBody
    {
        public CaptainStandIn(Transform p, bool friend = false) { Root = Make(p, Vector3.zero); HandL = Make(Root, new Vector3(-0.4f, 0.8f, 0.3f)); HandR = Make(Root, new Vector3(0.4f, 0.8f, 0.3f)); Carry = Make(Root, new Vector3(0, 1f, 0.4f)); Head = Make(Root, new Vector3(0, 1.5f, 0)); }
        static Transform Make(Transform p, Vector3 at) { var t = new GameObject("joint").transform; t.SetParent(p, false); t.localPosition = at; return t; }
        public Transform Root { get; } public Transform HandL { get; } public Transform HandR { get; } public Transform Carry { get; } public Transform Head { get; }
        public void Tick(in CaptainPose p, float dt) { } public void Throw(float r) { } public void Grab() { } public void Snap() { } public void Dispose() { }
    }
    /// Throwing isn't what is tried here.
    public sealed class CaptainAim
    {
        public enum Landing { Air, Solid, Water, Raft } public struct Plan { public Vector3 Origin, Velocity, Point, Normal; public float Time; public Landing Lands; }
        public Plan Current => default; public float Grip => 0f; public bool Ready => false; public CaptainAim(CaptainHands h, Transform p) { } public void Dispose() { } public void Hide() { } public void TrackRaft(float dt) { } public void Guide(float dt) { }
        public Plan Solve(ItemObject i, Vector3 e, Vector3 l, Vector3 f, bool r) => default; public bool Quick(ItemObject i, Vector3 l, Vector3 f, bool r, out Plan p) { p = default; return false; } public void SeeHome(ItemObject i, float s) { } public void Draw(bool a, ItemObject i, Vector3 e, Vector3 l, Vector3 f, bool r, float dt) { }
    }
}
