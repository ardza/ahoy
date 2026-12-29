using System.Collections.Generic;
using UnityEngine;

namespace Ahoy
{
    /// <summary>Below decks: hanging lamps that swing with the tilt and die at 0:20, and the stairs that go. The flood itself is drawn by Look.</summary>
    [DefaultExecutionOrder(-760)]
    public sealed class HoldRig : MonoBehaviour
    {
        sealed class Lamp { public Transform Hook; public Light Light; public Vector3 Lean, Speed; public bool Below; public float Dies; }

        const float Bright = 9f;
        readonly List<Lamp> _lamps = new List<Lamp>();
        GameObject _stairs, _net;
        float _dark = -1f;

        public static HoldRig Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        public void Build(Transform parent)
        {
            Current = this;
            // Forward goes dark first.
            Hang(parent, new Vector3(0f, -0.3f, 8.5f), true, 0f, 4.6f);
            Hang(parent, new Vector3(-2f, -0.3f, 2.2f), true, 0.35f, 7.5f, true);
            Hang(parent, new Vector3(2f, -0.3f, -2.4f), true, 0.7f, 7.5f, true);
            Hang(parent, new Vector3(0.6f, -0.3f, -6.4f), true, 1.1f, 4.6f);
            Hang(parent, new Vector3(0f, 2.55f, -10.4f), false, 0f, 3.6f);
            Hang(parent, new Vector3(0f, 2.25f, 9.2f), false, 0f, 3.6f);
            Hang(parent, new Vector3(1.12f, 1.95f, -8.8f), false, 0f, 0f); // by the cabin door, clear of its swing. Look lights the doorway

            _stairs = ShipBuilder.HoldStairs;
            var a = ShipLayout.HoldStairsBottom;
            var b = ShipLayout.HoldStairsTop;
            if (Art.Has("ship_net")) _net = Art.Spawn("ship_net", parent, Vector3.one, Color.white);
            else
            {
                _net = new GameObject("ship_net (stand-in)");
                _net.transform.SetParent(parent, false);
                var lie = Quaternion.LookRotation(b - a, Vector3.up);
                for (int i = 0; i < 6; i++) Rope.Strand(_net.transform, (a + b) * 0.5f + Vector3.right * ((i - 2.5f) * 0.32f), lie, new Vector3(0.05f, 0.05f, Vector3.Distance(a, b)));
                for (int i = 0; i < 12; i++) Rope.Strand(_net.transform, Vector3.Lerp(a, b, (i + 0.5f) / 12f), lie, new Vector3(1.7f, 0.05f, 0.05f));
            }
            ResetHold();
        }

        void Hang(Transform parent, Vector3 hook, bool below, float dies, float range, bool shadows = false)
        {
            var h = new GameObject("lamp").transform;
            h.SetParent(parent, false);
            h.localPosition = hook;
            Art.Spawn("prop_lantern", h, new Vector3(0.24f, 0.4f, 0.24f), new Color(1f, 0.7f, 0.3f), new Vector3(0f, -0.3f, 0f));
            foreach (var r in h.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // or it would shade its own flame
            if (range <= 0f) { _lamps.Add(new Lamp { Hook = h }); return; }
            var g = new GameObject("glow");
            g.transform.SetParent(h, false);
            g.transform.localPosition = new Vector3(0f, -0.32f, 0f);
            var l = g.AddComponent<Light>();
            // A wide cone downwards, so nothing shines up through the deck. The hold's two cast shadows, which keeps
            // them inside it; the rest are short enough to stop at their own floor and walls.
            l.type = LightType.Spot;
            l.spotAngle = 150f;
            l.innerSpotAngle = 60f;
            g.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            l.color = new Color(1f, 0.68f, 0.34f);
            l.range = range;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            l.shadowNearPlane = 0.1f;
            _lamps.Add(new Lamp { Hook = h, Light = l, Below = below, Dies = dies });
        }

        public void ResetHold()
        {
            _dark = -1f;
            foreach (var l in _lamps) { l.Lean = l.Speed = Vector3.zero; if (l.Light == null) continue; l.Light.enabled = true; l.Light.intensity = Bright; }
            if (_stairs != null) _stairs.SetActive(true);
            _net.SetActive(false);
        }

        public void LampsOut() { if (_dark < 0f) _dark = 0f; }

        /// The treads drop away and leave the net underneath. The slope itself stays climbable, so nobody is cut off.
        public void BreakStairs()
        {
            if (_net.activeSelf) return;
            if (_stairs != null) _stairs.SetActive(false);
            _net.SetActive(true);
            var mid = (ShipLayout.HoldStairsBottom + ShipLayout.HoldStairsTop) * 0.5f;
            Sfx.PlayAt("wood_crack", mid, 1f);
            for (int i = 0; i < 3; i++) Debris.Burst(Vector3.Lerp(ShipLayout.HoldStairsBottom, ShipLayout.HoldStairsTop, 0.25f + 0.25f * i), 6, 0.4f, new Color(0.62f, 0.46f, 0.28f), Vector3.up * 1.5f);
            Links.Shake(0.3f, mid);
            var who = Links.Player;
            if (who == null || who.InWater) return;
            var p = who.Transform.position;
            var h = ShipLayout.Hatch;
            if (p.x > h.xMin - 0.1f && p.x < h.xMax + 0.1f && p.z > h.yMin && p.z < h.yMax && p.y < -0.15f) who.Stumble(Vector3.down * 0.5f, 0.7f);
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;
            if (_dark >= 0f) _dark += dt;
            var down = -ShipMotion.WorldUp;
            var want = new Vector3(down.x, 0f, down.z);
            foreach (var l in _lamps)
            {
                // Hangs true while the ship leans, with a little swing left over.
                l.Speed += ((want - l.Lean) * 38f - l.Speed * 2.2f) * dt;
                l.Lean += l.Speed * dt;
                l.Hook.localRotation = Quaternion.FromToRotation(Vector3.down, new Vector3(l.Lean.x, -1f, l.Lean.z));
                if (l.Light == null) continue;
                float flame = Bright * (1f + 0.1f * Mathf.Sin(Time.time * 9f + l.Hook.localPosition.x * 3f) * Mathf.Sin(Time.time * 5.3f));
                if (ShipSolids.WaterDepth(l.Light.transform.position) > 0f) { l.Light.enabled = false; continue; }
                if (l.Below && _dark >= l.Dies)
                {
                    float t = _dark - l.Dies;
                    bool was = l.Light.enabled;
                    l.Light.enabled = was && t < 0.7f;
                    if (was && !l.Light.enabled) Sfx.PlayAt("glass", l.Hook.position, 0.7f);
                    flame *= Mathf.Sin(t * 57f) * Mathf.Sin(t * 23f) > -0.1f ? 1f - t : 0.15f;
                }
                l.Light.intensity = flame;
            }
        }
    }
}
