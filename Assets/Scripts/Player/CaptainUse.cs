using UnityEngine;

namespace Ahoy
{
    /// Using what is carried: eating, drinking, the lantern and the spyglass.
    public sealed partial class Captain
    {
        readonly UsePress _use = new UsePress(); float _dark; bool _glassUp, _wasLooking;
        /// Seen through the glass now. The view changes over while the picture is dark.
        internal bool GlassUp => _glassUp;
        /// 0 clear .. 1 black: the moment between.
        internal float GlassDark => _dark;
        /// For the prompt: what a tap would do, or how to raise the glass if a tap would do nothing.
        internal string UseWords { get; private set; } = "";
        const float DarkSeconds = 0.09f;

        /// The spyglass, if there is one and a hand to hold it with.
        bool HasGlass()
        {
            if (_hands.TwoHanded || _hands.Holds(CarrySlot.RightHand) && _hands.Holds(CarrySlot.LeftHand)) return false;
            foreach (var d in _hands.Held) if (d.Id == "spyglass") return true;
            return false;
        }

        /// A lantern in the hands is burning.
        bool LampLit { get { for (int i = 0; i < _hands.Count; i++) { var it = _hands.ItemAt(i); if (it != null && ItemCatalog.Burns(it.Def.Id) && it.Lit) return true; } return false; } }

        bool Hooks { get { foreach (var d in _hands.Held) if (d == ItemCatalog.Hooks) return true; return false; } }

        /// The thing a tap would act on: the one Throw would let go of first, then the other hand, then the pockets, newest first.
        UseKind Wanted(out ItemObject thing, out ItemObject weapon)
        {
            weapon = null;
            var sea = AtSea.LegSea.Current; ref var s = ref sea.State;
            for (int pass = 0; pass < 2; pass++)
                for (int i = _hands.Count - 1; i >= 0; i--)
                {
                    bool inHand = _hands.SlotAt(i) != CarrySlot.Pocket; if (inHand != (pass == 0)) continue;
                    thing = _hands.ItemAt(i); if (thing == null) continue;
                    if (inHand && thing.Def.Id == "branch" && Fishing.Here && Hooks) return UseKind.Make;
                    if (inHand && thing.Def.Id == "docbag" && Flesh != null && Limps && !_bandaged) return UseKind.Bandage; if (!Limps) _bandaged = false;
                    if (AtSea.LegFire.CanEat(s, thing, inHand)) return UseKind.Eat;
                    if (inHand && Swing.With(thing.Def.Id, _motor.OnRaft)) { weapon = thing; return UseKind.None; }
                    var k = UseRules.Of(thing.Def.Id, inHand, s.Left(thing.Number, thing.Def.Id), thing.Lit, s.Food, s.Water); if (k != UseKind.None && (k != UseKind.Light || CanLight(thing))) return k;
                }
            // Nothing better to do with any of it: an oyster nobody has a blade for.
            for (int i = _hands.Count - 1; i >= 0; i--) if (_hands.SlotAt(i) != CarrySlot.Pocket && AtSea.LegFire.WontOpen(s, thing = _hands.ItemAt(i))) return UseKind.Try;
            thing = null; return UseKind.None;
        }

