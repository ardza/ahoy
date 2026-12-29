using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// Copies the state of the sinking into the shaders. Wave numbers come straight from ShipMotion.Waves,
    /// so the water that is drawn is the water things float on.
    /// </summary>
    sealed class LookGlobals
    {
        static readonly int ToShip = Id("ToShip"), ToSea = Id("ToSea"), Waves = Id("Waves"), Sea = Id("Sea"), Up = Id("Up"), Sun = Id("Sun"), SunSea = Id("SunSea"),
            SunColor = Id("SunColor"), Flash = Id("Flash"), State = Id("State"), Lamps = Id("Lamps"), BoxMin = Id("BoxMin"), BoxMax = Id("BoxMax"), Hull = Id("Hull"), Raft = Id("Raft"), RaftAxis = Id("RaftAxis"),
            Doors = Id("Doors"), Bulkheads = Id("Bulkheads"), Below = Id("Below"), NightId = Id("Night");
        static int Id(string n) => Shader.PropertyToID("_Ahoy" + n);

        // ship_hull's outline (tools/art/ship/ship.py, hw/zst/zsn): half width, where the bow curves in, stem and stern at deck height
        static readonly Vector4 HullShape = new Vector4(4.2f, 5f, 13.75f, -17.2f);

        readonly Vector4[] _waves = new Vector4[4];
        readonly Vector4[] _boxMin = new Vector4[3], _boxMax = new Vector4[3];

        public Vector3 SunDirSea { get; private set; }
        public Vector3 SunDirShip { get; private set; }
        public Color SunLinear { get; private set; }
        public float Storm { get; private set; }
        public float Rain { get; private set; }
        /// 0 the game's own dusk .. 1 the black storm behind the main menu.
        public float Night { get; private set; }
        /// Water running over the deck, 0..1.
        public float Sheet { get; private set; }
        /// Eases between 0 in air and 1 under water, for the grade.
        public float Under { get; private set; }
        /// Metres the eye is under water, or 0 in air.
        public float EyeDepth { get; private set; }
        float _surge, _wet = 0.8f;
        bool _atSea;

        public LookGlobals()
        {
            float floor = ShipLayout.HoldFloorY - 0.1f, w = ShipLayout.DeckHalfWidth + 0.15f;
            _boxMin[0] = new Vector4(-w, -0.05f, ShipLayout.SternAft - 0.3f); _boxMax[0] = new Vector4(w, ShipLayout.QuarterdeckY - 0.05f, ShipLayout.DeckAft - 0.03f);
            _boxMin[1] = new Vector4(-w, -0.05f, ShipLayout.DeckFore + 0.03f); _boxMax[1] = new Vector4(w, ShipLayout.ForedeckY - 0.05f, ShipLayout.GalleyFore + 0.4f);
            _boxMin[2] = new Vector4(-ShipLayout.HoldHalfWidth - 0.2f, floor, ShipLayout.StoreAft - 0.2f); _boxMax[2] = new Vector4(ShipLayout.HoldHalfWidth + 0.2f, -0.12f, ShipLayout.BerthFore + 0.2f);
        }

        public void Clear() { _surge = 0f; Under = 0f; EyeDepth = 0f; }
        public void OnHazard(Hazard h) { if (h == Hazard.BigRoll) _surge = 1f; }

        /// No sun: a breath of grey from high on the port bow, just enough to give the hull a shape. When lightning strikes, that
        /// is the light instead, so the ship stands black against it with bright edges and hard shadows.
        void NightLight(WeatherSystem weather)
        {
            const float Glimmer = 0.20f, Strike = 5.5f;
            Vector4 f = weather.Flash;
            float strike = Strike * f.w;
            var high = new Vector3(-0.45f, 0.75f, 0.50f).normalized;
            var from = new Vector3(f.x, 0.42f, f.z).normalized;
            SunDirSea = Vector3.Lerp(SunDirSea, (high * Glimmer + from * strike).normalized, Night).normalized;
            SunDirShip = ShipMotion.WorldToShip * SunDirSea;
            SunLinear = Color.Lerp(SunLinear, new Color(0.96f, 0.98f, 1f) * (Glimmer + strike), Night);
        }

        public void Tick(float dt, Camera cam, LampSystem lamps, WeatherSystem weather)
        {
            float time = ShipMotion.SeaTime;
            Night = Mathf.Clamp01(Look.NightOverride ?? 0f);
            Storm = Mathf.Lerp(Look.StormOverride ?? ShipMotion.Violence, 1f, Night);
            var toShip = Matrix4x4.Rotate(ShipMotion.WorldToShip);
            Shader.SetGlobalMatrix(ToShip, toShip);
            Shader.SetGlobalMatrix(ToSea, toShip.transpose);

            float scale = ShipMotion.WaveScale, total = 0f;
            for (int i = 0; i < 4 && i < ShipMotion.Waves.Length; i++)
            {
                var w = ShipMotion.Waves[i];
                float k = 2f * Mathf.PI / w.w;
                _waves[i] = new Vector4(w.x * k, w.y * k, w.z * scale, Mathf.Sqrt(9.81f * k));
                total += Mathf.Abs(_waves[i].z);
            }
            Shader.SetGlobalVectorArray(Waves, _waves);
            Shader.SetGlobalVector(Sea, new Vector4(ShipMotion.SeaLevel, ShipMotion.HoldWater, Storm, time));

            // Low sun off the port bow: it rakes the deck, lights the water you throw into, and glows through the crests.
            SunDirSea = (Look.SunOverride ?? new Vector3(-0.80f, 0.27f, 0.45f)).normalized;
            SunDirShip = ShipMotion.WorldToShip * SunDirSea;
            float bright = Mathf.Lerp(3.3f, 2.5f, Storm) * Mathf.Clamp01(SunDirSea.y * 6f + 0.2f);
            var mood = LookMood.Now;
            if (_atSea != ShipMotion.AtSea) { _atSea = ShipMotion.AtSea; Look.Cut(); }      // no half-and-half sky between the two moods
            SunLinear = Color.Lerp(new Color(1f, 0.64f, 0.33f), LookMood.Dirty, mood.SunDirt) * (bright * mood.Sun);
            if (Night > 0f) NightLight(weather);
            Shader.SetGlobalVector(NightId, new Vector4(Night, weather.Bolt, mood.Grey, mood.Dark));
            Shader.SetGlobalVector(Sun, SunDirShip);
            Shader.SetGlobalVector(SunSea, SunDirSea);
            Shader.SetGlobalVector(SunColor, SunLinear);
            Shader.SetGlobalVector(Flash, weather.Flash);

            Rain = Look.RainOverride ?? Mathf.Lerp(0.55f, 1f, Mathf.InverseLerp(-6f, 25f, ShipMotion.Time));
            Rain = Mathf.Lerp(Rain, 1f, Night);
            _wet = Mathf.MoveTowards(_wet, Mathf.Clamp01(Rain * 1.4f), dt * 0.2f);
            Vector3 up = ShipMotion.WorldUp;
            Shader.SetGlobalVector(Up, new Vector4(up.x, up.y, up.z, _wet));

            _surge = Mathf.MoveTowards(_surge, 0f, dt * 0.22f);
            float late = Look.StormOverride.HasValue ? 0f : Mathf.InverseLerp(26f, 58f, ShipMotion.Time) * 0.75f;
            Sheet = Mathf.MoveTowards(Sheet, Mathf.Clamp01(late + Mathf.SmoothStep(0f, 0.7f, _surge)), dt * 0.8f);

            float flooded = 0f;
            EyeDepth = 0f;
            if (cam != null)
            {
                var p = cam.transform.position;
                // The same question the captain asks, so nobody swims in air or breathes water.
                EyeDepth = Mathf.Max(0f, ShipProbe.Depth(p));
                flooded = ShipProbe.BelowDecks(p) ? 1f : 0f;
            }
            Under = Mathf.MoveTowards(Under, EyeDepth > 0f ? 1f : 0f, dt * 9f);
            Shader.SetGlobalVector(State, new Vector4(flooded, Sheet, EyeDepth, total));
            Shader.SetGlobalVector(Lamps, lamps.Levels);

            Shader.SetGlobalVectorArray(BoxMin, _boxMin);
            Shader.SetGlobalVectorArray(BoxMax, _boxMax);
            Shader.SetGlobalVector(Hull, HullShape);
            Shader.SetGlobalVector(Doors, new Vector4(ShipLayout.DeckAft - 0.06f, ShipLayout.DeckFore + 0.06f, ShipLayout.DoorWidth * 0.5f, ShipLayout.DoorHeight));
            Shader.SetGlobalVector(Bulkheads, new Vector4((ShipLayout.HoldFore + ShipLayout.BerthAft) * 0.5f, ShipLayout.BerthDoorWidth * 0.5f, (ShipLayout.HoldAft + ShipLayout.StoreFore) * 0.5f, ShipLayout.StoreDoorWidth * 0.5f));
            Shader.SetGlobalVector(Below, new Vector4(ShipLayout.HoldFloorY + ShipLayout.BulkheadDoorHeight, ShipLayout.HoldFloorY));

            var raft = Links.Raft != null ? Links.Raft.Transform : null;
            if (raft != null)
            {
                var c = ShipMotion.ShipToWorld(raft.position);
                var axis = ShipMotion.ShipToWorld(raft.right);
                var flat = new Vector2(axis.x, axis.z).normalized;
                Shader.SetGlobalVector(Raft, new Vector4(c.x, c.y, c.z, 1f));
                Shader.SetGlobalVector(RaftAxis, new Vector4(flat.x, flat.y, ShipLayout.RaftSize.x * 0.5f, ShipLayout.RaftSize.y * 0.5f));
            }
            else
            {
                Shader.SetGlobalVector(Raft, Vector4.zero);
                Shader.SetGlobalVector(RaftAxis, new Vector4(1f, 0f, 1f, 1f));
            }
        }
    }
}
