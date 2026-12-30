using UnityEngine;
using UnityEngine.UI;

namespace Ahoy.UI
{
    /// <summary>What a spyglass shuts out: all but a circle, black round it and soft at the rim. The change of view happens while it is dark.</summary>
    public sealed class ScopeView
    {
        readonly UiRoot _ui; readonly RectTransform _root, _ring, _left, _right; readonly Image _dark; readonly CanvasGroup _group; Texture2D _made;

        public ScopeView(UiRoot ui)
        {
            _ui = ui; _root = Kit.Fill("Spyglass", ui.Canvas); _group = Kit.Group(_root, 0f);
            var mid = new Vector2(0.5f, 0.5f);
            _ring = Kit.Box("circle", _root, mid, mid, Vector2.zero, Vector2.zero); var pic = _ring.gameObject.AddComponent<RawImage>(); pic.raycastTarget = false; pic.texture = Circle();
            _left = Side(0f); _right = Side(1f);
            _dark = Kit.Fill("dark", _root).gameObject.AddComponent<Image>(); _dark.raycastTarget = false; _dark.color = Color.clear;
        }

        RectTransform Side(float x)
        {
            var rt = Kit.Box("side", _root, new Vector2(x, 0.5f), new Vector2(x, 0.5f), Vector2.zero, Vector2.zero); var i = rt.gameObject.AddComponent<Image>(); i.color = Color.black; i.raycastTarget = false; return rt;
        }

        Texture2D Circle()
        {
            const int n = 512; _made = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "spyglass" }; var px = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f, r = Mathf.Sqrt(dx * dx + dy * dy);
                    float rim = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.93f, 0.965f, r)), shade = 0.55f * Mathf.InverseLerp(0.6f, 0.95f, r); // the glass darkens before it ends
                    px[y * n + x] = new Color32(0, 0, 0, (byte)(255f * Mathf.Max(rim, shade * shade)));
                }
            _made.SetPixels32(px); _made.Apply(false, true); return _made;
        }

        public void Dispose() { if (_made != null) Object.Destroy(_made); }

        public void Tick()
        {
            var c = Captain.Instance; bool up = c != null && c.GlassUp; float dark = c != null ? c.GlassDark : 0f;
            _group.Show(up || dark > 0f ? 1f : 0f); if (!up && dark <= 0f) return;
            _ring.gameObject.SetActive(up); _left.gameObject.SetActive(up); _right.gameObject.SetActive(up);
            if (up)
            {
                var size = _ui.Canvas.rect.size; float d = size.y * 1.04f; _ring.sizeDelta = new Vector2(d, d);
                _left.sizeDelta = _right.sizeDelta = new Vector2(Mathf.Max(0f, (size.x - d) * 0.5f + 1f), d);
            }
            _dark.Tint(new Color(0f, 0f, 0f, dark));
        }
    }
}
