using UnityEngine;
using UnityEngine.Rendering;

namespace Ahoy
{
    /// <summary>Rain, lightning, and spray thrown up wherever the sea hits the hull or the raft.</summary>
    sealed class WeatherSystem
    {
        const int Drops = 5200, Crowns = 700;
        static readonly int Amount = Shader.PropertyToID("_AhoyRainAmount"), Wind = Shader.PropertyToID("_AhoyWind"), Decks = Shader.PropertyToID("_AhoyDecks"), Hatch = Shader.PropertyToID("_AhoyHatch"), AftHatch = Shader.PropertyToID("_AhoyAftHatch");

        readonly GameObject _rain;
        // points along each side of the ship, just below the rail, where waves break
        readonly Vector3[] _probes = new Vector3[18];
        readonly float[] _last = new float[18], _rest = new float[18];
        float _nextFlash = 6f, _flash, _flashPeak, _flashAge = 99f, _thunderIn = -1f, _raftRest, _emberDebt, _bubbleDebt, _eyeWas, _burst, _blow;
        bool _night;
        Vector3 _flashDir = Vector3.forward, _thunderAt;

        /// Direction in sea space and strength, for the shaders.
        public Vector4 Flash => new Vector4(_flashDir.x, _flashDir.y, _flashDir.z, _flash);

        /// 1 while the lightning in the sky shows as a bolt, not only as lit cloud.
        public float Bolt { get; private set; }

        public WeatherSystem(Transform parent)
        {
            var go = new GameObject("Rain");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = RainMesh();
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = LookAssets.Make(LookAssets.Rain, "Rain");
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            _rain = go;
            for (int i = 0; i < _probes.Length; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f, z = Mathf.Lerp(-15.5f, 11.5f, (i / 2) / 8f);
                float bow = Mathf.Clamp01((z - 5f) / 8.75f);
                _probes[i] = new Vector3(side * (4.25f * Mathf.Pow(1f - bow * bow, 0.65f) + 0.15f), -0.8f, z);
            }
            Clear();
        }

        static Mesh RainMesh()
        {
            int n = Drops + Crowns;
            var v = new Vector3[n * 4]; var uv = new Vector2[n * 4]; var kind = new Vector2[n * 4]; var t = new int[n * 6];
            var rnd = new System.Random(11);
            for (int i = 0; i < n; i++)
            {
                bool drop = i < Drops;
                var seed = new Vector3((float)rnd.NextDouble(), (float)rnd.NextDouble(), (float)rnd.NextDouble());
                float order = drop ? i / (float)Drops : (i - Drops) / (float)Crowns;
                for (int c = 0; c < 4; c++)
                {
                    v[i * 4 + c] = seed;
                    uv[i * 4 + c] = new Vector2(c & 1, c >> 1);
                    kind[i * 4 + c] = new Vector2(drop ? 0f : 1f, order);
                }
                int a = i * 4, b = i * 6;
                t[b] = a; t[b + 1] = a + 2; t[b + 2] = a + 1; t[b + 3] = a + 1; t[b + 4] = a + 2; t[b + 5] = a + 3;
            }
            var m = new Mesh { name = "Rain", indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.DontSave };
            m.vertices = v; m.uv = uv; m.uv2 = kind; m.triangles = t;
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 4000f);
            m.UploadMeshData(true);
            return m;
        }

        public void Clear()
        {
            for (int i = 0; i < _last.Length; i++) { _last[i] = -9f; _rest[i] = 1f; }
            _flash = 0f; _flashAge = 99f; _thunderIn = -1f; _nextFlash = Random.Range(3f, 7f); _raftRest = 1f;
        }

        public void OnHazard(Hazard h)
        {
            if (h == Hazard.MastWarning) Strike(1f);
            else if (h == Hazard.LampsOut) Strike(0.8f);
        }

