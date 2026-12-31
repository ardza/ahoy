using System.Collections.Generic;
using UnityEngine;
using Ahoy.AtSea;

namespace Ahoy
{
    /// Hungry, hurt, lying there, getting up, helping the friend up, and a leak. What it does to them is the leg's to know: LegSea.Body.
    public sealed partial class Captain
    {
        static LegBody Flesh => LegSea.Current != null ? LegSea.Current.Body : null;
        /// They lie there, or aren't on their own feet yet.
        internal static bool Felled => Flesh != null && Flesh.Felled;
        /// What there is to use while they lie there: getting up by themselves, once they may.
        IInteractable FromBelow => Felled ? Flesh.MayWake ? Flesh.Self : null : _aid == Aid.Wet ? Flesh.Friend : _aid == Aid.Hands ? null : _reach.Focus;

        BodyPose _flesh; bool _wasFelled, _freshGrab, _bandaged; float _wake, _bodyAt, _low;

        /// First thing in a frame. From one moment to the next they are doing nothing else any more.
        void TickFelled()
        {
            bool f = Felled; if (f == _wasFelled) return; _wasFelled = f; _rescan = true; if (!f) { _holdSpent = true; return; }
            _pee = 0; _aid = Aid.None; _slaps = _wets = false; _aidWords = ""; _freshGrab = false; EndEmote(); CancelCargo(); CloseBook(); _reads = Paddling = _asks = Aiming = false; _use.Cancel(); if (_rod != RodState.Away) StowRod(); _eats = BodyAct.Move; _works = -1; _throwIn = -1f; StopHolding(); _reach.Clear();
            if (Net.Duo.Lift.On) Net.Duo.EndLift();
        }

        /// After everything else that Grab does. The press that was still held when they went down doesn't count.
        void TickWake(bool may, float dt)
        {
            if (!Felled) { _wake = 0f; return; } if (!Controls.GrabHeld) _freshGrab = true;
            if (!may || !_freshGrab || !Controls.GrabHeld || !Flesh.MayWake) { _wake = 0f; HoldProgress = 0f; return; }
            _wake += dt; HoldProgress = Mathf.Clamp01(_wake / BodyRules.HoldAlone); Controls.Rumble(0.05f + 0.12f * HoldProgress, 0f, 0.06f);
            if (_wake < BodyRules.HoldAlone) return; _wake = 0f; _freshGrab = false; HoldProgress = 0f; Flesh.WakeSelf();
        }

        enum Aid { None, Hands, Wet }
        Aid _aid; string _aidWords = ""; bool _slaps, _wets;

        /// Beside the friend who lies there. Which button they hold decides what is done about it; letting go stops it. True while they are at it.
        /// Pressed on the way there, or while they were thrown about, counts as well as soon as they are beside them: nobody has to press twice. The later press wins.
        bool TickRevive(bool may, bool spent)
        {
            var f = Flesh; _aidWords = ""; bool lies = f != null && Run.State == RunState.Sea && f.FriendLies; if (!lies || spent || !Controls.UseHeld) _slaps = false; if (!lies || !Controls.PeeHeld) _wets = false;
            if (lies && !spent && Controls.UseDown) { _slaps = true; _wets = false; } else if (lies && Controls.PeeDown) { _wets = true; _slaps = false; }
            bool beside = may && lies && _motor.Grounded && !Paddling && !Carrying && !Eating && !Striking && !Making && _rod == RodState.Away && f.Beside, wet = beside && BodyRules.CanPee(f.Mine.Water), hands = beside && !Threatened;
            var was = _aid; _aid = hands && _slaps ? Aid.Hands : wet && _wets ? Aid.Wet : Aid.None; if (_aid == Aid.None && was != Aid.None) HoldProgress = 0f;
            if (hands && _aid != Aid.Wet) _aidWords = LegBody.Carries() ? "Smelling salts" : "Slap awake"; if (_aid == Aid.None) return false;
            _use.Cancel(); LegSea.Current.Wakes(_aid == Aid.Wet); HoldProgress = f.Got; Controls.Rumble(0.12f, 0.04f, 0.06f); return true;
        }

        /// Beside the friend: where to stand for it, step by step as the two of them move. True while they are at it.
        bool TickHelp(ref Vector3 wish, ref Vector3 face)
        {
            var l = Net.Duo.Friend; if (Flesh == null || l == null || !Flesh.Helping(Net.Duo.Me, out _, out _, out float before)) { if (_helped) { _helped = false; PickUpHere(); } return false; }
            if (!_helped) { _helped = true; EndEmote(); if (_hands.TwoHanded) PutDown(); }
            var to = Flat(l.transform.position + l.transform.forward * before - transform.position); wish = to.magnitude < 0.02f ? Vector3.zero : Vector3.ClampMagnitude(to * 1.4f, 1f); face = -l.transform.forward; return true;
        }
        bool _helped;

        /// What of all this they are seen doing, before anything else.
        bool BodyWord(out BodyAct act)
        {
            act = BodyAct.Move; var f = Flesh; if (f == null) return false; if (f.Lying(Net.Duo.Me, out act, out _bodyAt)) return true; if (f.AtHelp(Net.Duo.Me, transform.position, out act, out _bodyAt)) return true;
            if (_pee == 0) return false; act = _pee == 1 ? BodyAct.Pee : BodyAct.PeeEnd; _bodyAt = _peeTime; return true;
        }

