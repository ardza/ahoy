using UnityEngine;

namespace Ahoy.Audio
{
    /// <summary>
    /// Being under the hill: the wind stays outside, the sea is far off, the air has a low note, now and then a drop falls, and anything
    /// with a place rings a little. All of it follows ShipProbe.Cave at the ears, and costs nothing in the open.
    /// </summary>
    public static class Cave
    {
        internal static Vector3 Middle; internal static float Wide; internal static bool Has;

        /// The pool's middle in the world, and how wide it is. Its height is the sea's.
        public static void Pool(Vector3 middle, float radius) { Middle = middle; Wide = radius; Has = true; }
        public static void Gone() => Has = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => Has = false;
    }

    sealed class CaveSound
    {
        readonly AudioRoot _root; readonly AudioSource _air, _pool; readonly AudioReverbZone _ring; float _in, _drip = 2f;

        /// 0 in the open to 1 under the hill.
        public float In => _in;

        public CaveSound(AudioRoot root, Transform ears)
        {
            _root = root; _air = root.Bed("Cave air", "Audio/Loops/cave_air", true); _pool = root.Bed("Cave pool", "Audio/Loops/cave_pool", true);
            _pool.spatialBlend = 1f; _pool.dopplerLevel = 0f; _pool.rolloffMode = AudioRolloffMode.Logarithmic; _pool.minDistance = 3f; _pool.maxDistance = 40f; _pool.spread = 90f;
            var go = new GameObject("Cave ring"); go.transform.SetParent(ears, false); _ring = go.AddComponent<AudioReverbZone>(); _ring.enabled = false; _ring.minDistance = 50f; _ring.maxDistance = 60f;
            _ring.reverbPreset = AudioReverbPreset.User; _ring.roomHF = -1100; _ring.roomLF = -300; _ring.decayTime = 1.7f; _ring.decayHFRatio = 0.55f; _ring.reflections = -900; _ring.reflectionsDelay = 0.012f; _ring.reverb = -500; _ring.reverbDelay = 0.022f; _ring.diffusion = 88f; _ring.density = 100f; _ring.room = -10000;
        }

        public void Clear() { _in = 0f; Show(0f); }

        public void Tick(float dt, float gain, Vector3 ears)
        {
            var probe = ShipMotion.AtSea ? ShipProbe.Cave : null; float want = probe != null ? Mathf.Clamp01(probe(ears)) : 0f;
            if (want <= 0f && _in <= 0f) return;
            _in = Mathf.MoveTowards(Mathf.Lerp(want, _in, Mathf.Exp(-3f * dt)), want, dt * 0.05f); Show(gain);
            if (probe == null || _in < 0.6f || (_drip -= dt) > 0f) return;

            // Never regular, sometimes two close together.
            _drip = Random.value < 0.2f ? Random.Range(0.3f, 0.8f) : Random.Range(2.2f, 7.5f);
            bool near = Cave.Has && (Cave.Middle - ears).sqrMagnitude < 14f * 14f;
            if (near && Random.value < 0.5f) { var o = Random.insideUnitCircle * Cave.Wide * 0.85f; _root.Shot("drip_pool", new Vector3(Cave.Middle.x + o.x, ShipMotion.SeaLevel, Cave.Middle.z + o.y), Random.Range(0.5f, 1f), 1f); return; }
            for (int i = 0; i < 4; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f), d = Random.Range(2.5f, 8f); var at = ears + new Vector3(Mathf.Sin(a) * d, -0.9f, Mathf.Cos(a) * d);
                if (probe(at) > 0.6f) { _root.Shot("drip_rock", at, Random.Range(0.45f, 1f), 1f); return; }
            }
        }

        void Show(float gain)
        {
            Loop(_air, _in * _in * 0.5f * gain); if (Cave.Has) _pool.transform.position = new Vector3(Cave.Middle.x, ShipMotion.SeaLevel, Cave.Middle.z); Loop(_pool, Cave.Has ? _in * 0.8f * gain : 0f);
            bool on = _in > 0.02f; if (_ring.enabled != on) _ring.enabled = on; if (on) _ring.room = (int)Mathf.Lerp(-4500f, -1000f, Mathf.Sqrt(_in));
        }

        static void Loop(AudioSource s, float volume)
        {
            s.volume = volume; if (s.clip == null) return;
            if (volume > 0.002f && !s.isPlaying) { s.time = Random.Range(0f, s.clip.length * 0.9f); s.Play(); } else if (volume <= 0.002f && s.isPlaying) s.Stop();
        }
    }
}
