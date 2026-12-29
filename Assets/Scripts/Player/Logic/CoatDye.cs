using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// The second captain's colours: the yellow coat goes blue and the blue hat goes red. Everything else, skin above all, keeps its
    /// own. Works by hue, so it needs no separate picture of what is coat and what is hat.
    /// </summary>
    public static class CoatDye
    {
        public static readonly Color Red = new Color(0.72f, 0.12f, 0.11f);
        const float BlueHue = 212f / 360f, RedHue = 2f / 360f;

        public static Color Of(Color c)
        {
            Split(c, out float h, out float s, out float v);
            float coat = Band(h * 360f, 34f, 56f, 3f) * Mathf.InverseLerp(0.5f, 0.66f, s);
            float hat = Band(h * 360f, 196f, 230f, 5f) * Mathf.InverseLerp(0.3f, 0.42f, s);
            if (coat <= 0f && hat <= 0f) return c;
            // A dark blue hat makes a very dark red one, so it is lifted a little too.
            var to = coat > 0f ? Join(BlueHue, Mathf.Min(1f, s * 0.95f), v * 0.92f) : Join(RedHue, Mathf.Min(1f, s * 1.1f), Mathf.Min(1f, v * 1.5f));
            to.a = c.a;
            return Color.Lerp(c, to, Mathf.Max(coat, hat));
        }

        /// 1 inside, falling to 0 a little way outside, so that no hard edge shows where the paint changes.
        static float Band(float h, float from, float to, float soft) => Mathf.Clamp01(Mathf.Min((h - from) / soft, (to - h) / soft) + 1f);

        static void Split(Color c, out float h, out float s, out float v)
        {
            v = Mathf.Max(c.r, Mathf.Max(c.g, c.b)); float low = Mathf.Min(c.r, Mathf.Min(c.g, c.b)), d = v - low;
            s = v > 0f ? d / v : 0f; h = 0f;
            if (d <= 1e-5f) return;
            h = v == c.r ? (c.g - c.b) / d : v == c.g ? 2f + (c.b - c.r) / d : 4f + (c.r - c.g) / d;
            h /= 6f; if (h < 0f) h += 1f;
        }

        static Color Join(float h, float s, float v)
        {
            float k = h * 6f; int i = (int)k; float f = k - i, p = v * (1f - s), q = v * (1f - s * f), t = v * (1f - s * (1f - f));
            switch (i % 6)
            {
                case 0: return new Color(v, t, p);
                case 1: return new Color(q, v, p);
                case 2: return new Color(p, v, t);
                case 3: return new Color(p, q, v);
                case 4: return new Color(t, p, v);
                default: return new Color(v, p, q);
            }
        }
    }
}
