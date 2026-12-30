using UnityEngine;

namespace Ahoy.UI
{
    /// <summary>Out at sea, one small picture when somebody ought to drink and one when they ought to eat. Nothing the rest of the time.</summary>
    public sealed class NeedSigns
    {
        const float Low = 0.42f, Enough = 0.55f, Size = 62f;

        sealed class Sign { public RectTransform Rt; public CanvasGroup Group; public float Alpha; public bool On; public Spring Pop = new Spring(1f); }
        readonly Sign _water, _food; float _time;

        public NeedSigns(UiRoot ui) { _water = Make(ui, "item_water"); _food = Make(ui, "item_hardtack"); }

        static Sign Make(UiRoot ui, string sprite)
        {
            var mid = new Vector2(0.5f, 0.5f); var s = new Sign();
            s.Rt = Kit.Box("Need " + sprite, ui.Safe, new Vector2(1f, 0f), mid, new Vector2(-Layout.Edge - Size * 0.5f, Layout.Edge + Size * 0.5f), Vector2.one * Size); s.Group = Kit.Group(s.Rt, 0f);
            Kit.Pic("soft", s.Rt, mid, mid, Vector2.zero, Vector2.one * Size * 1.7f, Kit.A(Kit.Hex("0a1620"), 0.6f));
            Kit.Pic(sprite, s.Rt, mid, mid, Vector2.zero, Vector2.one * Size);
            return s;
        }

        public void Tick(float dt)
        {
            var sea = Run.State == RunState.Sea ? AtSea.LegSea.Current : null; _time += dt;
            Show(_water, sea != null ? sea.State.Water : 1f, 0f, dt);
            Show(_food, sea != null ? sea.State.Food : 1f, _water.Alpha * (Size + 14f), dt);
        }

        void Show(Sign s, float left, float along, float dt)
        {
            bool on = s.On ? left < Enough : left < Low;
            if (on && !s.On) s.Pop.Snap(0.6f);
            s.On = on; s.Alpha = Mathf.MoveTowards(s.Alpha, on ? 1f : 0f, dt * 2f);
            // The further it has gone, the more it stirs.
            float urge = Mathf.Clamp01((Low - left) / 0.25f);
            s.Group.Show(Ease.InOut(s.Alpha) * Mathf.Lerp(0.8f, 1f, urge));
            if (s.Alpha <= 0f) return;
            s.Rt.anchoredPosition = new Vector2(-Layout.Edge - Size * 0.5f - along, Layout.Edge + Size * 0.5f);
            s.Rt.localScale = Vector3.one * (s.Pop.Step(1f, 2.8f, 0.45f, dt) * (1f + 0.06f * urge * Mathf.Sin(_time * 3.5f)));
        }
    }
}
