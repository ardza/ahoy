using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.Audio
{
    /// <summary>Every recorded or built variation of each sound, and how each one should behave in the mix.</summary>
    public sealed class SoundBank
    {
        public struct Mix { public float Gain, Wobble, Near, Gap; public int Priority; }

        sealed class Entry { public readonly List<AudioClip> Clips = new List<AudioClip>(); public int Last = -1, Before = -1; public float Next; public Mix Mix; }

        readonly Dictionary<string, Entry> _all = new Dictionary<string, Entry>();

        public SoundBank()
        {
            foreach (var clip in Resources.LoadAll<AudioClip>("Audio/Sfx"))
            {
                int cut = clip.name.LastIndexOf('_');
                string id = cut > 0 ? clip.name.Substring(0, cut) : clip.name;
                if (!_all.TryGetValue(id, out var e)) _all[id] = e = new Entry { Mix = Rules(id) };
                e.Clips.Add(clip);
            }
            if (_all.Count == 0) Debug.LogWarning("Ahoy audio: no sounds in Resources/Audio/Sfx. Run tools/audio/make_sfx.py.");
        }

        /// gain, pitch wobble, metres at full loudness, shortest gap between two, importance (0 is kept longest)
        static Mix Rules(string id)
        {
            switch (id)
            {
                case "step_wood": case "step_wet": case "step_rock": return Of(0.55f, 0.07f, 5f, 0.06f, 170);
                case "land": return Of(0.75f, 0.06f, 6f, 0.05f, 120);
                case "jump": return Of(0.6f, 0.06f, 5f, 0.05f, 150);
                case "grab": case "drop": return Of(0.8f, 0.06f, 5f, 0.04f, 130);
                case "throw": return Of(0.75f, 0.06f, 5f, 0.04f, 130);
                case "land_raft": return Of(1f, 0.05f, 11f, 0.04f, 90);
                case "splash_small": return Of(0.75f, 0.09f, 7f, 0.05f, 140);
                case "splash_big": return Of(0.95f, 0.06f, 11f, 0.08f, 70);
                case "pump": return Of(0.6f, 0.05f, 5f, 0.25f, 160);
                case "wood_creak": return Of(0.6f, 0.10f, 7f, 0.15f, 190);
                case "wood_crack": return Of(0.9f, 0.08f, 11f, 0.05f, 70);
                case "mast_fall": return Of(1f, 0f, 24f, 0.5f, 5);
                case "mast_groan": return Of(0.95f, 0f, 20f, 0.5f, 10);
                case "cannon_roll": return Of(1f, 0f, 13f, 0.3f, 20);
                case "door_jam": return Of(1f, 0.03f, 11f, 0.2f, 40);
                case "glass": return Of(0.75f, 0.08f, 8f, 0.05f, 110);
                case "bell_toll": return Of(1f, 0f, 60f, 1.5f, 0);
                case "thunder": return Of(0.85f, 0.05f, 90f, 0.6f, 30);
                case "wave_hit": return Of(0.9f, 0.05f, 15f, 0.12f, 30);
                case "whistle": return Of(0.7f, 0.04f, 9f, 0.25f, 60);
                case "clap": return Of(0.75f, 0.05f, 7f, 0.05f, 100);
                case "bite": case "gulp": case "crunch": case "swig": return Of(0.7f, 0.07f, 4f, 0.1f, 130);
                case "lantern_on": case "lantern_off": return Of(0.7f, 0.05f, 5f, 0.1f, 120);
                case "glass_open": case "glass_shut": return Of(0.65f, 0.04f, 4f, 0.1f, 120);
                case "lift": return Of(0.8f, 0.06f, 6f, 0.04f, 120);
                case "shark_knock": return Of(1f, 0.03f, 14f, 0.5f, 3);
                case "shark_wood": case "shark_blade": return Of(1f, 0.05f, 10f, 0.1f, 15);
                case "shark_tail": return Of(1f, 0.05f, 13f, 0.3f, 20);
                case "shark_roll": return Of(1f, 0f, 14f, 1f, 20);
                case "float_land": return Of(0.8f, 0.06f, 5f, 0.1f, 130);
                case "float_dip": return Of(0.8f, 0.09f, 5f, 0.1f, 140);
                case "float_under": return Of(1f, 0.04f, 11f, 0.2f, 40);
                case "fish_out": return Of(0.9f, 0.05f, 6f, 0.2f, 90);
                case "fish_flap": return Of(0.75f, 0.08f, 4f, 0.1f, 130);
                case "line_snap": return Of(0.9f, 0.04f, 6f, 0.2f, 60);
                case "drip_pool": case "drip_rock": return Of(0.9f, 0.07f, 3f, 0.05f, 180);
                case "fire_strike": return Of(0.8f, 0.06f, 3f, 0.1f, 140);
                case "fire_catch": return Of(0.9f, 0.04f, 4f, 0.2f, 110);
                case "fire_burn": return Of(0.8f, 0.06f, 3f, 0f, 170);
                case "pee": return Of(0.55f, 0.06f, 2.5f, 0f, 175);
                case "cough": return Of(0.75f, 0.06f, 4f, 0.2f, 100);
                case "breath_dry": return Of(0.5f, 0.07f, 2.5f, 0.5f, 170);
                case "sizzle": return Of(0.8f, 0.05f, 2.5f, 0f, 175);
                case "vine_cut": return Of(0.85f, 0.07f, 3f, 0.05f, 125);
                case "vine_fall": return Of(0.9f, 0.05f, 3.5f, 0.2f, 110);
                case "craft_work": return Of(0.7f, 0.07f, 3f, 0.1f, 130);
                case "craft_done": return Of(0.85f, 0.04f, 4f, 0.1f, 90);
                case "pencil": case "page": return Of(0.6f, 0.04f, 1f, 0.05f, 60);
                case "fan_open": case "fan_take": return Of(0.7f, 0.04f, 1f, 0.05f, 10);
                case "ui_move": return Of(0.7f, 0.04f, 1f, 0.03f, 10);
                case "tick": return Of(0.8f, 0.01f, 1f, 0.2f, 10);
                default: return Of(0.85f, 0.03f, 8f, 0.04f, 100);
            }
        }

        static Mix Of(float gain, float wobble, float near, float gap, int priority) => new Mix { Gain = gain, Wobble = wobble, Near = near, Gap = gap, Priority = priority };

        /// A variation that is neither of the last two, or null if there is no such sound or it was played a moment ago.
        public AudioClip Pick(string id, out Mix mix)
        {
            mix = default;
            if (id == null || !_all.TryGetValue(id, out var e)) return null;
            mix = e.Mix;
            float now = Time.unscaledTime;
            if (now < e.Next) return null;
            e.Next = now + mix.Gap;
            int n = e.Clips.Count, i = Random.Range(0, n);
            if (n > 2) while (i == e.Last || i == e.Before) i = (i + 1) % n;
            else if (n == 2) i = e.Last == 0 ? 1 : 0;
            e.Before = e.Last; e.Last = i;
            return e.Clips[i];
        }
    }
}
