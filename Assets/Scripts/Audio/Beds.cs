using UnityEngine;

namespace Ahoy.Audio
{
    /// <summary>What never stops: wind, rain, sea, the hull working, and the water coming in below.</summary>
    sealed class Beds
    {
        readonly AudioRoot _root; readonly AudioSource _wind, _rain, _sea, _flood, _groan, _deep; readonly AudioLowPassFilter _windCut, _rainCut, _seaCut;
        float _below, _strain, _lastTilt, _creakIn = 3f, _calm = 1f, _open;

        public Beds(AudioRoot root)
        {
            _root = root;
            _wind = Start("Wind", out _windCut); _rain = Start("Rain", out _rainCut); _sea = Start("Sea", out _seaCut);
            _flood = Start("Flood", out _); _groan = Start("Groan", out _); _deep = Start("Underwater", out _);
            _flood.spatialBlend = 0.85f; _flood.spread = 130f; _flood.minDistance = 5f; _flood.maxDistance = 60f; _flood.dopplerLevel = 0f; _flood.rolloffMode = AudioRolloffMode.Logarithmic;
        }

        AudioSource Start(string name, out AudioLowPassFilter cut)
        {
            var s = _root.Bed(name, "Audio/Loops/" + name.ToLowerInvariant(), true); cut = null;
            if (name == "Wind" || name == "Rain" || name == "Sea") { cut = s.gameObject.AddComponent<AudioLowPassFilter>(); cut.cutoffFrequency = 22000f; }
            if (s.clip != null) { s.time = Random.Range(0f, s.clip.length * 0.9f); s.Play(); }
            return s;
        }

        public void Tick(float dt, float gain)
        {
            bool film = Run.State == RunState.Title || Run.State == RunState.Haul, lost = Run.State == RunState.Drowned && !Net.Duo.Watching;
            // Drowned: the world goes away and leaves room for the Bell.
            _calm = Mathf.MoveTowards(_calm, lost ? 0.12f : film ? 0.6f : 1f, dt * (lost ? 1.6f : 0.8f));
            _below = Mathf.MoveTowards(_below, _root.Below ? 1f : 0f, dt * 3.5f);
            // Out at sea there is no ship to creak and no rain, and the wind drops.
            _open = Mathf.MoveTowards(_open, ShipMotion.AtSea ? 1f : 0f, dt * 0.9f);
            float v = ShipMotion.Violence, air = gain * _calm * (1f - 0.85f * _root.Under), still = _root.Still, cave = _root.InCave, cut = Mathf.Min(Mathf.Lerp(20000f, 480f, Mathf.Sqrt(cave)), Mathf.Min(Mathf.Lerp(20000f, 720f, Mathf.Sqrt(_below)), Mathf.Lerp(20000f, 900f, Mathf.Sqrt(still))));

            _wind.volume = Mathf.Lerp(1f, 0.38f, _open) * Mathf.Lerp(1f, 0.3f, still) * Mathf.Lerp(1f, 0.12f, cave) * air * Mathf.Lerp(0.30f, 0.78f, v) * Mathf.Lerp(1f, 0.45f, _below); _wind.pitch = 0.94f + 0.16f * v;
            _rain.volume = (1f - _open) * air * Mathf.Lerp(0.34f, 0.62f, v) * Mathf.Lerp(1f, 0.55f, _below);
            _sea.volume = Mathf.Lerp(1f, 0.8f, _open) * Mathf.Lerp(1f, 0.22f, still) * Mathf.Lerp(1f, 0.4f, cave) * air * Mathf.Lerp(0.50f, 0.85f, v) * Mathf.Lerp(1f, 0.6f, _below);
            Cut(_windCut, cut); Cut(_rainCut, Mathf.Lerp(20000f, 1500f, Mathf.Sqrt(_below))); Cut(_seaCut, cut);

            // Water in the hold: starts as a jet, ends as a room full of sea.
            float full = Run.State == RunState.Title || Run.State == RunState.Prelude ? 0f : Mathf.InverseLerp(ShipLayout.HoldFloorY - 0.3f, 0.1f, ShipMotion.HoldWater);
            // Whichever room it has reached, you hear the water nearest to you: straight down from the captain to its surface.
            var who = _root.Who?.Transform; var from = !film && who != null ? who.position : Vector3.zero;
            from.x = Mathf.Clamp(from.x, -ShipLayout.HoldHalfWidth, ShipLayout.HoldHalfWidth); // from the raft it is still inside the ship
            _flood.transform.position = from + ShipMotion.WorldUp * ShipMotion.HoldDepth(from);
            _flood.volume = air * Mathf.Clamp01(full * 5f) * Mathf.Lerp(0.55f, 1f, full) * Mathf.Lerp(0.32f, 1f, _below); _flood.pitch = Mathf.Lerp(1.08f, 0.86f, full);

            // Timber complains about how far she leans and, more, about how fast that changes.
            float tilt = ShipMotion.TiltDegrees, rate = dt > 0f ? Mathf.Abs(tilt - _lastTilt) / dt : 0f; _lastTilt = tilt;
            _strain = Mathf.Lerp(Mathf.Clamp01(tilt / 26f) * 0.7f + Mathf.Clamp01(rate / 14f) * 0.5f, _strain, Mathf.Exp(-2.5f * dt));
            _groan.volume = (1f - _open) * gain * _calm * Mathf.Lerp(0.10f, 0.95f, _strain) * Mathf.Lerp(0.75f, 1.15f, _below); _groan.pitch = Mathf.Lerp(1.04f, 0.84f, _strain);
            _deep.volume = gain * _root.Under * 0.9f;

            if (film || lost || ShipMotion.AtSea) return;
            if ((_creakIn -= dt) > 0f) return;
            _creakIn = Mathf.Lerp(7f, 1.6f, _strain) * Random.Range(0.6f, 1.5f);
            var at = new Vector3(Random.value < 0.5f ? -3.4f : 3.4f, Random.Range(-1.8f, 0.8f), Random.Range(ShipLayout.DeckAft, 9f));
            _root.Shot("wood_creak", at, Mathf.Lerp(0.35f, 0.9f, _strain), Mathf.Lerp(1.05f, 0.85f, _strain));
        }

        static void Cut(AudioLowPassFilter f, float hz) { bool on = hz < 19000f; if (f.enabled != on) f.enabled = on; if (on) f.cutoffFrequency = hz; }
    }
}