        /// True while they look through the spyglass: they stand still for it and do nothing else.
        bool TickUse(bool press, float dt, ref Vector3 wish)
        {
            // Something is coming at them: whatever else Use does waits, and it strikes at the press.
            bool feet = press && !Paddling && !_motor.Swimming && !_motor.OnNet && !_motor.Sliding && _throwIn < 0f && _holding == null && !Carrying; bool threat = feet && Threatened;
            if (_motor.Swimming) foreach (var i in ItemSpawner.Live) if (i != null && i.Lit && i.Def.Id == "torch" && _hands.Has(i)) { i.Lit = false; Sfx.PlayAt("sizzle", i.transform.position, 0.6f); }
            TickStrike(feet && (Swing.Here || Swing.Cuts != null && Using.Here), dt);
            if (threat) { _use.Cancel(); if (Controls.UseDown) { _eats = BodyAct.Move; Strike(BestToStrike(), true); } }
            bool here = Using.Here && !threat && press && !Paddling && !_motor.Swimming && !_motor.OnNet && !_motor.Sliding && _throwIn < 0f && _holding == null;
            LookAbout(here && _motor.Grounded && !Eating && !Striking && !_use.Looking, dt); bool work = !_reads && (_fits >= 0 || _undoes >= 0) || Making;
            bool glass = !work && here && _motor.Grounded && !Eating && !Striking && HasGlass();
            if (!here || _use.Looking && (Controls.JumpDown || Controls.GrabDown || Controls.DropDown || Controls.ThrowDown || Controls.AimHeld)) _use.Cancel();
            bool tap = here && _use.Tick(Controls.UseDown, Controls.UseHeld, glass, dt, work);
            if (work && TickMake(here, _use.Working, dt, ref wish)) { UseWords = MakeWords; _wasLooking = false; return true; }

            var kind = UseKind.None; ItemObject thing = null, weapon = null; if (here && !_use.Looking && !_reads) kind = Wanted(out thing, out weapon);
            UseWords = kind != UseKind.None ? UseRules.Words(kind) + (_fits >= 0 && kind != UseKind.Make ? ". " + MakeWords : "") : weapon != null && !work ? "Swing" : work ? MakeWords : _reads ? "Put the map away" : here && !_use.Looking && CanRead ? "Look at the map" + (glass ? ". Hold: spyglass" : "") : glass && !_use.Looking ? "Hold to look" : "";
            if (tap && kind != UseKind.None && !Eating && !Striking) Use(kind, thing);
            if (tap && weapon != null && !Eating) Strike(weapon, false);
            TickChart(here, tap && kind == UseKind.None && weapon == null, ref wish);

            if (_use.Looking != _wasLooking) { _wasLooking = _use.Looking; if (Run.State == RunState.Sea) Sfx.PlayAt(_wasLooking ? "glass_open" : "glass_shut", Eyeline, 0.6f); }
            // Dark, over to the other view, and clear again.
            if (_glassUp != _use.Looking) { _dark = Run.State == RunState.Sea ? Mathf.MoveTowards(_dark, 1f, dt / DarkSeconds) : 1f; if (_dark >= 1f) _glassUp = _use.Looking; }
            else _dark = Mathf.MoveTowards(_dark, 0f, dt / (DarkSeconds * 2f));
            if (!_use.Looking) return false;
            wish = Vector3.zero; _faceTime = 0.1f; EndEmote();
            return true;
        }

        void Use(UseKind kind, ItemObject thing)
        {
            if (kind == UseKind.Light || kind == UseKind.PutOut)
            {
                thing.Lit = kind == UseKind.Light; Sfx.PlayAt(thing.Lit ? "lantern_on" : "lantern_off", thing.transform.position, 0.7f); Controls.Rumble(0.05f, 0.25f, 0.06f);
                return;
            }
            // Whoever leads takes the two away and puts the pole in the hand.
            if (kind == UseKind.Make) { AtSea.LegSea.Current.Ask(AtSea.LegDeed.MakePole, thing.Number); Sfx.PlayAt("grab", thing.transform.position, 0.8f); Controls.Rumble(0.1f, 0.3f, 0.1f); return; }
            if (kind == UseKind.Bandage) { _bandaged = true; AtSea.LegSea.Current.Ask(AtSea.LegDeed.UseHeld, thing.Number); _body.Grab(); Sfx.PlayAt("craft_work", thing.transform.position, 0.6f); Controls.Rumble(0.1f, 0.2f, 0.1f); return; }
            // Nobody has to be asked: it stays as it is.
            if (kind == UseKind.Try) { EatHeld(BodyAct.Eat, thing); _eatKind = EatPose.Shut; Controls.Rumble(0.15f, 0.3f, 0.2f); return; }
            AtSea.LegSea.Current.Ask(AtSea.LegDeed.UseHeld, thing.Number);
            EatHeld(kind == UseKind.Eat ? BodyAct.Eat : BodyAct.Drink, thing);
        }
    }
}
