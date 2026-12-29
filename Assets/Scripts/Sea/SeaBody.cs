using UnityEngine;

namespace Ahoy.AtSea
{
    public enum Need { Fine, Worn, Desperate }

    /// <summary>
    /// Hunger, thirst and warmth. No bars: others read the stages and show them in the captain's body (see docs/gameplay.md section 7).
    /// One empty need weakens; it takes two desperate needs together, or the worst injury, to bring the captain down.
    /// </summary>
    public sealed class SeaBody
    {
        public float Food = 0.85f, Water = 0.85f, Warmth = 1f, Injury; // injury 0 sound .. 3 the worst
        public float Wet;               // 1 soaked, dries in about a minute
        public float Critical;          // seconds in the critical state; collapse at SeaTuning.CriticalSeconds
        public bool Collapsed => Critical >= SeaTuning.CriticalSeconds;

        public static Need Stage(float v) => v > SeaTuning.Worn ? Need.Fine : v > SeaTuning.Desperate ? Need.Worn : Need.Desperate;
        public Need Hunger => Stage(Food);
        public Need Thirst => Stage(Water);
        public Need Cold => Stage(Warmth);
        public bool IsCritical => Injury >= 2.75f || (Hunger == Need.Desperate ? 1 : 0) + (Thirst == Need.Desperate ? 1 : 0) + (Cold == Need.Desperate ? 1 : 0) >= 2;
        /// What is wrong, for the collapse and for the story.
        public string Worst => Injury >= 2.75f ? "wounds" : Cold == Need.Desperate ? "cold and " + (Water < Food ? "thirst" : "hunger") : "hunger and thirst";
        /// 0.6..1: speed, throwing, hauling and breath all scale by this.
        public float Vigour => 1f - 0.10f * (int)Hunger - 0.08f * (int)Thirst - 0.05f * (int)Cold - 0.05f * Mathf.Min(3f, Injury);
        /// Sway of an aim, 0..1.
        public float Tremble => Mathf.Clamp01(0.3f * (int)Cold + 0.2f * (int)Thirst + 0.1f * (int)Hunger);

        public void Step(float dt, bool dark, float rain, float windSpeed, bool byFire, bool sheltered, bool working)
        {
            Food = Mathf.Max(0f, Food - dt / SeaTuning.HungerEmpties * (working ? 1.15f : 1f));
            Water = Mathf.Max(0f, Water - dt / SeaTuning.ThirstEmpties * (dark ? 0.7f : 1f));
            Wet = sheltered ? Mathf.Max(0f, Wet - dt / 30f) : Mathf.Clamp01(Wet + rain * dt / 20f - dt / (byFire ? 12f : dark ? 90f : 45f) * (1f - rain));
            // Dry and in daylight you warm through. Wet, dark or windy you chill; all three is dangerous.
            float chill = 0.9f * Wet + (dark ? 0.35f : 0f) + 0.02f * Mathf.Max(0f, windSpeed - 6f) - (sheltered ? 0.5f : 0f) - (byFire ? 2.5f : 0f) - (dark ? 0f : 0.55f);
            Warmth = Mathf.Clamp01(Warmth - chill * dt / SeaTuning.WarmthEmpties);
            if (Injury > 0f && Hunger != Need.Desperate && Thirst != Need.Desperate) Injury = Mathf.Max(0f, Injury - dt / SeaTuning.HealSeconds);
            Critical = IsCritical ? Critical + dt : Mathf.Max(0f, Critical - 2f * dt);
        }

        public void Drink(float amount = 1f) => Water = Mathf.Min(1f, Water + SeaTuning.DrinkFills * amount);
        public void Eat(float amount = 1f) => Food = Mathf.Min(1f, Food + SeaTuning.MealFills * amount);
        public void Hurt(float by) => Injury = Mathf.Min(3f, Injury + by);
    }
}
