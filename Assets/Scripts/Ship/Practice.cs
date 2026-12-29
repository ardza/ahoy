using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// The practice before the first run ever, for the UI to put hints to. It happens during Prelude, with the captain
    /// in full control and the clock standing still.
    /// </summary>
    public static class Practice
    {
        const string SeenKey = "ahoy.practised", With = "rope";

        /// From the start of the first run until the ship is hit.
        public static bool Active { get; private set; }
        public static PracticeStep Step => _plan.Step;
        /// True if the next run will open with the practice.
        public static bool Wanted => PlayerPrefs.GetInt(SeenKey, 0) == 0;

        /// Gets on with it: the ship is hit straight away.
        public static void Skip() { if (Active) _skip = true; }
        /// Shows it again at the start of the next run.
        public static void Replay() { PlayerPrefs.SetInt(SeenKey, 0); PlayerPrefs.Save(); }

        static readonly PracticePlan _plan = new PracticePlan();
        static ItemObject _item;
        static bool _skip;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Stop();

        internal static void Stop() { Active = _skip = false; _item = null; _plan.Begin(); }

        internal static void Begin(ItemSpawner items)
        {
            Stop();
            Active = true;
            _item = items.Only(With);
            if (_item != null) ItemSpawner.PutDown(_item, PracticePlan.Spot);
        }

        /// True when it's over and the ship should be hit.
        internal static bool Tick(float dt)
        {
            var who = Links.Player;
            if (_skip || who == null || _item == null || _item.Def == null) return Finish();
            var at = who.Transform.position;
            bool onShip = !who.InWater && ShipSolids.OverHull(at, 0.3f) && at.y > ShipLayout.HoldFloorY - 0.5f;
            _plan.Tick(dt, at, onShip, _item.Held, _item.Aboard, _item.transform.position, _item.WetSince >= 0f);
            if (_plan.ReturnItem)
            {
                ItemSpawner.PutDown(_item, PracticePlan.Spot);
                Sfx.PlayAt("drop", PracticePlan.Spot, 0.8f);
            }
            if (_plan.ReturnCaptain) who.Teleport(PracticePlan.BackOnDeck, 270f);
            return _plan.Over && Finish();
        }

        static bool Finish()
        {
            Stop();
            PlayerPrefs.SetInt(SeenKey, 1);
            PlayerPrefs.Save();
            return true;
        }
    }
}
