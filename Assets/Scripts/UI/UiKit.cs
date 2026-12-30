using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Ahoy.UI
{
    /// A value on a spring. Freq is wobbles per second, damp 1 = no overshoot.
    public struct Spring
    {
        public float Value, Velocity;
        public Spring(float v) { Value = v; Velocity = 0f; }
        public void Snap(float v) { Value = v; Velocity = 0f; }

        /// Exact enough at any frame rate: semi-implicit and unconditionally stable.
        public float Step(float target, float freq, float damp, float dt)
        {
            if (dt <= 0f) return Value;
            float w = 2f * Mathf.PI * freq, f = 1f + 2f * dt * damp * w, ww = w * w, hww = dt * ww, hhww = dt * hww, inv = 1f / (f + hhww);
            float x = (f * Value + dt * Velocity + hhww * target) * inv;
            Velocity = (Velocity + hww * (target - Value)) * inv;
            Value = x;
            return x;
        }
    }

    public static class Ease
    {
        public static float Damp(float from, float to, float rate, float dt) => Mathf.Lerp(to, from, Mathf.Exp(-rate * dt));
        public static float Out(float t) { t = 1f - Mathf.Clamp01(t); return 1f - t * t * t; }
        public static float InOut(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
        /// Overshoots a little, then settles.
        public static float Pop(float t) { t = Mathf.Clamp01(t) - 1f; return 1f + 2.4f * t * t * t + 1.4f * t * t; }
    }

    /// <summary>Colours, sprites, fonts and small builders, so every screen is made of the same parts.</summary>
    public static class Kit
    {
        public static readonly Color Cream = Hex("ffe9bd"), Amber = Hex("ffbf3f"), Ink = Hex("241a24"), Night = Hex("1c1626"), Teal = Hex("2fb3b8"), Red = Hex("ff5a3c"), Faded = Hex("b7a98f");
        public static readonly Color DeepSea = Hex("0c3a4a");

        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        static Texture2D _atlas, _more, _book;
        static Font _display, _body;

        public static Font Display => _display != null ? _display : _display = LoadFont("UI/Fonts/LilitaOne");
        public static Font Body => _body != null ? _body : _body = LoadFont("UI/Fonts/Nunito-ExtraBold");

        static Font LoadFont(string path)
        {
            var f = Resources.Load<Font>(path);
            if (f == null) { Debug.LogWarning("Ahoy UI: missing font " + path); f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
            return f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() { Cache.Clear(); _atlas = _more = _book = null; _display = _body = null; }

        /// Atlas sprites are drawn at twice design size, hence 200 pixels per unit against the canvas's 100.
        public static Sprite Sprite(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (Cache.TryGetValue(name, out var s) && s != null) return s;
            // Two sheets, for the first is full; and the notebook, which is only loaded once somebody has made something.
            Texture2D sheet; int wide, high;
            if (UiAtlas.Rects.TryGetValue(name, out var r)) { if (_atlas == null) _atlas = Resources.Load<Texture2D>("UI/atlas"); sheet = _atlas; wide = UiAtlas.Width; high = UiAtlas.Height; }
            else if (UiAtlasMore.Rects.TryGetValue(name, out r)) { if (_more == null) _more = Resources.Load<Texture2D>("UI/atlas2"); sheet = _more; wide = UiAtlasMore.Width; high = UiAtlasMore.Height; }
            else if (UiBook.Rects.TryGetValue(name, out r)) { if (_book == null) _book = Resources.Load<Texture2D>("UI/book"); sheet = _book; wide = UiBook.Width; high = UiBook.Height; }
            else return null;
            if (sheet == null) return null;
            // Import settings could have resized the texture, so scale from the size it was drawn at.
            float kx = (float)sheet.width / wide, ky = (float)sheet.height / high;
            var rect = new Rect(r[0] * kx, sheet.height - (r[1] + r[3]) * ky, r[2] * kx, r[3] * ky);
            s = UnityEngine.Sprite.Create(sheet, rect, new Vector2(0.5f, 0.5f), 200f * kx, 0, SpriteMeshType.FullRect, new Vector4(r[4] * kx, r[5] * ky, r[6] * kx, r[7] * ky));
            s.name = name;
            Cache[name] = s;
            return s;
        }

        public static bool HasSprite(string name) => UiAtlas.Rects.ContainsKey(name) || UiAtlasMore.Rects.ContainsKey(name) || UiBook.Rects.ContainsKey(name);

        public static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
        public static Color A(Color c, float a) { c.a = a; return c; }

        public static RectTransform Box(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = 5 };
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Fill(string name, Transform parent)
        {
            var rt = Box(name, parent, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);

        /// Centre-anchored picture.
        public static Image Pic(string sprite, Transform parent, Vector2 pos, Vector2 size, Color? tint = null) => Pic(sprite, parent, Mid, Mid, pos, size, tint);

        public static Image Pic(string sprite, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color? tint = null)
        {
            var img = Box(sprite, parent, anchor, pivot, pos, size).gameObject.AddComponent<Image>();
            img.sprite = Sprite(sprite);
            img.raycastTarget = false;
            if (img.sprite != null && img.sprite.border != Vector4.zero) img.type = Image.Type.Sliced;
            img.color = tint ?? Color.white;
            return img;
        }

        /// Background plate that fills its parent, with fully round ends for a bar of this height.
        public static Image Plate(string sprite, RectTransform parent, float height)
        {
            var i = Pic(sprite, parent, Vector2.zero, Vector2.zero);
            i.rectTransform.anchorMin = Vector2.zero; i.rectTransform.anchorMax = Vector2.one;
            Round(i, height);
            return i;
        }

        public static void Round(Image i, float height) { if (i.sprite != null) i.pixelsPerUnitMultiplier = i.sprite.border.x / i.sprite.pixelsPerUnit * 200f / Mathf.Min(height, 84f); }

        public static Text Words(string text, Transform parent, Font font, float size, Color color, TextAnchor align, Vector2 anchor, Vector2 pivot, Vector2 pos, bool shadow = true)
        {
            var t = Box("text", parent, anchor, pivot, pos, new Vector2(1400f, size * 1.5f)).gameObject.AddComponent<Text>();
            t.font = font; t.fontSize = Mathf.RoundToInt(size); t.color = color; t.alignment = align; t.text = text;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false; t.supportRichText = true;
            if (shadow)
            {
                var s = t.gameObject.AddComponent<Shadow>();
                s.effectColor = new Color(0.05f, 0.03f, 0.08f, 0.75f); s.effectDistance = new Vector2(0f, -Mathf.Max(1.5f, size * 0.07f));
            }
            return t;
        }

        public static CanvasGroup Group(RectTransform rt, float alpha = 1f)
        {
            var g = rt.gameObject.AddComponent<CanvasGroup>();
            g.alpha = alpha; g.interactable = g.blocksRaycasts = false;
            return g;
        }

        public static void Show(this CanvasGroup g, float alpha)
        {
            if (!Mathf.Approximately(g.alpha, alpha)) g.alpha = alpha;
            bool on = alpha > 0.002f;
            if (g.gameObject.activeSelf != on) g.gameObject.SetActive(on);
        }

        public static void Tint(this Graphic g, Color c) { if (g.color != c) g.color = c; }

        public static Color SpeakerColour(string id)
        {
            switch (id)
            {
                case "wren": return Hex("ffc94d");
                case "pip": return Hex("ff9a63");
                case "oda": return Hex("f3b27a");
                case "doc": return Hex("b9d0e8");
                case "biscuit": return Hex("ff7a70");
                default: return Cream;
            }
        }

        public static string SpeakerName(string id)
        {
            if (string.IsNullOrEmpty(id)) return "";
            return char.ToUpperInvariant(id[0]) + id.Substring(1);
        }
    }

    /// <summary>A button picture: PlayStation shapes, other pads' letters, mouse buttons or a keycap with its name on.</summary>
    public sealed class GlyphView
    {
        public readonly RectTransform Rect;
        readonly Image _img; readonly Text _label; readonly float _size;
        string _shown;
        public float Width { get; private set; }

        public GlyphView(Transform parent, float size)
        {
            _size = size; Width = size;
            Rect = Kit.Box("glyph", parent, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(size, size));
            _img = Kit.Pic("key", Rect, Vector2.zero, new Vector2(size, size));
            _label = Kit.Words("", Rect, Kit.Body, size * 0.44f, Kit.Ink, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, false);
        }

        public bool Set(Act act) => Set(Controls.Glyph(act) ?? "", Controls.UsingGamepad);

        /// The controls page shows both devices at once, so it says which kind of button it wants.
        public bool Set(string g, bool pad)
        {
            if (g == _shown) return false;
            _shown = g;
            string sprite = SpriteFor(g); float w = _size;
            _label.text = "";
            if (sprite != null)
            {
                if (sprite == "pad_l1" || sprite == "pad_r1" || sprite == "pad_l2" || sprite == "pad_r2") w = _size * 144f / 104f;
            }
            else if (pad)
            {
                sprite = "pad_face"; Label(g, Kit.Cream, 0f, g.Length > 1 ? 0.34f : 0.5f);
            }
            else
            {
                sprite = "key"; Label(g, Kit.Ink, _size * 0.075f, g.Length > 1 ? 0.36f : 0.46f);
                w = Mathf.Max(_size, _label.preferredWidth + _size * 0.52f);
            }
            _img.sprite = Kit.Sprite(sprite);
            _img.type = sprite == "key" ? Image.Type.Sliced : Image.Type.Simple;
            // The keycap's border is drawn for a 56 pixel key.
            _img.pixelsPerUnitMultiplier = sprite == "key" ? 56f / _size : 1f;
            Width = w;
            Rect.sizeDelta = _img.rectTransform.sizeDelta = new Vector2(w, _size);
            return true;
        }

        void Label(string s, Color c, float up, float size)
        {
            _label.text = s; _label.color = c; _label.fontSize = Mathf.RoundToInt(_size * size); _label.rectTransform.anchoredPosition = new Vector2(0f, up);
        }

        static string SpriteFor(string g)
        {
            switch (g)
            {
                case "\u00D7": case "\u2715": case "Cross": return "ps_cross";
                case "\u25CB": case "Circle": return "ps_circle";
                case "\u25A1": case "Square": return "ps_square";
                case "\u25B3": case "Triangle": return "ps_triangle";
                case "L1": return "pad_l1";
                case "R1": return "pad_r1";
                case "L2": return "pad_l2";
                case "R2": return "pad_r2";
                case "L3": return "pad_l3";
                case "L": case "LS": return "pad_ls";
                case "R": case "RS": return "pad_rs";
                case "Mouse": return "mouse";
                case "Up": return "pad_up";
                case "Down": return "pad_down"; case "Right": return "pad_right";
                case "Options": case "Menu": return "pad_options";
                case "Left click": return "mouse_l";
                case "Right click": return "mouse_r";
                default: return null;
            }
        }
    }

    /// Number made of the chunky drawn numerals.
    public sealed class DigitsView
    {
        public readonly RectTransform Rect;
        readonly Image[] _d; readonly float _step;
        int _shown = -1;

        public DigitsView(Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, float w, float h, float step, int max = 2)
        {
            _step = step;
            Rect = Kit.Box("digits", parent, anchor, pivot, pos, new Vector2(step * max, h));
            _d = new Image[max];
            for (int i = 0; i < max; i++) _d[i] = Kit.Pic("digit_0", Rect, Vector2.zero, new Vector2(w, h));
        }

        public bool Set(int n)
        {
            n = Mathf.Max(0, n);
            if (n == _shown) return false;
            _shown = n;
            int count = 1, m = n;
            while ((m /= 10) > 0 && count < _d.Length) count++;
            for (int i = 0; i < _d.Length; i++)
            {
                bool on = i < count;
                _d[i].enabled = on;
                if (!on) continue;
                _d[i].sprite = Kit.Sprite("digit_" + n % 10); n /= 10;
                _d[i].rectTransform.anchoredPosition = new Vector2(((count - 1) * 0.5f - i) * _step, 0f);
            }
            return true;
        }

        public void Tint(Color c) { foreach (var d in _d) d.Tint(c); }
    }
}
