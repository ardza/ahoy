using UnityEngine;
using UnityEngine.UI;

namespace Ahoy.UI
{
    /// <summary>
    /// A ring of small pictures while the emote button is held. It lays itself out from whatever Captain.EmoteRing holds, and says
    /// nothing but the name of the one pointed at. What can't be done just now is faint.
    /// </summary>
    public sealed class EmoteWheel
    {
        sealed class Spot { public RectTransform Rect; public CanvasGroup Group; public Image Plate, Pic; public Spring Grow; public EmoteDef What; }

        readonly RectTransform _root, _name, _dot; readonly CanvasGroup _group, _nameGroup; readonly Text _word; readonly Spot[] _spots = new Spot[EmoteTable.All.Length];
        float _alpha; Spring _open = new Spring(0f); int _count, _chosen = -1;

        public EmoteWheel(UiRoot ui)
        {
            var mid = new Vector2(0.5f, 0.5f);
            _root = Kit.Box("Emotes", ui.Canvas, mid, mid, new Vector2(0f, Layout.EmoteRise), Vector2.zero); _group = Kit.Group(_root, 0f);
            float shade = (Layout.EmoteRadius + Layout.EmotePlate) * 3f;
            Kit.Pic("soft", _root, Vector2.zero, new Vector2(shade, shade), Kit.A(Kit.Hex("0d0814"), 0.6f));
            _dot = Kit.Pic("arrow", _root, Vector2.zero, new Vector2(Layout.EmoteArrow, Layout.EmoteArrow)).rectTransform;
            for (int i = 0; i < _spots.Length; i++)
            {
                var s = _spots[i] = new Spot { Rect = Kit.Box("spot", _root, mid, mid, Vector2.zero, Vector2.zero) }; s.Group = Kit.Group(s.Rect);
                s.Plate = Kit.Pic("slot", s.Rect, Vector2.zero, Vector2.one * Layout.EmotePlate);
                s.Pic = Kit.Pic("", s.Rect, Vector2.zero, Vector2.one * Layout.EmotePicture);
            }
            _name = Kit.Box("Emote name", _root, mid, mid, Vector2.zero, new Vector2(200f, Layout.EmoteNameHeight)); _nameGroup = Kit.Group(_name, 0f);
            Kit.Plate("pill", _name, Layout.EmoteNameHeight);
            _word = Kit.Words("", _name, Kit.Body, Layout.EmoteNameText, Kit.Cream, TextAnchor.MiddleCenter, mid, mid, Vector2.zero, false);
            _group.Show(0f);
        }

        public void Tick(float dt)
        {
            var me = Captain.Instance;
            bool open = Emotes.Enabled && me != null && me.EmoteWheelOpen && !Run.MenuOpen && !Run.Paused;
            if (!open && _alpha <= 0f) { _open.Snap(0f); _chosen = -1; return; }
            _alpha = Mathf.MoveTowards(_alpha, open ? 1f : 0f, dt * (open ? 9f : 7f));
            _group.Show(Ease.InOut(_alpha));
            float k = _open.Step(open ? 1f : 0.86f, 4.2f, 0.75f, dt);
            _root.localScale = Vector3.one * Mathf.Lerp(0.8f, 1f, k);
            if (!open) return;

            _count = me.EmoteCount;
            int chosen = me.EmotePick.Chosen < _count ? me.EmotePick.Chosen : -1;
            // Room for each on the ring, however many there are.
            float size = Mathf.Min(1f, 2f * Layout.EmoteRadius * Mathf.Sin(Mathf.PI / Mathf.Max(2, _count)) * 0.94f / Layout.EmotePlate);
            for (int i = 0; i < _spots.Length; i++)
            {
                var s = _spots[i]; bool on = i < _count;
                if (s.Rect.gameObject.activeSelf != on) s.Rect.gameObject.SetActive(on);
                if (!on) continue;
                if (s.What != me.EmoteRing[i]) { s.What = me.EmoteRing[i]; s.Pic.sprite = Kit.Sprite("emote_" + s.What.Id); s.Pic.enabled = s.Pic.sprite != null; }
                bool can = me.CanEmote(s.What), mine = i == chosen;
                float grow = s.Grow.Step(mine ? 1f : 0f, 5f, 0.6f, dt);
                s.Rect.anchoredPosition = WheelPick.Place(i, _count) * (Layout.EmoteRadius + 8f * grow);
                s.Rect.localScale = Vector3.one * (size * (1f + 0.17f * grow));
                s.Plate.Tint(mine ? Kit.Amber : Color.white);
                s.Group.alpha = Ease.Damp(s.Group.alpha, can ? 1f : 0.35f, 14f, dt);
            }
            if (chosen != _chosen)
            {
                _chosen = chosen;
                if (chosen >= 0) { _word.text = me.EmoteRing[chosen].Name; _name.sizeDelta = new Vector2(_word.preferredWidth + 48f, Layout.EmoteNameHeight); Sfx.PlayUi("ui_move", 0.6f); }
            }
            _nameGroup.Show(chosen >= 0 ? 1f : 0f);
            var p = me.EmotePick.Pointer; float far = p.magnitude;
            _dot.gameObject.SetActive(far > 0.12f);
            if (far > 0.12f) { _dot.anchoredPosition = p / far * (Layout.EmoteRadius - Layout.EmotePlate * 0.5f - 24f) * Mathf.Max(0.45f, far); _dot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg - 90f); }
        }
    }
}