        void Strike(float strength)
        {
            // Mostly on the dark side of the sky, away from the sun.
            float a = Random.Range(-70f, 100f) * Mathf.Deg2Rad;
            if (_night)
            {
                // Behind the ship as the menu's camera sees her, clear of the words. About two in three show the bolt itself.
                a = Random.Range(30f, 66f) * Mathf.Deg2Rad;
                Bolt = Random.value < 0.65f ? 1f : 0f;
            }
            _flashDir = new Vector3(Mathf.Cos(a), 0.22f, -Mathf.Sin(a)).normalized;
            _flashAge = 0f;
            _flashPeak = strength;
            _thunderIn = Random.Range(0.35f, 1.6f);
            _thunderAt = ShipMotion.WorldToShip * (_flashDir * 60f);
            _nextFlash = Mathf.Lerp(13f, 5f, ShipMotion.Violence) * Random.Range(0.7f, 1.4f);
            if (_night) _nextFlash = Random.Range(2.2f, 4.8f); // each strike flickers three times, so never more than three in a second
            Look.RaiseLightning(ShipMotion.WorldToShip * _flashDir, strength);
        }

        public void TickLightning(float dt)
        {
            bool night = Look.NightOverride > 0.5f;
            if (night != _night) { _night = night; _flash = 0f; _flashAge = 99f; Bolt = 0f; _nextFlash = night ? 1.6f : Random.Range(3f, 7f); }
            if ((_nextFlash -= dt) <= 0f && (Look.StormOverride ?? ShipMotion.Violence) > 0.3f) Strike(Random.Range(0.55f, 1f));
            _flashAge += dt;
            // Two or three stutters then a fade. The calm option swells and fades once instead, never brighter than a third.
            if (LookSettings.CalmFlashes)
                _flash = _flashPeak * 0.3f * Mathf.SmoothStep(0f, 1f, _flashAge / 0.5f) * Mathf.Clamp01(1.6f - _flashAge);
            else
            {
                float a = _flashAge, f = Mathf.Exp(-a * 9f);
                if (a > 0.11f) f = Mathf.Max(f, 0.75f * Mathf.Exp(-(a - 0.11f) * 7f));
                if (a > 0.30f) f = Mathf.Max(f, 0.45f * Mathf.Exp(-(a - 0.30f) * 4.5f));
                _flash = f < 0.004f ? 0f : f * _flashPeak;
            }
            if (_thunderIn > 0f && (_thunderIn -= dt) <= 0f) Sfx.PlayAt("thunder", _thunderAt, 0.8f);
        }

        /// The gale behind the menu: seas bursting over the bow, and the tops of the waves torn off by the wind.
        void Batter(float dt, Camera cam)
        {
            var up = ShipMotion.WorldUp;
            var wind = ShipMotion.WorldToShip * new Vector3(0.83f, 0f, 0.55f);
            _burst -= dt;
            if (_burst <= 0f && ShipMotion.SeaDepth(new Vector3(0f, -2.6f, 12.8f)) > 0f)
            {
                _burst = Random.Range(1.5f, 2.6f);
                for (int i = 0; i < 5; i++)
                {
                    float side = i % 2 == 0 ? -1f : 1f, z = 13.4f - i * 0.9f;
                    var at = ShipMotion.SeaPoint(new Vector3(side * (0.5f + i * 0.55f), 0f, z));
                    Fx.WaveHit(at, up * 1.5f + new Vector3(side * 0.35f, 0f, 0.3f) + wind * 0.2f, Random.Range(1.9f, 2.7f));
                }
                Sfx.PlayAt("wave_hit", new Vector3(0f, 0f, 13f), 0.55f);
            }
            if (cam == null) return;
            for (_blow += dt * 26f; _blow > 1f; _blow -= 1f)
            {
                var eye = cam.transform;
                var at = eye.position + eye.forward * Random.Range(7f, 42f) + eye.right * Random.Range(-24f, 24f);
                var w = ShipMotion.ShipToWorld(at);
                if (ShipMotion.WaveHeight(w.x, w.z, ShipMotion.SeaTime) < 0.55f || ShipSolids.OverHull(at, 1f)) continue;
                Fx.Spindrift(ShipMotion.SeaPoint(at), wind * Random.Range(6f, 11f) + up * Random.Range(0.8f, 2.4f));
            }
        }

