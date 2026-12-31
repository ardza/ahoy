// As much of the engine as a run needs: objects that wake, tick in order and are destroyed at the end of the frame, places within
// places, and things that fall, slide and land on the ship's floors. No walls and no turning over.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
namespace UnityEngine
{
    [AttributeUsage(AttributeTargets.All)] public sealed class DefaultExecutionOrder : Attribute { public readonly int Order; public DefaultExecutionOrder(int o) { Order = o; } }
    [AttributeUsage(AttributeTargets.All)] public sealed class RequireComponent : Attribute { public RequireComponent(Type t) { } }
    [AttributeUsage(AttributeTargets.All)] public sealed class SerializeField : Attribute { }
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public sealed class RuntimeInitializeOnLoadMethodAttribute : Attribute { public readonly RuntimeInitializeLoadType When; public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { When = t; } }
    public enum RuntimeInitializeLoadType { SubsystemRegistration, AfterAssembliesLoaded, BeforeSceneLoad, AfterSceneLoad }
    public enum FindObjectsInactive { Exclude, Include } public enum FindObjectsSortMode { None }
    public class Object
    {
        internal bool Dead; string _name = ""; public virtual string name { get => _name; set => _name = value; }
        public static bool operator ==(Object a, Object b) => ReferenceEquals(a, b) || (a is null || a.Dead) && (b is null || b.Dead); public static bool operator !=(Object a, Object b) => !(a == b);
        public override bool Equals(object o) => ReferenceEquals(this, o); public override int GetHashCode() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);
        public static implicit operator bool(Object o) => !(o is null) && !o.Dead;
        public static void Destroy(Object o) { if (o != null) Engine.Doomed.Add(o); } public static void DontDestroyOnLoad(Object o) { } public static T FindFirstObjectByType<T>() where T : Object => Engine.Objects.SelectMany(g => g.All).OfType<T>().FirstOrDefault(c => !c.Dead); public static T[] FindObjectsByType<T>(FindObjectsInactive i, FindObjectsSortMode s) where T : Object => Engine.Objects.Where(g => !g.Dead).SelectMany(g => g.All).OfType<T>().Where(c => !c.Dead).ToArray(); public static T Instantiate<T>(T o, Transform p, bool w) where T : Object => throw new NotSupportedException();
    }
    public sealed class MissingReferenceException : Exception { public MissingReferenceException(string m) : base(m) { } }
    public class Component : Object
    {
        public override string name { get => gameObject is null ? base.name : gameObject.name; set { if (gameObject is null) base.name = value; else gameObject.name = value; } }
        /* As in Unity: a thing that was destroyed has no place any more. */ public GameObject gameObject; public Transform transform => Dead ? throw new MissingReferenceException(GetType().Name + " was destroyed") : gameObject.transform; public T GetComponent<T>() => gameObject.GetComponent<T>(); public bool TryGetComponent<T>(out T c) { c = GetComponent<T>(); return c != null; }
        public void GetComponentsInChildren<T>(bool inactive, List<T> into) => gameObject.GetComponentsInChildren(inactive, into);
        public T[] GetComponents<T>() => gameObject.All.OfType<T>().ToArray(); public T GetComponentInChildren<T>(bool inactive = false) => GetComponentsInChildren<T>(inactive).FirstOrDefault(); public T[] GetComponentsInChildren<T>(bool inactive = false) => gameObject.GetComponentsInChildren<T>(inactive);
        public T GetComponentInParent<T>() { for (var t = transform; t is object; t = t.parent) { var c = t.GetComponent<T>(); if (c != null) return c; } return default; }
    }
    public class Behaviour : Component { bool _on = true; public bool enabled { get => _on; set { _on = value; if (this is MonoBehaviour m) Engine.Wake(m); } } public bool isActiveAndEnabled => enabled && gameObject.activeInHierarchy; }
    public class MonoBehaviour : Behaviour { internal bool Woken, Started, Live; internal Engine.Kind Kind; }
    public sealed class GameObject : Object
    {
        internal readonly List<Component> All = new List<Component>(); public readonly Transform transform; bool _on = true; public int layer; public string tag = "";
        public GameObject(string n) { name = n; transform = new Transform { gameObject = this }; All.Add(transform); Engine.Objects.Add(this); } public GameObject() : this("") { }
        public bool activeSelf => _on; public bool activeInHierarchy { get { for (var t = transform; t is object; t = t.parent) if (!t.gameObject._on || t.gameObject.Dead) return false; return true; } }
        public void SetActive(bool on) { if (_on == on) return; _on = on; Engine.WakeAll(transform); }
        public T AddComponent<T>() where T : Component { var c = (T)Activator.CreateInstance(typeof(T), true); c.gameObject = this; c.name = name; All.Add(c); if (c is Rigidbody b) Engine.Bodies.Add(b); if (c is MonoBehaviour m) { m.Kind = Engine.KindOf(typeof(T)); Engine.Scripts.Add(m); Engine.Sorted = false; Engine.Wake(m); } return c; }
        public T GetComponent<T>() { foreach (var c in All) if (!c.Dead && c is T t) return t; return default; }
        public T GetComponentInChildren<T>(bool inactive = false) { var l = GetComponentsInChildren<T>(inactive); return l.Length > 0 ? l[0] : default; }
        public void GetComponentsInChildren<T>(bool inactive, List<T> into) { into.Clear(); into.AddRange(GetComponentsInChildren<T>(inactive)); }
        public T[] GetComponentsInChildren<T>(bool inactive = false) { var l = new List<T>(); Find(transform, l, inactive, true); return l.ToArray(); }
        static void Find<T>(Transform t, List<T> l, bool all, bool top) { if (!all && !(top ? t.gameObject.activeInHierarchy : t.gameObject._on)) return; foreach (var c in t.gameObject.All) if (!c.Dead && c is T x) l.Add(x); foreach (var k in t.Kids) Find(k, l, all, false); }
        public static GameObject CreatePrimitive(PrimitiveType p) { var g = new GameObject(p.ToString()); g.AddComponent<BoxCollider>(); g.AddComponent<MeshRenderer>(); return g; }
    }
    public enum PrimitiveType { Cube, Sphere, Capsule, Cylinder } public enum Space { World, Self }
    public sealed class Transform : Component, System.Collections.IEnumerable
    {
        internal readonly List<Transform> Kids = new List<Transform>(); Transform _p; Vector3 _pos, _scale = Vector3.one; Quaternion _rot = Quaternion.identity;
        public System.Collections.IEnumerator GetEnumerator() => Kids.ToArray().GetEnumerator();
        public Transform parent { get => _p; set => SetParent(value, true); } public int childCount => Kids.Count; public Transform GetChild(int i) => Kids[i];
        public Vector3 localPosition { get => _pos; set => _pos = Good(value); } public Quaternion localRotation { get => _rot; set => _rot = value.normalized; } public Vector3 localScale { get => _scale; set => _scale = value; } public Vector3 lossyScale => _p is null ? _scale : Vector3.Scale(_p.lossyScale, _scale);
        static Vector3 Good(Vector3 v) { if (float.IsNaN(v.x + v.y + v.z)) throw new Exception("a place that is not a number"); return v; }
        public Vector3 position { get => _p is null ? _pos : _p.TransformPoint(_pos); set => localPosition = _p is null ? value : _p.InverseTransformPoint(value); }
        public Quaternion rotation { get => _p is null ? _rot : _p.rotation * _rot; set => localRotation = _p is null ? value : Quaternion.Inverse(_p.rotation) * value; }
        public Vector3 eulerAngles { get => rotation.eulerAngles; set => rotation = Quaternion.Euler(value); } public Vector3 localEulerAngles { get => _rot.eulerAngles; set => _rot = Quaternion.Euler(value); } public Vector3 up => rotation * Vector3.up; public Vector3 forward => rotation * Vector3.forward; public Vector3 right => rotation * Vector3.right;
        public void SetPositionAndRotation(Vector3 p, Quaternion r) { position = p; rotation = r; } public void SetLocalPositionAndRotation(Vector3 p, Quaternion r) { localPosition = p; localRotation = r; }
        public Vector3 TransformPoint(Vector3 v) => position + rotation * Vector3.Scale(lossyScale, v); public Vector3 TransformDirection(Vector3 v) => rotation * v; public Vector3 TransformVector(Vector3 v) => rotation * Vector3.Scale(lossyScale, v);
        static float Under(float a, float b) => MathF.Abs(b) < 1e-9f ? 0f : a / b; Vector3 Un(Vector3 v) { var s = lossyScale; return new Vector3(Under(v.x, s.x), Under(v.y, s.y), Under(v.z, s.z)); }
        public Vector3 InverseTransformPoint(Vector3 v) => Un(Quaternion.Inverse(rotation) * (v - position)); public Vector3 InverseTransformDirection(Vector3 v) => Quaternion.Inverse(rotation) * v; public Vector3 InverseTransformVector(Vector3 v) => Un(Quaternion.Inverse(rotation) * v);
        public void SetParent(Transform p, bool stay = true) { if (p is object && p.gameObject.Dead) p = null; var at = position; var turn = rotation; if (_p is object) _p.Kids.Remove(this); _p = p; if (p is object) p.Kids.Add(this); if (stay) SetPositionAndRotation(at, turn); Engine.WakeAll(this); }
        public bool IsChildOf(Transform o) { for (var t = this; t is object; t = t._p) if (ReferenceEquals(t, o)) return true; return false; } public void Rotate(Vector3 axis, float deg, Space s) { if (s == Space.World) rotation = Quaternion.AngleAxis(deg, axis) * rotation; else localRotation = _rot * Quaternion.AngleAxis(deg, axis); } public void Rotate(Vector3 e, Space s = Space.Self) { if (s == Space.World) rotation = Quaternion.Euler(e) * rotation; else localRotation = _rot * Quaternion.Euler(e); }
    }
    public class PhysicsMaterial : Object { public PhysicsMaterial(string n) { } public float staticFriction, dynamicFriction, bounciness; public PhysicsMaterialCombine frictionCombine, bounceCombine; } public enum PhysicsMaterialCombine { Average, Minimum, Multiply, Maximum }
    public class Collider : Component { public bool enabled = true, isTrigger; public PhysicsMaterial sharedMaterial; public Rigidbody attachedRigidbody => GetComponentInParent<Rigidbody>(); public Bounds bounds => new Bounds(transform.position, Vector3.one); }
    public sealed class BoxCollider : Collider { public Vector3 center, size = Vector3.one; } public sealed class CapsuleCollider : Collider { public Vector3 center; public float radius, height; public int direction; } public sealed class MeshCollider : Collider { public bool convex; public Mesh sharedMesh; }