        // ------------------------------------------------------------ coming down hard

        void Landed()
        {
            var f = Flesh; if (f == null || _motor.Fell <= 0f || Run.State != RunState.Sea) return; var p = transform.position;
            bool sand = !_motor.OnRaft && !ShipProbe.OnRock(p) && (p.y - ShipMotion.SeaLevel < 1.4f || ShipProbe.CaveSand != null && ShipProbe.CaveSand(p) > 0.5f);
            var came = f.Hurt(BodyRules.Fall(_motor.Fell, sand, _motor.OnRaft ? 0f : _motor.WaterDepth), HurtBy.Fall); if (came < Blow.Stagger || came == Blow.Down) return;
            // Nothing falls out of the hands: it is the knees that give.
            _motor.Stumble(Flat(_motor.Velocity) * -0.3f, came == Blow.Limp ? 0.7f : 0.45f); Rig.AddShake(came == Blow.Limp ? 0.5f : 0.25f); if (came == Blow.Limp) Sfx.Bark("wren", "stumble");
        }

        // ------------------------------------------------------------ a leak

        int _pee; float _peeTime, _peeRuns, _peeHad; readonly List<ItemObject> _put = new List<ItemObject>(); PeeStream _stream;
        const float Starts = 0.53f, PeeEnds = 1.2f, Stops = 0.13f;

        /// True while they stand there.
        bool TickPee(bool press, Vector2 stick, ref Vector3 wish)
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f); bool can = press && Flesh != null && Run.State == RunState.Sea && _motor.Grounded && !_motor.Swimming && !_motor.Sliding && !_motor.Lifted && !Paddling && !Aiming && !Carrying && !Pulling && !Making && !Striking && !Eating && _rod == RodState.Away && _throwIn < 0f && _holding == null;
            if (_pee == 0)
            {
                if (!can || !Controls.PeeDown || stick.sqrMagnitude > 0.09f || !BodyRules.CanPee(Flesh.Mine.Water)) return false;
                _pee = 1; _peeTime = 0f; _peeHad = Flesh.Mine.Full; _peeRuns = BodyRules.Runs(_peeHad); EndEmote(); if (_hands.HandsBusy) PutDown(); wish = Vector3.zero; return true;
            }
            bool moves = stick.sqrMagnitude > 0.09f || Controls.JumpDown || !can; _peeTime += dt; wish = Vector3.zero;
            if (_pee == 1)
            {
                if (_peeTime < Starts + _peeRuns && !Controls.PeeDown && !moves) return true;
                float ran = Mathf.Clamp(_peeTime - Starts, 0f, _peeRuns); if (ran > 0f) Flesh?.Peed(_peeHad * ran / _peeRuns); _pee = ran > 0f ? 2 : 0; _peeTime = 0f;
            }
            if (_pee == 2 && !moves && _peeTime < PeeEnds) return true;
            _pee = 0; PickUpHere(); return false;
        }

        void PutDown()
        {
            _put.Clear(); for (int i = _hands.Count - 1; i >= 0; i--) if (_hands.SlotAt(i) != CarrySlot.Pocket) _put.Insert(0, _hands.ItemAt(i));
            foreach (var it in _put) _hands.Drop(it, Vector3.zero, _motor.OnRaft);
        }
        /// What was laid down for it, if it still lies there and the hands are free.
        void PickUpHere()
        {
            if (!Felled && !_motor.Stumbling && !_hands.HandsBusy) foreach (var it in _put) if (it != null && !it.Held && it.gameObject.activeInHierarchy && Net.Duo.Free(it) && Flat(it.transform.position - transform.position).sqrMagnitude < 4f) _hands.Take(it);
            _put.Clear();
        }

        // ------------------------------------------------------------ showing it

        /// After the body and everything else that moves its arms, and before what is carried is put in the hands.
        void ShowFlesh(float dt)
        {
            var f = Flesh; if (f == null) { _low = 0f; if (_stream != null) _stream.Off(); return; }
            _flesh ??= new BodyPose(_pivot, _body); _flesh.Tick(_showing, f.Now(Net.Duo.Me), !_hands.HandsBusy, dt); _low = Mathf.MoveTowards(_low, f.Lies || f.Felled && _showing.Act != BodyAct.PulledUp && _bodyAt < 2.5f ? 1f : 0f, dt * 1.1f);
            bool face = f.OnFace(Net.Duo.Me, out var at) && _showing.Act >= BodyAct.Pee, own = _pee == 1 && _peeTime > Starts || _pee == 2 && _peeTime < Stops;
            if (!face && !own) { _stream?.Off(); return; } _stream ??= new PeeStream(_pivot); _stream.Tick(face ? at : (Vector3?)null, dt); if (own && _stream.Lands && f.Wets(_stream.At, dt)) _stream.Hiss();
        }
        /// How far down the camera looks for them.
        Vector3 LooksFrom => transform.position + Vector3.up * Mathf.Lerp(1.5f, 0.7f, Mathf.SmoothStep(0f, 1f, _low));
    }
}
