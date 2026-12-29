using Ahoy.Net;
using UnityEngine;
using UnityEngine.UI;

namespace Ahoy.UI
{
    /// <summary>
    /// Playing together: a line at the top for what has become of the friend, and a small mark over them when they are far off or out
    /// of sight. Nothing at all when playing alone.
    /// </summary>
    public sealed class FriendSigns
    {
        const float Height = 52f, Told = 5f;
        readonly UiRoot _ui; readonly RectTransform _note, _mark, _arrow; readonly CanvasGroup _noteGroup, _markGroup; readonly Text _words;
        string _said = ""; float _noteAlpha, _markAlpha, _since; Fate _fate; Vector2 _at;

        public FriendSigns(UiRoot ui)
        {
            _ui = ui; var mid = new Vector2(0.5f, 0.5f); var bottom = new Vector2(0.5f, 0f);
            _note = Kit.Box("Friend note", ui.Safe, bottom, bottom, new Vector2(0f, 34f), new Vector2(300f, Height)); _noteGroup = Kit.Group(_note, 0f);
            Kit.Plate("pill", _note, Height);
            _words = Kit.Words("", _note, Kit.Body, 26f, Kit.Cream, TextAnchor.MiddleCenter, mid, mid, Vector2.zero, false);
            _mark = Kit.Box("Friend mark", ui.Canvas, mid, mid, Vector2.zero, new Vector2(130f, 40f)); _markGroup = Kit.Group(_mark, 0f);
            Kit.Plate("pill", _mark, 40f);
            Kit.Words("Friend", _mark, Kit.Body, 22f, Kit.Cream, TextAnchor.MiddleCenter, mid, mid, Vector2.zero, false);
            _arrow = Kit.Pic("arrow", _mark, Vector2.zero, new Vector2(30f, 30f)).rectTransform;
        }

        public void Tick(float dt)
        {
            if (!Duo.On) { _fate = Fate.Absent; if (_noteAlpha <= 0f && _markAlpha <= 0f) return; }
            Note(dt);
            Mark(dt);
        }

        void Note(float dt)
        {
            string say = "";
            _since += dt;
            if (Duo.On && Run.State != RunState.Haul)
            {
                var fate = Duo.World.Fates[1 - Duo.Me];
                if (fate != _fate) { _fate = fate; _since = 0f; }
                if (Duo.Rig.S.Stalled) say = "Can't hear your friend just now...";
                else if (Duo.Rig.LeftFor < Told) say = "Your friend has left. Carry on!";
                else if (Duo.Watching) say = fate == Fate.Playing ? "You went down. Watching your friend." : "Your friend got away!";
                else if (_since < Told && World.Made(fate)) say = "Your friend is on the raft";
                else if (_since < Told && fate == Fate.Lost) say = "Your friend went down with the ship";
            }
            if (say.Length > 0 && say != _said) { _said = say; _words.text = say; _note.sizeDelta = new Vector2(_words.preferredWidth + 56f, Height); }
            _noteAlpha = Mathf.MoveTowards(_noteAlpha, say.Length > 0 ? 1f : 0f, dt * 5f);
            _noteGroup.Show(Ease.InOut(_noteAlpha));
        }

        void Mark(float dt)
        {
            var f = Duo.Friend; var me = Links.Player?.Transform;
            bool want = false; float angle = 180f; var at = Vector2.zero;
            if (f != null && me != null && Duo.FriendPlaying && (Run.State == RunState.Scramble || Run.State == RunState.Leap || Run.State == RunState.Aboard))
            {
                bool front = _ui.Project(f.Eyeline + ShipMotion.WorldUp * 1.15f, out var p);
                var half = _ui.Canvas.rect.size * 0.5f;
                if (!front) { p = -p; if (p.sqrMagnitude < 1f) p = Vector2.down; p = p.normalized * (half.x + half.y); }
                bool outside = !front || Mathf.Abs(p.x) > half.x - 40f || Mathf.Abs(p.y) > half.y - 40f;
                if (outside)
                {
                    var dir = p.normalized;
                    at = new Vector2(dir.x * (Mathf.Min(half.x, half.y * Layout.MaxAspect) - 130f), dir.y * (half.y - 130f) * 0.8f);
                    angle = Mathf.Atan2(p.y - at.y, p.x - at.x) * Mathf.Rad2Deg - 90f; want = true;
                }
                // Close by and in plain sight they need no label.
                else if (Vector3.Distance(f.Eyeline, me.position) > 6f || ShipProbe.Blocked(Links.Camera != null ? Links.Camera.transform.position : me.position, f.Eyeline)) { at = p + new Vector2(0f, 26f); want = true; }
            }
            _markAlpha = Mathf.MoveTowards(_markAlpha, want ? 1f : 0f, dt * 5f);
            _markGroup.Show(Ease.InOut(_markAlpha) * 0.85f);
            if (!want) return;
            _at = Vector2.Lerp(at, _at, Mathf.Exp(-22f * dt));
            _mark.anchoredPosition = _at;
            var turn = Quaternion.Euler(0f, 0f, angle);
            var out_ = turn * Vector3.up; _arrow.localRotation = turn; _arrow.anchoredPosition = new Vector2(out_.x * 78f, out_.y * 34f);
        }
    }
}