#if !GROUND // tools/tests/shore has ground to walk on and brings its own
    public sealed class CharacterController : Collider { public float height, radius; }
#endif
    public enum RigidbodyInterpolation { None, Interpolate, Extrapolate } public enum CollisionDetectionMode { Discrete, Continuous, ContinuousDynamic, ContinuousSpeculative } public enum ForceMode { Force, Acceleration, Impulse, VelocityChange }
    public enum RigidbodyConstraints { None = 0, FreezeAll = 126 }
    public sealed class Rigidbody : Component
    {
        internal Vector3 V, Push; internal bool Touching, Asleep; float _still; bool _kin;
        public bool isKinematic { get => _kin; set { _kin = value; if (value) V = Vector3.zero; Asleep = false; Touching = false; } }
        public Vector3 linearVelocity { get => V; set { if (_kin) throw new Exception("speed set on a kinematic body: " + name); if (float.IsNaN(value.x + value.y + value.z)) throw new Exception("bad speed"); V = value; Asleep = false; } } public Vector3 angularVelocity { get => default; set { if (_kin) throw new Exception("spin set on a kinematic body: " + name); } }
        public Vector3 position { get => transform.position; set => transform.position = value; } public Quaternion rotation { get => transform.rotation; set => transform.rotation = value; }
        public float mass = 1, linearDamping, angularDamping, maxDepenetrationVelocity; public Vector3 centerOfMass; public CollisionDetectionMode collisionDetectionMode; public RigidbodyInterpolation interpolation; public bool useGravity = true;
        public RigidbodyConstraints constraints; public bool IsSleeping() => Asleep; public void WakeUp() => Asleep = false; public void Sleep() => Asleep = true; public void AddForce(Vector3 f, ForceMode m = ForceMode.Force) { if (m == ForceMode.VelocityChange) V += f; else Push += m == ForceMode.Acceleration ? f : f / mass; } public void AddTorque(Vector3 f, ForceMode m = ForceMode.Force) { }
        internal void Step(float dt)
        {
            if (_kin || Asleep || constraints == RigidbodyConstraints.FreezeAll || !gameObject.activeInHierarchy) { Push = default; return; }
            V += (Physics.gravity + Push) * dt; Push = default; V *= 1f - linearDamping * dt; var p = transform.position; float floor = Engine.Floor(p + Vector3.up * 0.3f); p += V * dt;
            bool on = p.y <= floor + 0.002f; if (on) { p.y = floor; if (V.y < 0) V.y = 0; var g = Physics.gravity; float grip = 0.42f * -g.y * dt, s = MathF.Sqrt(V.x * V.x + V.z * V.z), k = s <= grip ? 0 : (s - grip) / s; V.x *= k; V.z *= k; }
            transform.position = p; if (on && !Touching) Engine.Touch(this); Touching = on; _still = on && V.sqrMagnitude < 1e-4f ? _still + dt : 0; Asleep = _still > 0.5f;
        }
    }
    public sealed class Collision { public Transform transform; public GameObject gameObject => transform.gameObject; public Collider collider; public Vector3 relativeVelocity; } public struct RaycastHit { public float distance; public Vector3 point, normal; public Collider collider; public Rigidbody rigidbody; } public enum QueryTriggerInteraction { UseGlobal, Ignore, Collide }
    public static partial class Physics
    {
        public const int AllLayers = -1; public static Vector3 gravity = new Vector3(0, -9.81f, 0); public static void SyncTransforms() { } public static void IgnoreCollision(Collider a, Collider b, bool i) { if (a == null || b == null) throw new Exception("ignoring nothing"); }
#if !GROUND
        public static int RaycastNonAlloc(Vector3 a, Vector3 d, RaycastHit[] h, float l, int m, QueryTriggerInteraction q) => 0; public static int SphereCastNonAlloc(Vector3 a, float r, Vector3 d, RaycastHit[] h, float l, int m, QueryTriggerInteraction q) => 0; public static int OverlapCapsuleNonAlloc(Vector3 a, Vector3 b, float r, Collider[] h, int m, QueryTriggerInteraction q) => 0;
#endif
    }
    public struct Color32 { public byte r, g, b, a; public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; } }
    public enum TextureFormat { RGBA32, Alpha8, RGB24 } public enum TextureWrapMode { Clamp, Repeat } public enum FilterMode { Point, Bilinear, Trilinear } public sealed class Texture2D : Texture { public Texture2D(int w, int h, TextureFormat f = 0, bool m = false) { } public TextureWrapMode wrapMode; public FilterMode filterMode; public void SetPixel(int x, int y, Color c) { } public void SetPixels(Color[] c) { } public void Apply(bool a = true, bool b = false) { } }
    public class Mesh : Object { public Vector3[] vertices, normals; public Vector2[] uv; public int[] triangles; public Color[] colors; public void SetVertices(List<Vector3> v) { } public void SetTriangles(List<int> t, int s) { } public void RecalculateNormals() { } public void RecalculateBounds() { } } public class Shader : Object { public static Shader Find(string n) => new Shader(); public static int PropertyToID(string n) => n.GetHashCode(); } public class Texture : Object { }
    public class Material : Object { public Color color; public Texture mainTexture; public Material(Shader s) { } public Material(Material m) { } public bool HasProperty(string n) => false; public void SetColor(string n, Color c) { } } public class Renderer : Behaviour { public Material[] sharedMaterials = new Material[0]; public Material sharedMaterial, material; public Rendering.ShadowCastingMode shadowCastingMode; public bool receiveShadows; } public sealed class MeshRenderer : Renderer { } public sealed class MeshFilter : Component { public Mesh sharedMesh, mesh; }
    public sealed class LineRenderer : Renderer { public int positionCount, numCapVertices; public bool useWorldSpace; public float widthMultiplier, startWidth, endWidth; public void SetPosition(int i, Vector3 p) { } } public sealed class Light : Behaviour { public LightType type; public Color color; public float range, intensity, spotAngle, innerSpotAngle, shadowNearPlane, shadowStrength, shadowBias; public LightShadows shadows; } public enum LightType { Point, Spot, Directional } public enum LightShadows { None, Hard, Soft } public sealed class Camera : Behaviour { public float nearClipPlane, farClipPlane, fieldOfView; public CameraClearFlags clearFlags; public bool allowHDR; } public enum CameraClearFlags { Skybox } public sealed class AudioListener : Behaviour { }
    public sealed class ResourceRequest { } public static class Resources { public static ResourceRequest LoadAsync<T>(string p) where T : class => new ResourceRequest(); public static T Load<T>(string p) where T : class => null; public static T[] LoadAll<T>(string p) where T : class => new T[0]; } public static class PlayerPrefs { static readonly System.Collections.Generic.Dictionary<string, string> _words = new System.Collections.Generic.Dictionary<string, string>(); public static string GetString(string k, string or) => _words.TryGetValue(k, out var v) ? v : or; public static void SetString(string k, string v) => _words[k] = v; static readonly Dictionary<string, int> D = new Dictionary<string, int>(); public static int GetInt(string k, int d = 0) => D.TryGetValue(k, out int v) ? v : d; public static void SetInt(string k, int v) => D[k] = v; static readonly Dictionary<string, float> F = new Dictionary<string, float>(); public static float GetFloat(string k, float d = 0f) => F.TryGetValue(k, out float v) ? v : d; public static void SetFloat(string k, float v) => F[k] = v; public static void DeleteKey(string k) { D.Remove(k); F.Remove(k); } public static void Save() { } }
    public static class Application { public static event Action quitting { add { } remove { } } public static bool runInBackground; public static string persistentDataPath => ""; public static bool isPlaying => true; } public static class Debug { public static void Log(object o) => Engine.Log.Add("" + o); public static void LogWarning(object o) => Log(o); public static void LogError(object o) => Engine.Errors.Add("" + o); }
    public static class Time { public static double Exact; public static float time => (float)Exact; public static double timeAsDouble => Exact; public static float deltaTime, unscaledDeltaTime, fixedDeltaTime = 0.02f, timeScale = 1; public static double Real; public static double realtimeSinceStartupAsDouble => Real; public static float unscaledTime => (float)Real; public static int frameCount; }

    public static class Engine
    {
        public sealed class Kind { public int Order; public Action<MonoBehaviour> Awake, OnEnable, OnDisable, Start, Update, LateUpdate, FixedUpdate, OnDestroy; public Action<MonoBehaviour, Collision> Touch; }
        internal static readonly List<GameObject> Objects = new List<GameObject>(); internal static readonly List<Rigidbody> Bodies = new List<Rigidbody>(); internal static readonly List<MonoBehaviour> Scripts = new List<MonoBehaviour>(); internal static readonly List<Object> Doomed = new List<Object>(); internal static bool Sorted;
        public static readonly List<string> Errors = new List<string>(), Log = new List<string>(); static readonly Dictionary<Type, Kind> Kinds = new Dictionary<Type, Kind>(); static double _fixed;
        /// Height of whatever a loose thing at p would land on.
        public static Func<Vector3, float> Floor = p => -1000f; static readonly Transform Deck = new GameObject("deck").transform;
        internal static Kind KindOf(Type t)
        {
            if (Kinds.TryGetValue(t, out var k)) return k; k = Kinds[t] = new Kind { Order = t.GetCustomAttribute<DefaultExecutionOrder>()?.Order ?? 0 };
            Action<MonoBehaviour> M(string n) { for (var b = t; b != typeof(MonoBehaviour); b = b.BaseType) { var m = b.GetMethod(n, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null); if (m != null) { var made = typeof(Engine).GetMethod(nameof(Bind), BindingFlags.Static | BindingFlags.NonPublic).MakeGenericMethod(b); return (Action<MonoBehaviour>)made.Invoke(null, new object[] { m }); } } return null; }
            k.Awake = M("Awake"); k.OnEnable = M("OnEnable"); k.OnDisable = M("OnDisable"); k.Start = M("Start"); k.Update = M("Update"); k.LateUpdate = M("LateUpdate"); k.FixedUpdate = M("FixedUpdate"); k.OnDestroy = M("OnDestroy");
            var c = t.GetMethod("OnCollisionEnter", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic); if (c != null) k.Touch = (m, x) => c.Invoke(m, new object[] { x }); return k;
        }
        static Action<MonoBehaviour> Bind<T>(MethodInfo m) where T : MonoBehaviour { var d = (Action<T>)Delegate.CreateDelegate(typeof(Action<T>), m); return x => d((T)x); }
        static void Do(Action<MonoBehaviour> a, MonoBehaviour m) { if (a == null) return; try { a(m); } catch (Exception e) { if (Errors.Count < 40) Errors.Add(e.ToString()); } }
        internal static void Wake(MonoBehaviour m) { bool on = !m.Dead && m.enabled && m.gameObject.activeInHierarchy; if (!m.Woken && m.gameObject.activeInHierarchy) { m.Woken = true; Do(m.Kind.Awake, m); } if (on == m.Live || !m.Woken) return; m.Live = on; Do(on ? m.Kind.OnEnable : m.Kind.OnDisable, m); }
        internal static void WakeAll(Transform t) { foreach (var c in t.gameObject.All.ToArray()) if (c is MonoBehaviour m) Wake(m); foreach (var k in t.Kids.ToArray()) WakeAll(k); }
        internal static void Touch(Rigidbody b) { foreach (var c in b.gameObject.All) if (c is MonoBehaviour m && m.Kind.Touch != null) m.Kind.Touch(m, new Collision { transform = Deck }); }
        static void Each(Func<Kind, Action<MonoBehaviour>> what, bool start) { if (!Sorted) { var s = Scripts.OrderBy(m => m.Kind.Order).ToList(); Scripts.Clear(); Scripts.AddRange(s); Sorted = true; } foreach (var m in Scripts.ToArray()) { if (!m.Live || m.Dead) continue; if (!m.Started) { if (!start) continue; m.Started = true; Do(m.Kind.Start, m); } Do(what(m.Kind), m); } }
        static void Kill(GameObject g) { if (g.Dead) return; foreach (var k in g.transform.Kids.ToArray()) Kill(k.gameObject); foreach (var c in g.All) { if (c is MonoBehaviour m && m.Woken && !m.Dead) { if (m.Live) { m.Live = false; Do(m.Kind.OnDisable, m); } Do(m.Kind.OnDestroy, m); } c.Dead = true; } g.Dead = true; g.transform.SetParent(null, true); }
        public static void Frame(double dt)
        {
            Time.Real += dt; Time.frameCount++; Time.unscaledDeltaTime = (float)dt; double d = dt * Time.timeScale; Time.deltaTime = (float)d; Time.Exact += d; _fixed += d;
            while (_fixed >= 0.02) { _fixed -= 0.02; Time.deltaTime = 0.02f; Each(k => k.FixedUpdate, false); foreach (var b in Bodies.ToArray()) if (!b.Dead) b.Step(0.02f); } Time.deltaTime = (float)d;
            Each(k => k.Update, true); Each(k => k.LateUpdate, false);
            for (int i = 0; i < Doomed.Count; i++) { if (Doomed[i] is GameObject g) Kill(g); else if (Doomed[i] is Component c && !c.Dead) { if (c is MonoBehaviour m && m.Woken) Do(m.Kind.OnDestroy, m); c.Dead = true; c.gameObject.All.Remove(c); } } if (Doomed.Count > 0) { Scripts.RemoveAll(m => m.Dead); Bodies.RemoveAll(m => m.Dead); Objects.RemoveAll(m => m.Dead); Doomed.Clear(); }
        }
        public static void Load() { foreach (RuntimeInitializeLoadType when in Enum.GetValues(typeof(RuntimeInitializeLoadType))) foreach (var t in typeof(Engine).Assembly.GetTypes()) if (!t.IsGenericType) foreach (var m in t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)) foreach (var a in m.GetCustomAttributes<RuntimeInitializeOnLoadMethodAttribute>()) if (a.When == when) m.Invoke(null, null); }
    }
}
namespace UnityEngine.Rendering { public enum ShadowCastingMode { Off, On, TwoSided, ShadowsOnly } }
namespace Ahoy { public static class Fx { public static void Puff(UnityEngine.Vector3 p, float size, UnityEngine.Color c) { } public static void Debris(UnityEngine.Vector3 p, float size) { } public static void Debris(UnityEngine.Vector3 p, float size, UnityEngine.Color c) { } public static void Splash(UnityEngine.Vector3 p, float size) { } } }

namespace Ahoy.Audio
{
    /// The line of the pole: how often it was told, and the last of it, for each captain.
    public static class Rod { public static int[] Told = new int[2]; public static float Line, Tension; public static void Tell(int who, UnityEngine.Vector3 tip, UnityEngine.Vector3 end, float line, float tension) { Told[who]++; Line = line; Tension = tension; } }
}