        public void Tick(float dt, Camera cam, LookGlobals g)
        {
            _rain.SetActive(g.Rain > 0.01f);
            float share = g.Rain * LookSettings.RainShare;
            Shader.SetGlobalVector(Amount, new Vector4(share, share * Mathf.Clamp01(g.Rain)));
            Shader.SetGlobalVector(Wind, new Vector4(Mathf.Lerp(Mathf.Lerp(3f, 9f, g.Storm), 15f, g.Night), -17f, Mathf.Lerp(Mathf.Lerp(2f, 5f, g.Storm), 10f, g.Night)));
            Shader.SetGlobalVector(Decks, new Vector4(ShipLayout.DeckAft, ShipLayout.DeckFore, ShipLayout.QuarterdeckY, ShipLayout.ForedeckY));
            var h = ShipLayout.Hatch;
            Shader.SetGlobalVector(Hatch, new Vector4(h.xMin, h.yMin, h.xMax, h.yMax));
            h = ShipLayout.AftHatch;
            Shader.SetGlobalVector(AftHatch, new Vector4(h.xMin, h.yMin, h.xMax, h.yMax));
            if (dt <= 0f) return;

            // Going under drags a cloud of bubbles down with you; after that a few drift past.
            if (cam != null && g.EyeDepth > 0f)
            {
                var eye = cam.transform;
                if (_eyeWas <= 0f) Fx.Bubbles(eye.position + eye.forward * 0.9f, 26);
                if (g.EyeDepth > 0.8f) _bubbleDebt += dt * 9f;
                while (_bubbleDebt > 1f) { _bubbleDebt -= 1f; Fx.Bubbles(eye.position + eye.forward * Random.Range(1f, 3f) + eye.right * Random.Range(-1.4f, 1.4f) - ShipMotion.WorldUp * 0.5f, 1); }
            }
            _eyeWas = g.EyeDepth;

            var up = ShipMotion.WorldUp;
            for (int i = 0; i < _probes.Length && !ShipMotion.AtSea; i++)
            {
                _rest[i] -= dt;
                float depth = ShipMotion.SeaDepth(_probes[i]);
                float speed = _last[i] > -8f ? (depth - _last[i]) / dt : 0f;
                _last[i] = depth;
                if (_rest[i] > 0f || depth < -0.3f || depth > 0.9f || speed < 0.9f) continue;
                _rest[i] = Random.Range(0.8f, 1.8f);
                var hit = ShipMotion.SeaPoint(_probes[i]);
                var outward = new Vector3(Mathf.Sign(_probes[i].x), 0f, 0f);
                Fx.WaveHit(hit, (up * 1.25f - outward * 0.32f).normalized, Mathf.Clamp(speed * 0.45f, 0.5f, 1.5f));
            }

            if (g.Night > 0.5f) Batter(dt, cam);

            var raft = Links.Raft != null ? Links.Raft.Transform : null;
            _raftRest -= dt;
            if (raft != null && _raftRest <= 0f && g.Storm > 0.4f)
            {
                _raftRest = Random.Range(0.5f, 1.4f);
                var corner = raft.TransformPoint(new Vector3(Random.value < 0.5f ? -1.9f : 1.9f, 0f, Random.Range(-1.4f, 1.4f)));
                Fx.Splash(ShipMotion.SeaPoint(corner), 0.4f);
            }

            // Something below is burning: a few embers ride the wind off the stern.
            if (!Look.StormOverride.HasValue && !_night && ShipMotion.Time > 12f)
            {
                _emberDebt += dt * Mathf.Lerp(3f, 16f, ShipMotion.Violence);
                while (_emberDebt > 1f)
                {
                    _emberDebt -= 1f;
                    Fx.Ember(new Vector3(Random.Range(-3f, 3f), ShipLayout.QuarterdeckY + 0.3f, Random.Range(-16f, -10f)));
                }
            }
        }
    }
}
