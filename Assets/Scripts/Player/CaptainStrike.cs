using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// Striking with whatever is in the hand. The blow, its time and its picture are the captain's; whether it hits anything is for whoever
    /// is struck to say. Both of these stay empty until somebody fills them: then there is no threat, and every blow is a miss.
    /// </summary>
    public static class Swing
    {
        /// Set AtStart to true to have it in the game. Needs Using as well.
        const bool AtStart = false;
        public static bool Enabled = AtStart;
        /// Something is coming at whoever stands on the raft, now. While it is, Use always strikes, with anything or with a boot.
        public static System.Func<bool> Threat;
        /// A blow has landed: with what (null: a boot), from where, and which way they face. True if it hit. Once for every blow, on the PC of whoever strikes.
        public static System.Func<ItemObject, Vector3, Vector3, bool> Struck;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Enabled = AtStart; Threat = null; Struck = null; }
        public static bool Here => Enabled && Using.Here;
    }

    public sealed partial class Captain
    {
        readonly StrikeClock _blow = new StrikeClock(); StrikePose _strikePose; ItemObject _strikes; SwingKind _swing;
        /// Shown striking. A slow weapon being drawn back in after a miss doesn't keep the arms up.
        bool Striking => _blow.Time < StrikeRules.Seconds && _blow.Busy;
        bool Threatened => Swing.Here && _motor.OnRaft && Swing.Threat != null && Swing.Threat();
        bool StrikesLeft { get { if (_strikes != null) for (int i = 0; i < _hands.Count; i++) if (ReferenceEquals(_hands.ItemAt(i), _strikes)) return _hands.SlotAt(i) == CarrySlot.LeftHand; return false; } }

        /// What is in the hands and does the most. Null: nothing is.
        ItemObject BestToStrike()
        {
            ItemObject best = null; int rank = 0;
            for (int i = _hands.Count - 1; i >= 0; i--) { var it = _hands.ItemAt(i); if (it == null || _hands.SlotAt(i) == CarrySlot.Pocket) continue; int r = StrikeRules.Rank(it.Def.Id); if (r > rank) { rank = r; best = it; } }
            return best;
        }

        /// may: they stand on their feet with nothing else in hand to do.
        void TickStrike(bool may, float dt)
        {
            if (!may) { _blow.Cancel(); _blow.Tick(dt); return; }
            if (!_blow.Tick(dt)) return;
            bool hit = false; if (Swing.Struck != null && (_strikes == null || _hands.Has(_strikes))) hit = Swing.Struck(_strikes, transform.position, transform.forward);
            _blow.Landed(hit); Controls.Rumble(hit ? 0.7f : 0.12f, hit ? 0.6f : 0.2f, hit ? 0.14f : 0.06f); if (hit) Rig.AddShake(0.12f);
        }

        void Strike(ItemObject with, bool threat)
        {
            var id = with != null ? with.Def.Id : null; if (!_blow.Begin(id, threat)) return;
            _strikes = with; _swing = StrikeRules.Kind(id);
            _faceTime = StrikeRules.Seconds; EndEmote(); Sfx.PlayAt("throw", transform.position + Vector3.up, _swing == SwingKind.Boot ? 0.45f : 0.75f);
        }
    }
}
