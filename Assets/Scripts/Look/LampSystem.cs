using UnityEngine;
using UnityEngine.Rendering;

namespace Ahoy
{
    /// <summary>
    /// Lamplight on deck, and how lit each room feels. The swinging lanterns themselves belong to HoldRig; this adds the
    /// glow that falls out of the doors. When the lamps go out the hold goes black, as HoldRig's lanterns do there.
    /// </summary>
    sealed class LampSystem
    {
        sealed class Lamp { public Light Light; public int Room; public float Power, Seed; }

        readonly Lamp[] _lamps;
        readonly float[] _level = { 1f, 1f, 1f }, _goal = { 1f, 1f, 1f };
        readonly Light _bow;
        readonly Transform _bowHook;
        float _gutter;

        /// Cabin, galley, hold, 0..1.
        public Vector4 Levels => new Vector4(_level[0], _level[1], _level[2]);

        // linear amber; the component wants gamma
        static readonly Color Amber = new Color(1f, 0.50f, 0.14f).gamma;

        public LampSystem(Transform parent)
        {
            float cabin = ShipLayout.DeckAft, galley = ShipLayout.DeckFore;
            _lamps = new[]
            {
                // lamplight falling out of the cabin door and windows across the deck
                Spot(parent, "Cabin spill", 0, new Vector3(0f, 1.8f, cabin - 1.6f), new Vector3(0f, -0.17f, 1f), 105f, 13f, 34f, true),
                Point(parent, "Door lamp port", 0, new Vector3(-1.15f, 1.95f, cabin + 0.45f), 5f, 4f),
                Point(parent, "Door lamp starboard", 0, new Vector3(1.15f, 1.95f, cabin + 0.45f), 5f, 4f),
                Spot(parent, "Galley spill", 1, new Vector3(0f, 1.6f, galley + 1.2f), new Vector3(0f, -0.25f, -1f), 80f, 8f, 12f, false),
                // only lit for the main menu: it hangs from the bowsprit and shows the bow against the black
                Point(parent, "Bow lantern", 1, new Vector3(0f, 3.25f, 15.9f), 11f, 9f),
            };
            _bow = _lamps[_lamps.Length - 1].Light;
            _bowHook = new GameObject("Bow lantern hook").transform;
            _bowHook.SetParent(parent, false);
            _bowHook.position = new Vector3(0f, 3.95f, 15.9f);
            _bow.transform.SetParent(_bowHook, true);
            _bowHook.gameObject.SetActive(false);
        }

        static Lamp Make(Transform parent, string name, int room, Vector3 at, float range, float power)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var l = go.AddComponent<Light>();
            l.color = Amber; l.range = range; l.intensity = power; l.shadows = LightShadows.None;
            return new Lamp { Light = l, Room = room, Power = power, Seed = Random.value * 50f };
        }

        static Lamp Point(Transform parent, string name, int room, Vector3 at, float range, float power)
        {
            var lamp = Make(parent, name, room, at, range, power);
            lamp.Light.type = LightType.Point;
            return lamp;
        }

        static Lamp Spot(Transform parent, string name, int room, Vector3 at, Vector3 dir, float angle, float range, float power, bool shadow)
        {
            var lamp = Make(parent, name, room, at, range, power);
            var l = lamp.Light;
            l.type = LightType.Spot;
            l.spotAngle = angle; l.innerSpotAngle = angle * 0.45f;
            l.transform.rotation = Quaternion.LookRotation(dir, Mathf.Abs(dir.y) > 0.9f ? Vector3.forward : Vector3.up);
            if (shadow)
            {
                l.shadows = LightShadows.Soft;
                l.shadowNearPlane = 0.15f;
            }
            return lamp;
        }

        /// Made the first time it's wanted, swings with the ship, and is put away as soon as the menu is.
        void HangBow()
        {
            bool night = Look.NightOverride > 0.5f;
            if (night && _bowHook.childCount < 2)
            {
                var body = Art.Spawn("prop_lantern", _bowHook, new Vector3(0.24f, 0.4f, 0.24f), new Color(1f, 0.7f, 0.3f), new Vector3(0f, -0.3f, 0f));
                if (body != null) body.transform.localScale *= 1.8f;
                foreach (var r in _bowHook.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            }
            if (_bowHook.gameObject.activeSelf != night) _bowHook.gameObject.SetActive(night);
            if (night) _bowHook.rotation = Quaternion.FromToRotation(Vector3.up, ShipMotion.WorldUp);
        }

        public void Clear()
        {
            for (int i = 0; i < 3; i++) _level[i] = _goal[i] = 1f;
            _gutter = 0f;
        }

        public void OnHazard(Hazard h)
        {
            if (h == Hazard.LampsOut) { _goal[2] = 0f; _gutter = 1.2f; }
            else if (h == Hazard.BigRoll) _gutter = Mathf.Max(_gutter, 0.5f);
            else if (h == Hazard.GoesUnder) { _goal[0] = _goal[1] = _goal[2] = 0f; }
        }

        public void Tick(float dt)
        {
            HangBow();
            float time = Time.time;
            _gutter = Mathf.Max(0f, _gutter - dt);
            for (int i = 0; i < 3; i++) _level[i] = Mathf.MoveTowards(_level[i], _goal[i], dt * 0.9f);
            foreach (var lamp in _lamps)
            {
                float flame = 0.90f + 0.10f * Mathf.PerlinNoise(time * 4.5f, lamp.Seed) + 0.07f * Mathf.PerlinNoise(time * 13f, lamp.Seed + 9f);
                if (_gutter > 0f) flame *= Mathf.Lerp(1f, Mathf.PerlinNoise(time * 22f, lamp.Seed + 3f), Mathf.Clamp01(_gutter));
                float power = lamp.Power * _level[lamp.Room] * flame * LookMood.Now.Lamps;
                lamp.Light.enabled = power > 0.05f;
                lamp.Light.intensity = power;
            }
        }
    }
}
