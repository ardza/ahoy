using UnityEngine;

namespace Ahoy
{
    /// Looking over what is on the raft, and taking one thing off it. The picture of it is the UI's.
    public sealed partial class Captain
    {
        /// How far from the raft's edge it still works, metres.
        const float CargoReach = 1.6f;
        /// Held open: the camera stays put while the mouse or the right stick points, and Grab, Throw, Drop and Use wait.
        internal bool CargoOpen { get; private set; }
        /// It closed for another reason than letting go, and the button is still down. It has to be let go before it opens again.
        internal bool CargoCancelled { get; private set; }
        /// Shut it and take nothing: something more pressing has come up.
        internal void CancelCargo() { if (CargoOpen) { CargoOpen = false; CargoCancelled = true; } }

        /// On the raft or beside it, out at sea, with a hand to spare for it.
        internal bool CargoNear
        {
            get
            {
                var raft = Raft.Current; if (!Using.Here || !Using.Cargo || raft == null || Paddling || Carrying || Pulling || _motor.Swimming || _motor.Lifted || _throwIn >= 0f || Eating || GlassUp) return false;
                return raft.Cargo.Count > 0 && (_motor.OnRaft || raft.Contains(transform.position, CargoReach) && Mathf.Abs(raft.Above(transform.position)) < 1.5f);
            }
        }

        void TickCargo(bool may)
        {
            if (!Controls.CargoHeld) { CargoOpen = CargoCancelled = false; return; }
            bool can = may && CargoNear && !EmoteWheelOpen && !Run.MenuOpen;
            if (!can) { CargoOpen = false; CargoCancelled = true; } else if (!CargoCancelled) CargoOpen = true;
            if (CargoOpen) { Controls.Look = Vector2.zero; _stickRest = 0.5f; } // and for as long as they still lean on the stick from pointing: see Choose
        }

        /// <summary>
        /// Off the raft and into the hands or a pocket, by the ordinary rules; what has to make way goes onto the raft. Call it on the frame
        /// the button is let go or the one after. False: it can't be had, because it isn't there any more or the friend was first.
        /// </summary>
        internal bool TakeFromRaft(ItemObject item)
        {
            if (item == null || !item.Aboard || !CargoNear || !Net.Duo.Free(item)) return false;
            Take(item); _reach.Clear();
            return _hands.Has(item);
        }
    }
}
