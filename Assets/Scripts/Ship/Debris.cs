using System.Collections.Generic;
using UnityEngine;

namespace Ahoy
{
    /// <summary>Splinters: a few planks thrown up that tumble, fall and are gone. For show only, no colliders.</summary>
    [DefaultExecutionOrder(-600)]
    public sealed class Debris : MonoBehaviour
    {
        struct Bit { public Transform T; public Vector3 V, Spin; public float Life; }

        static Debris _me;
        static readonly Dictionary<Color, Material> Paints = new Dictionary<Color, Material>();
        readonly List<Bit> _bits = new List<Bit>();
        readonly Stack<Transform> _spare = new Stack<Transform>();
        Mesh _cube;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _me = null; Paints.Clear(); }

        void Awake()
        {
            _me = this;
            _cube = ShipBuilder.Column("splinter", new[] { new Vector2(-0.5f, -0.5f), new Vector2(0.5f, -0.5f), new Vector2(0.5f, 0.5f), new Vector2(-0.5f, 0.5f) }, new[] { 0.5f, 0.5f, 0.5f, 0.5f }, -0.5f);
        }

        public static void Burst(Vector3 at, int count, float size, Color tint, Vector3 push)
        {
            if (_me == null) return;
            if (!Paints.TryGetValue(tint, out var paint) || paint == null) Paints[tint] = paint = Art.Paint(tint);
            for (int i = 0; i < count; i++)
            {
                var t = _me._spare.Count > 0 ? _me._spare.Pop() : ShipBuilder.Show("splinter", _me._cube, paint, _me.transform).transform;
                t.GetComponent<Renderer>().sharedMaterial = paint;
                t.gameObject.SetActive(true);
                var r = Random.insideUnitSphere;
                t.SetPositionAndRotation(at + r * 0.4f, Random.rotation);
                t.localScale = new Vector3(size * Random.Range(0.2f, 0.45f), size * 0.18f, size * Random.Range(0.8f, 2f));
                _me._bits.Add(new Bit { T = t, V = push * Random.Range(0.5f, 1.1f) + new Vector3(r.x, Mathf.Abs(r.y), r.z) * 4f, Spin = Random.insideUnitSphere * 600f, Life = 1.6f });
            }
        }

        public void Clear()
        {
            foreach (var b in _bits) Put(b.T);
            _bits.Clear();
        }

        void Put(Transform t) { t.gameObject.SetActive(false); _spare.Push(t); }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = _bits.Count - 1; i >= 0; i--)
            {
                var b = _bits[i];
                b.Life -= dt;
                if (b.Life <= 0f || ShipSolids.WaterDepth(b.T.position) > 0.4f) { Put(b.T); _bits.RemoveAt(i); continue; }
                b.V += ShipMotion.Gravity * dt;
                b.T.position += b.V * dt;
                b.T.Rotate(b.Spin * dt, Space.World);
                if (b.Life < 0.3f) b.T.localScale *= Mathf.Exp(-9f * dt);
                _bits[i] = b;
            }
        }
    }
}
