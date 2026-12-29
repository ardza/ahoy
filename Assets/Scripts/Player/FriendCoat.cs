using System.Collections.Generic;
using UnityEngine;

namespace Ahoy
{
    /// <summary>Repaints the captain model for the second player. Done once, the first time a friend is here: playing alone never needs it.</summary>
    static class FriendCoat
    {
        const int Size = 1024; // half the original, which is plenty for someone seen from outside
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        static readonly Dictionary<Texture, Texture2D> _dyed = new Dictionary<Texture, Texture2D>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _dyed.Clear();

        public static void PutOn(GameObject captain)
        {
            foreach (var r in captain.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.materials) // this captain's own copies
                {
                    if (!m.HasProperty(BaseMap)) continue;
                    var paint = m.GetTexture(BaseMap);
                    if (paint == null) continue;
                    if (!_dyed.TryGetValue(paint, out var dyed) || dyed == null) _dyed[paint] = dyed = Dye(paint);
                    m.SetTexture(BaseMap, dyed);
                }
        }

        static Texture2D Dye(Texture from)
        {
            int w = Mathf.Min(Size, from.width), h = Mathf.Min(Size, from.height);
            // By way of the graphics card, since the original can't be read directly.
            var copy = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var was = RenderTexture.active;
            Graphics.Blit(from, copy);
            RenderTexture.active = copy;
            var to = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = from.name + " (friend)", wrapMode = from.wrapMode, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            to.ReadPixels(new Rect(0f, 0f, w, h), 0, 0, false);
            RenderTexture.active = was;
            RenderTexture.ReleaseTemporary(copy);
            var all = to.GetPixels32();
            for (int i = 0; i < all.Length; i++) all[i] = CoatDye.Of(all[i]);
            to.SetPixels32(all);
            to.Apply(true, true);
            return to;
        }
    }
}
