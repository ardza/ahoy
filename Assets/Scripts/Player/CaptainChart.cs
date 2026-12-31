using UnityEngine;

namespace Ahoy
{
    /// The map held open: a tap of Use opens it and puts it away again. They can walk with it, and everything goes on round them; anything else they do puts it away.
    public sealed partial class Captain
    {
        bool _reads; ChartPose _chartPose;
        /// This PC's captain has it open now.
        internal static bool Reading => Instance != null && Instance._reads;
        /// They look through the spyglass. / The way they look, degrees.
        internal static bool Spying => Instance != null && Instance._use.Looking;
        internal static float LookYaw => Instance != null ? Instance.Rig.Yaw : 0f;
        const float ReadingPace = 0.6f;

        ItemObject Map() { for (int i = 0; i < _hands.Count; i++) { var it = _hands.ItemAt(i); if (it != null && it.Number == ItemCatalog.MapNumber) return it; } return null; }
        /// It takes both hands.
        bool CanRead => AtSea.LegSea.Current?.Chart != null && !_hands.HandsBusy && !Carrying && !Pulling && _rod == RodState.Away && Map() != null;

        /// may: nothing else has the hands. tap: Use, with nothing else for it to do. True while it is open.
        bool TickChart(bool may, bool tap, ref Vector3 wish)
        {
            bool was = _reads; may &= CanRead && !Reads && !Eating && !Striking && !_use.Looking && Emote.Now == null;
            if (!may || _reads && (Controls.GrabDown || Controls.ThrowDown || Controls.DropDown || Controls.JumpDown || Controls.PeeDown || Controls.AimHeld)) _reads = false; else if (tap) _reads = !_reads;
            if (_reads != was) { if (_reads) EndEmote(); Sfx.PlayAt("grab", Eyeline, 0.4f); Controls.Rumble(0.05f, 0.2f, 0.06f); }
            if (_reads) wish *= ReadingPace; return _reads;
        }

        /// After the hands have been followed.
        void ShowChart(float dt)
        {
            if (_chartPose == null) { if (!_reads) return; _chartPose = new ChartPose(_pivot, _body); }
            var map = Map(); if (map != null) _chartPose.Hold(map.transform);
        }

        bool _bare;
        /// The view comes down past the hat onto the map: as long as it is that near, there is no head on this PC. The friend's PC shows them whole. After the camera has moved.
        void Bare()
        {
            var head = _body.Head; if (head == null) return; float gap = (Rig.transform.position - (transform.position + Vector3.up * 1.3f)).magnitude;
            bool bare = _reads && gap < (_bare ? 1.15f : 1f) && !Rig.FirstPerson; if (!bare && !_bare) return; _bare = bare; head.localScale = Vector3.one * (bare ? 0.001f : 1f);
        }

        /// The friend's PC is told that both hands are on it: that is what holding it open looks like from there.
        void TellChart(ref Net.CaptainState s)
        {
            if (!_reads) return; byte n = (byte)(ItemCatalog.MapNumber + 1); if (s.Pocket1 == n) s.Pocket1 = 0; else if (s.Pocket2 == n) s.Pocket2 = 0; else if (s.Pocket3 == n) s.Pocket3 = 0; s.Right = n; s.TwoHanded = true;
        }
    }
}
