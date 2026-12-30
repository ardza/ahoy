using UnityEngine;

namespace Ahoy
{
    /// Eating and drinking, where it can be seen.
    public sealed partial class Captain
    {
        EatPose _eatPose; BodyAct _eats; float _eatKind, _eatTime, _eatRest; Vector3 _eatAt;
        /// At it, or only just done.
        internal static bool Eating => Instance != null && (Instance._eats != BodyAct.Move || Instance._eatRest > 0f);
        /// A hand to do it with, and both feet on the ground.
        internal static bool CanEat => !Eating && Instance != null && !Instance._hands.TwoHanded && !(Instance._hands.Holds(CarrySlot.RightHand) && Instance._hands.Holds(CarrySlot.LeftHand)) && !Instance._motor.Swimming && !Instance.Paddling && !Instance.Carrying;

        /// kind: one of EatPose's. at: what the hand goes to.
        internal void Eat(BodyAct act, float kind, Vector3 at) { _eats = act; _eatThing = null; _eatKind = kind; _eatAt = at; _eatTime = 0f; _act = BodyAct.Move; EndEmote(); }

        ItemObject _eatThing; bool _eatLeft;
        /// Something that is being carried already: out of the tin or the net with the free hand, if there is one, otherwise the thing itself to the mouth.
        void EatHeld(BodyAct act, ItemObject thing)
        {
            bool right = _hands.Holds(CarrySlot.RightHand), left = _hands.Holds(CarrySlot.LeftHand), dips = act == BodyAct.Eat && !ItemCatalog.IsFish(thing.Def.Id) && ItemCatalog.ShellSlot(thing.Number) < 0 && !_hands.TwoHanded && !(right && left);
            Eat(act, !dips ? EatPose.Held : thing.Def.Id == "limes" ? EatPose.Lime : EatPose.Biscuit, transform.position);
            _eatThing = thing; _eatLeft = right; if (dips) return;
            for (int i = 0; i < _hands.Count; i++) if (ReferenceEquals(_hands.ItemAt(i), thing)) _eatLeft = _hands.SlotAt(i) == CarrySlot.LeftHand;
        }
        Vector3 EatsFrom => _eatThing != null ? _eatThing.transform.position + Vector3.up * 0.1f : _eatAt;
        bool EatsLeft => _eatThing != null ? _eatLeft : _hands.Holds(CarrySlot.RightHand);

        /// They stand still for it; walking off or anything else in earnest ends it. By then it's in the mouth or as good as.
        void TickEat(Vector2 stick, bool busy, float dt)
        {
            _eatRest -= dt; if (_eats == BodyAct.Move) { if (_eatRest < -0.3f) _eatThing = null; return; }
            _eatTime += dt;
            if (_eatTime < EatPose.Seconds && (_eatTime < EatPose.Taken || stick.sqrMagnitude < 0.09f) && !Controls.JumpDown && !busy && !Paddling && !Aiming) return;
            _eats = BodyAct.Move; _eatRest = 0.15f;
        }
    }
}
