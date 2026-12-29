using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    public enum DayPart { Dawn, Day, Dusk, Night }
    public enum Sky { Calm, Breeze, Squall, StormComing, Storm }

    /// <summary>Time of day, tide and light, all worked out from one running number.</summary>
    public readonly struct SeaClock
    {
        public readonly float Time;
        public SeaClock(float time) { Time = time; }

        public int Day => Mathf.FloorToInt(Time / SeaTuning.DayLength);
        public float Hour => Time - Day * SeaTuning.DayLength;
        public DayPart Part => Hour < SeaTuning.DawnEnds ? DayPart.Dawn : Hour < SeaTuning.DuskStarts ? DayPart.Day : Hour < SeaTuning.NightStarts ? DayPart.Dusk : DayPart.Night;
        public bool Dark => Part == DayPart.Night;
        /// 0 deep night .. 1 full day, for light and sight.
        public float Light
        {
            get
            {
                float h = Hour;
                if (h < SeaTuning.DawnEnds) return 0.45f + 0.55f * Chart2.Smooth01(h / SeaTuning.DawnEnds);
                if (h < SeaTuning.DuskStarts) return 1f;
                if (h < SeaTuning.NightStarts) return Mathf.Lerp(1f, 0.15f, Chart2.Smooth01((h - SeaTuning.DuskStarts) / (SeaTuning.NightStarts - SeaTuning.DuskStarts)));
                return Mathf.Lerp(0.12f, 0.45f, Chart2.Smooth01((h - SeaTuning.DayLength + 25f) / 25f));
            }
        }
        /// Sun height in degrees: about -25 at midnight, 62 at noon, 4 at each end of the day.
        public float SunHeight
        {
            get
            {
                float h = Hour;
                if (h < SeaTuning.NightStarts) return -3f + 65f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((h + 6f) / (SeaTuning.NightStarts + 6f)));
                return -25f * Mathf.Sin(Mathf.PI * (h - SeaTuning.NightStarts) / (SeaTuning.DayLength - SeaTuning.NightStarts));
            }
        }
        /// Sun direction, east at dawn, west at dusk.
        public float SunHeading => 90f + 180f * Mathf.Clamp01(Hour / SeaTuning.NightStarts);
        /// Sea level above or below the middle.
        public float Tide => SeaTuning.TideRange * Mathf.Cos(2f * Mathf.PI * (Hour - SeaTuning.HighTide) / SeaTuning.DayLength);
        /// +1 coming in fastest .. -1 going out fastest.
        public float TideFlow => -Mathf.Sin(2f * Mathf.PI * (Hour - SeaTuning.HighTide) / SeaTuning.DayLength);
    }

    /// What the sky is doing now.
    public struct WeatherNow
    {
        public Sky Sky;
        public float WindSpeed, WindTo;      // m/s, heading it blows towards
        public float Rain, Mist;             // 0..1
        public float Strength;               // 0 calm .. 1 a bad storm; late in a long voyage up to 1.5
        public float UntilStorm;             // seconds, or a big number
        public float StormTime;              // seconds into the storm, or -1
        public Vector2 Wind => Chart2.Dir(WindTo) * WindSpeed;
    }

    /// One wave of a storm set. Third is the biggest.
    public struct StormWave { public float At; public int InSet; public float Size; public float From; }

    /// <summary>
    /// The weather for each day is decided by the seed, so it can be asked about any moment and never needs saving.
    /// Day 1: fair, with one gentle squall. Storms arrive from day 2, always by day 3, then most days.
    /// </summary>
    public sealed class Weather
    {
        struct Spell { public float From, To; public Sky Sky; public float Strength; }
        readonly uint seed;
        readonly Dictionary<int, Spell[]> days = new Dictionary<int, Spell[]>();
        /// The Bell on board makes storms worse; each ring adds a little more to the next one.
        public float Curse;

        public Weather(uint seed) { this.seed = Hash.Mix(seed, 0xBEEFu); }

        Spell[] Day(int day)
        {
            if (days.TryGetValue(day, out var s)) return s;
            var r = new Rng(Hash.Of(seed, day, 1));
            var l = new List<Spell>();
            float L = SeaTuning.DayLength;
            if (day <= 0) { l.Add(One(300f + r.Range(0f, 50f), 45f, Sky.Squall, 0.25f)); }
            else
            {
                bool storm = day == 1 ? r.Chance(0.4f) : day == 2 ? !HasStorm(1) || r.Chance(0.6f) : r.Chance(0.7f + 0.05f * day);
                bool atNight = r.Chance(0.4f);
                float strength = Mathf.Min(1.4f, 0.48f + 0.12f * day + r.Range(0f, 0.12f));
                if (storm)
                {
                    float at = atNight ? r.Range(470f, 505f) : r.Range(140f, 330f);
                    l.Add(One(at - SeaTuning.StormWarning, SeaTuning.StormWarning, Sky.StormComing, strength * 0.45f));
                    l.Add(One(at, SeaTuning.StormLength, Sky.Storm, strength));
                    if (day > 3 && !atNight && r.Chance(0.2f * (day - 3))) { l.Add(One(445f, SeaTuning.StormWarning, Sky.StormComing, strength * 0.45f)); l.Add(One(490f, SeaTuning.StormLength, Sky.Storm, strength)); }
                    else if (day > 2 && !atNight && r.Chance(0.4f)) l.Add(One(at + 180f, 40f, Sky.Squall, 0.4f));
                }
                else l.Add(One(r.Range(80f, 420f), r.Range(40f, 60f), Sky.Squall, 0.3f + 0.04f * Mathf.Min(day, 5)));
                // One windless stretch now and then: time to fish and talk.
                if (r.Chance(0.35f) && !(storm && !atNight)) l.Add(One(20f, 55f, Sky.Calm, 0.05f));
            }
            return days[day] = l.ToArray();
            Spell One(float from, float len, Sky sky, float str) => new Spell { From = from, To = Mathf.Min(from + len, L), Sky = sky, Strength = str };
        }

        bool HasStorm(int day) { foreach (var s in Day(day)) if (s.Sky == Sky.Storm) return true; return false; }

        /// The heading the wind blows towards at the start; slowly wanders by up to 60 degrees either way.
        public float WindTo(float time) => Hash.Unit(Hash.Mix(seed, 3u)) * 360f + 60f * Noise.Smooth(seed, time / 420f) + 14f * Noise.Smooth(seed + 9u, time / 60f);

        public WeatherNow At(float time)
        {
            int day = Mathf.FloorToInt(time / SeaTuning.DayLength);
            float h = time - day * SeaTuning.DayLength;
            var w = new WeatherNow { Sky = Sky.Breeze, Strength = 0.18f, UntilStorm = 9999f, StormTime = -1f, WindTo = WindTo(time) };
            w.WindSpeed = SeaTuning.BreezeWind * (1f + 0.28f * Noise.Smooth(seed + 5u, time / 45f));
            foreach (var s in Day(day))
            {
                if (s.Sky == Sky.Storm && h < s.From) w.UntilStorm = Mathf.Min(w.UntilStorm, s.From - h);
                if (h < s.From || h >= s.To) continue;
                float ease = Mathf.Clamp01(Mathf.Min((h - s.From) / 12f, (s.To - h) / 10f));
                w.Sky = s.Sky;
                float target = s.Sky == Sky.Calm ? 1.2f : s.Sky == Sky.Storm ? SeaTuning.StormWind : s.Sky == Sky.Squall ? SeaTuning.SquallWind : SeaTuning.BreezeWind * 1.25f;
                w.WindSpeed = Mathf.Lerp(w.WindSpeed, target, ease);
                w.Strength = Mathf.Lerp(w.Strength, Mathf.Min(1.5f, s.Strength + (s.Sky == Sky.Storm ? Curse : 0f)), ease);
                w.Rain = s.Sky == Sky.Storm || s.Sky == Sky.Squall ? ease : s.Sky == Sky.StormComing ? 0f : 0f;
                w.Mist = s.Sky == Sky.Storm ? 0.6f * ease : s.Sky == Sky.Squall ? 0.4f * ease : 0f;
                if (s.Sky == Sky.Storm) w.StormTime = h - s.From;
            }
            return w;
        }

        /// True if a wave of a storm set lands between the two times. Waves run with the wind.
        public bool WaveBetween(float t0, float t1, out StormWave wave)
        {
            wave = default;
            var w = At(t1);
            if (w.StormTime < 0f) return false;
            float a = w.StormTime - (t1 - t0), b = w.StormTime;
            for (int set = 0; set * SeaTuning.SetGap < SeaTuning.StormLength; set++)
                for (int i = 0; i < 3; i++)
                {
                    float at = 9f + set * SeaTuning.SetGap + i * SeaTuning.WaveGap;
                    if (at <= a || at > b) continue;
                    wave = new StormWave { At = t1, InSet = i, Size = w.Strength * (i == 0 ? 0.6f : i == 1 ? 0.75f : 1f), From = w.WindTo + 180f };
                    return true;
                }
            return false;
        }
    }
}
