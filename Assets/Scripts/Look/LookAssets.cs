using System.Collections.Generic;
using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// Shaders and noise textures, loaded from Assets/Shaders/Resources so builds always include them.
    /// Surface materials have no keywords, so nothing can be stripped by mistake. The one exception is the shark's, set on import (_MARKS): its scars.
    /// </summary>
    static class LookAssets
    {
        public static Shader Surface, Ground, Sea, Sky, SkyBake, Rain, Particle, Print, Stream, Shaft, Crown;
        public static Texture2D Water, Foam, Cloud, Puff;
        static readonly Dictionary<Color32, Material> Paints = new Dictionary<Color32, Material>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => Paints.Clear();

        public static void Load()
        {
            Surface = Find("Surface"); Ground = Find("Ground"); Sea = Find("Sea"); Sky = Find("Sky"); SkyBake = Find("SkyBake"); Rain = Find("Rain"); Particle = Find("Particle"); Print = Find("Print"); Stream = Find("Stream"); Shaft = Find("Shaft"); Crown = Find("Crown");
            Water = Noise("water"); Foam = Noise("foam"); Cloud = Noise("cloud"); Puff = Noise("puff");
            Shader.SetGlobalTexture("_AhoyWaterTex", Water);
            Shader.SetGlobalTexture("_AhoyFoamTex", Foam);
            Shader.SetGlobalTexture("_AhoyCloudTex", Cloud);
            Shader.SetGlobalTexture("_AhoySandTex", Noise("ground_sand"));
            Shader.SetGlobalTexture("_AhoyTurfTex", Noise("ground_turf"));
            Shader.SetGlobalTexture("_AhoyRockTex", Noise("ground_rock"));
            Shader.SetGlobalTexture("_AhoyShoreTex", Texture2D.blackTexture); Shader.SetGlobalTexture("_AhoyCaveTex", Texture2D.blackTexture);
        }

        static Shader Find(string name)
        {
            var s = Resources.Load<Shader>("Ahoy/" + name);
            if (s == null) Debug.LogError("Look: shader Ahoy/" + name + " is missing from Assets/Shaders/Resources.");
            return s;
        }

        static Texture2D Noise(string name)
        {
            var t = Resources.Load<Texture2D>("Look/" + name);
            if (t == null) Debug.LogError("Look: texture Look/" + name + " is missing from Assets/Shaders/Resources.");
            return t;
        }

        public static Material Make(Shader s, string name)
        {
            if (s == null) return null;
            return new Material(s) { name = name, hideFlags = HideFlags.DontSave };
        }

        /// Plain painted colour in the game's own shader, for stand-ins and small props.
        public static Material Paint(Color c)
        {
            if (Surface == null) return new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = c };
            Color32 key = c;
            if (Paints.TryGetValue(key, out var m) && m != null) return m;
            m = Make(Surface, "Paint " + ColorUtility.ToHtmlStringRGB(c));
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", 0.42f);
            m.SetFloat("_Painted", 0.8f);
            m.enableInstancing = true;
            Paints[key] = m;
            return m;
        }
    }
}
