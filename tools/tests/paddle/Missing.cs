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
    public enum CrewAct { Cling, Wave, Leap, Run, Sit, Cheer, Work, Turn, Down, Swim, Refuse, Haul, Jig, Smooth, GiveUp, Carry, Take, SadStart, Sad, SadEnd, SadLeftStart, SadLeft, SadLeftEnd }
    public sealed class CrewLook { public string Model; public Color Coat, Skin, Hair, Legs; public Action<Transform> Extras; public float RunSpeed, SwimSpeed, StrokeAt, Hip, Arm, Thick, Shoulder, ShoulderUp, Feet, Head, Stoop, Swing, Beat; public int Strokes; public Vector3 Torso, Skull; public static readonly CrewLook Oda = new CrewLook(), Doc = new CrewLook(); }
    public sealed class CrewBody { public static bool Dances; public CrewAct Now; public float RoundNow; public bool Has(CrewAct a) => Dances; public void At(CrewAct a, float round, float share, float dt) { Now = a; RoundNow = round; } public bool Stroke => false; public CrewBody(Transform p, CrewLook l, CrewAct a) { } public void Dispose() { } public void Snap(CrewAct a) { } public void Stride(CrewAct a, float s, float dt) { } public void Tick(CrewAct a, float s, float dt) { } }
    public static class CaptainModel { public static ICaptainBody TryLoad(Transform p, bool friend = false) => null; }
#if !DEVICES // tools/tests/friend presses real buttons
    /// Nobody touches anything unless the test says so.
    public sealed class InputReader { public static bool JumpHeld, ThrowHeld, DebugViewDown; public static float LookFriction = 1f; }
#endif
    public static class FriendCoat { public static void PutOn(GameObject g) { } }
    public sealed class CaptainStandIn : ICaptainBody, IAngler
    {
        /// With clips for fishing: the hands and the carry bone go where the finished clips have them, roughly.
        public static bool Clips; public bool Fishes => Clips; public FishClip Now = FishClip.None; public float At, Pulls;
        public void Fish(FishClip clip, float time, float pulls) { Now = clip; At = time; Pulls = pulls; }
        void Pose()
        {
            if (!Clips || Now == FishClip.None) { Carry.localPosition = new Vector3(0f, 0.86f, 0.34f); Carry.localRotation = Quaternion.identity; return; }
            float up = Now == FishClip.Draw ? Mathf.Lerp(40f, 125f, At / 0.8f) : Now == FishClip.Hold ? 125f : Now == FishClip.Cast ? Mathf.Lerp(125f, 25f, (At - 0.1f) / 0.43f) : Now == FishClip.Strike ? 70f : Now == FishClip.Pull ? Mathf.Lerp(40f, 62f, Pulls) : Now == FishClip.Show ? 80f : 28f;
            Carry.localPosition = new Vector3(0.06f, 0.82f, 0.26f); Carry.localRotation = Quaternion.Euler(-up, 0f, 0f); if (Now == FishClip.ShowBig) Carry.localRotation = Quaternion.identity;
            HandR.position = Carry.position; HandL.position = Now == FishClip.Show && At > 0.1f && At < 1.8f ? Root.TransformPoint(new Vector3(-0.12f, 0.95f, 0.34f)) : Carry.position - Carry.forward * 0.18f;
        }
        /// Bones where the real model has them, so that a reach can be measured.
        public CaptainStandIn(Transform p, bool friend = false)
        {
            Root = Make(p, Vector3.zero); Head = Make(Root, new Vector3(0f, 1.085f, 0.005f), "head"); Carry = Make(Root, new Vector3(0f, 0.86f, 0.34f), "carry"); Make(Head, new Vector3(-0.03f, 0.09f, 0.17f), "mouth_L"); Make(Head, new Vector3(0.03f, 0.09f, 0.17f), "mouth_R"); HandL = ArmOf(-1f, "L"); HandR = ArmOf(1f, "R");
        }
        readonly System.Collections.Generic.List<Transform> arms = new System.Collections.Generic.List<Transform>();
        Transform ArmOf(float m, string s)
        {
            var u = Make(Root, new Vector3(0.16f * m, 0.972f, -0.008f), "upper_arm_" + s); var f = Make(u, new Vector3(0.7f * m, -0.7f, -0.06f).normalized * 0.215f, "forearm_" + s); var h = Make(f, new Vector3(0.69f * m, -0.7f, 0.16f).normalized * 0.2f, "hand_" + s); arms.Add(u); arms.Add(f); arms.Add(h); return h;
        }
        static Transform Make(Transform p, Vector3 at, string name = "joint") { var t = new GameObject(name).transform; t.SetParent(p, false); t.localPosition = at; return t; }
        public Transform Root { get; } public Transform HandL { get; } public Transform HandR { get; } public Transform Carry { get; } public Transform Head { get; }
        public void Tick(in CaptainPose p, float dt) { foreach (var a in arms) a.localRotation = Quaternion.identity; for (int i = 0; i < arms.Count; i++) if (i == at.Count) at.Add(arms[i].localPosition); else arms[i].localPosition = at[i]; Pose(); } readonly System.Collections.Generic.List<Vector3> at = new System.Collections.Generic.List<Vector3>(); public void Throw(float r) { } public void Grab() { } public void Snap() { } public void Dispose() { }
    }
    /// Throwing isn't what is tried here.
    public sealed class CaptainAim
    {
        public enum Landing { Air, Solid, Water, Raft } public struct Plan { public Vector3 Origin, Velocity, Point, Normal; public float Time; public Landing Lands; }
        public Plan Current => default; public float Grip => 0f; public bool Ready => false; public CaptainAim(CaptainHands h, Transform p) { } public void Dispose() { } public void Hide() { } public void TrackRaft(float dt) { } public void Guide(float dt) { }
        public Plan Solve(ItemObject i, Vector3 e, Vector3 l, Vector3 f, bool r) => default; public bool Quick(ItemObject i, Vector3 l, Vector3 f, bool r, out Plan p) { p = default; return false; } public void SeeHome(ItemObject i, float s) { } public void Draw(bool a, ItemObject i, Vector3 e, Vector3 l, Vector3 f, bool r, float dt) { }
    }
}
namespace Ahoy.Audio
{
    /// Nobody listens here.
    public enum SharkPhase { None, Fin, Under, Rush, Hold, Swimmer, Dead }
    public static class Shark { public static void Tell(SharkPhase p, Vector3 at, float k) { } public static void Bites(Vector3 onRaft, float left) { } public static void Struck(bool blade, Vector3 at) { } public static void Off() { } }
}
namespace Ahoy
{
    /// Nobody looks here either.
    public static class SharkWater { public static void Show(in AtSea.SharkState s, float time, Vector3 at, float heading, float deep) { } public static void Clear() { } }
}
