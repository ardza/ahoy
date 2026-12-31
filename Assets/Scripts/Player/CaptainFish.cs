using Ahoy.AtSea;
using UnityEngine;

namespace Ahoy
{
    /// Casting, waiting, striking and fighting, all of it on this PC. Whoever leads says which fish it is, and hands it over once it is landed.
    public sealed partial class Captain
    {
        internal enum RodState { Away, Draw, Flying, Line, Show }
        const float ShowSeconds = 2f, TooFar = 24f, WalkOff = 0.3f;
        readonly FishLine _line = new FishLine(); FishShow _fishShow; RodState _rod; string _fishWords = "";
        float _rodTime, _drawn, _flight, _walks, _swim, _shy; byte _cast; bool _out, _told, _afloat; Vector3 _float, _from, _fishWay; FishPhase _wasFishing;
        internal RodState Rod => _rod;
        internal FishLine Line => _line;
        /// A fish is on the line, and not yet landed.
        internal bool Fights => _rod == RodState.Line && _line.Phase == FishPhase.Fight;
        /// The pole, if it is in a hand.
        ItemObject Pole() { for (int i = 0; i < _hands.Count; i++) { var it = _hands.ItemAt(i); if (it != null && it.Def.Id == "pole" && _hands.SlotAt(i) != CarrySlot.Pocket) return it; } return null; }
        /// Where the float is, or the fish once it is on.
        internal Vector3 Float => _float;

        static float Surface(Vector3 at, float depth) => depth <= 0f ? ShipMotion.SeaLevel - depth : LegSea.Current.SeaAt(at);

        /// Something to cast into, the way they look.
        bool WaterAhead()
        {
            var way = Rig.Heading * Vector3.forward;
            for (float d = FishRules.ShortCast; d <= FishRules.LongCast; d += 2.5f) if (FishRules.Fishable(LegAngling.Depth(transform.position + way * d, out _))) return true;
            return false;
        }

        /// True while the pole is out: nothing else is done with the hands.
        bool TickFish(bool press, Vector2 stick, float dt, ref Vector3 wish)
        {
            _fishWords = "";
            _pole = Fishing.Here ? Pole() : null;
            bool may = press && Fishing.Here && !Paddling && !_motor.Swimming && !_motor.OnNet && !_motor.Sliding && !_motor.Lifted && _motor.AirTime < 0.2f && _throwIn < 0f && _holding == null && !Carrying && !Pulling && !Eating && !Striking && !Threatened && (_pole != null || Fishing.Bare && (_hands.Active == null || _rod == RodState.Show));
            if (!may) { StowRod(); return false; }
            _rodTime += dt;
            if (_rod == RodState.Away)
            {
                // The pole in the one hand, and something of use taken up after it in the other: that is what Use is for.
                if (Wanted(out _, out var arm) != UseKind.None && _hands.Active != _pole || arm != null || _fits >= 0 || !WaterAhead()) return false; // and what the other hand holds may mend or make something
                _fishWords = "Hold to cast"; if (!Controls.UseDown) return false;
                EndEmote(); _drawn = 0f; To(RodState.Draw);
            }
            // Doing anything else is letting it go.
            if (Controls.JumpDown || Controls.DropDown) { StowRod(); return false; }
            bool fight = _rod == RodState.Line && (_line.Phase == FishPhase.Fight || _line.Phase == FishPhase.Bite);
            _walks = !fight && _rod == RodState.Line && stick.sqrMagnitude > 0.36f ? _walks + dt : 0f; if (_walks > WalkOff) { StowRod(); return false; }

            EndEmote(); var ahead = Rig.Heading * Vector3.forward;
            switch (_rod)
            {
                case RodState.Draw:
                    wish *= _fishShow != null && _fishShow.ByClip ? 0f : 0.35f; _fishWay = ahead; _fishWords = "Let go to cast"; _drawn += dt; if (Controls.UseHeld) return true;
                    Cast(ahead); return true;
                case RodState.Flying:
                    wish = Vector3.zero; if (_rodTime < _flight) return true;
                    Alight(); return true;
                case RodState.Line:
                    wish = Vector3.zero; Fish(Mathf.Clamp(stick.x, -1f, 1f), dt); return true;
                default:
                    wish = Vector3.zero; if (_rodTime < ShowSeconds) return true;
                    Sfx.PlayAt("grab", transform.position + Vector3.up, 0.6f); StowRod(); return true;
            }
        }

        void To(RodState s) { _rod = s; _rodTime = 0f; }
        /// The cast is over, one way or the other: whoever leads is told once.
        void Reeled(bool landed) { if (!_out) return; _out = false; var a = LegSea.Current?.Angling; if (a == null) return; if (landed) a.Landed(_cast); else a.In(_cast); }
        void StowRod() { Reeled(false); _rod = RodState.Away; _rodTime = _walks = 0f; _wasFishing = FishPhase.None; }

        void Cast(Vector3 way)
        {
            float far = FishRules.Cast(_drawn); _from = transform.position + Vector3.up * 1.6f + way * 1.2f; _float = transform.position + way * far; _float.y = Surface(_float, LegAngling.Depth(_float, out _));
            _flight = FishShow.Lead + 0.35f + far * 0.055f; _fishWay = way; Sfx.PlayAt("throw", _from, 0.5f); Controls.Rumble(0.1f, 0.35f, 0.1f); To(RodState.Flying);
        }

        void Alight()
        {
            var sea = LegSea.Current; float depth = LegAngling.Depth(_float, out _); _afloat = depth > 0f;
            // Nothing comes until it is known what: on the other PC that takes a moment, and a fish never bites that soon.
            _line.Begin(FishKind.None, 1f, 1u); _swim = _shy = 0f; _cast = sea.Angling.Out(_float); _out = true; _told = false; Ask(); _wasFishing = FishPhase.Waiting;
            To(RodState.Line);
        }

        void Ask() { if (_told || !LegSea.Current.Angling.Told(_cast, out var f)) return; _told = true; _line.Begin(f.Kind, Flat(_float - transform.position).magnitude, f.Seed); }

        void Fish(float lean, float dt)
        {
            Ask(); if (_told && OnRaft) { _float = _line.Trail(transform.position, _float); var way = Flat(_float - transform.position); if (_line.Phase != FishPhase.Fight && way.sqrMagnitude > 0.25f) _fishWay = way.normalized; }
            _line.Tick(Controls.UseDown, Controls.UseHeld, lean, dt); var p = _line.Phase;
            if (p != _wasFishing) { _wasFishing = p; Turned(p); if (_rod != RodState.Line) return; }

            var out_ = Flat(_float - transform.position); if (p == FishPhase.Fight)
            {
                // It pulls to one side as it runs, and comes round in front again as it tires.
                _swim = Mathf.Lerp(_swim, _line.Running ? _line.Side * 32f : 0f, 1f - Mathf.Exp(-1.6f * dt)); var at = transform.position + Quaternion.AngleAxis(_swim, Vector3.up) * _fishWay * _line.Out;
                float deep = LegAngling.Depth(at, out _); _shy = Mathf.MoveTowards(_shy, deep < 0.25f ? 0.5f : 0f, dt); /* it keeps off the shallows, but it swims there */ _float = Vector3.Lerp(at, transform.position + _fishWay * _line.Out, _shy); _afloat = true;
                float bad = _line.Danger; Controls.Rumble(0.08f + 0.6f * bad, _line.Running ? 0.25f : Controls.UseHeld ? 0.12f : 0f, 0.05f);
            }
            else if (out_.magnitude > TooFar) { StowRod(); return; }
            _float.y = _afloat ? LegSea.Current.SeaAt(_float) : _float.y;
            if (p == FishPhase.Nibble && Mathf.Repeat(_line.Time, 0.55f) < dt) Controls.Rumble(0f, 0.14f, 0.05f);
            _fishWords = p == FishPhase.Fight ? "Hold to pull" : p == FishPhase.Bite ? "Strike" : "Wind in";
        }

        void Turned(FishPhase p)
        {
            if (p == FishPhase.Bite) Controls.Rumble(0.5f, 0.5f, 0.18f);
            else if (p == FishPhase.Fight) { Controls.Rumble(0.4f, 0.6f, 0.15f); Rig.AddShake(0.08f); }
            else if (p == FishPhase.Landed) { Controls.Rumble(0.3f, 0.6f, 0.2f); To(RodState.Show); Reeled(true); }
            else if (p == FishPhase.Lost)
            {
                if (_line.Why == FishLost.Tight) { Sfx.PlayAt("line_snap", transform.position + Vector3.up, 0.9f); Controls.Rumble(0.6f, 0.2f, 0.12f); } else if (_line.Why != FishLost.WoundIn) Sfx.PlayAt("float_dip", _float, 0.8f);
                StowRod();
            }
        }

        /// After the body has moved, every frame.
        void ShowFish(float dt)
        {
            if (!Fishing.Enabled && _fishShow == null) return;
            _fishShow ??= new FishShow(_pivot, _body, _paddle.RestCarry); var s = new FishShow.State { Rod = _rod, Time = _rodTime, Drawn = Mathf.Clamp01(_drawn / FishRules.DrawSeconds), Float = _float, Afloat = _afloat, Phase = _line.Phase, Since = _line.Time, Kind = _line.Kind, Looked = _line.Looked, Side = _line.Side, Running = _line.Running, Tension = _line.Tension, Danger = _line.Danger, Pulls = Controls.UseHeld };
            if (_rod == RodState.Flying) { if (_rodTime < FishShow.Lead) _from = _fishShow.Tip; // it hangs from the tip until the pole has come forward
                float k = Mathf.Clamp01((_rodTime - FishShow.Lead) / (_flight - FishShow.Lead)); s.Float = Vector3.Lerp(_from, _float, k) + Vector3.up * (4f * k * (1f - k) * (0.4f + 0.09f * Flat(_float - _from).magnitude)); }
            _fishShow.Tick(s, dt); _floatSeen = s.Float; _fishSound.Tick(s, _fishShow, transform.position, true);
            // What is drawn by FishShow isn't drawn again in the hand.
            for (int i = 0; i < _hands.Count; i++) FishShow.Veil(_hands.ItemAt(i), _rod);
            if (_veiled != null && !_hands.Has(_veiled)) FishShow.Veil(_veiled, RodState.Away); _veiled = _rod != RodState.Away ? _pole : null;
        }
        readonly FishSound _fishSound = new FishSound(0); ItemObject _pole, _veiled; Vector3 _floatSeen;

        /// For the friend's PC.
        void TellFish(ref Net.FishSight f)
        {
            if (_rod == RodState.Away) return;
            f = new Net.FishSight { Rod = (byte)_rod, Phase = (byte)_line.Phase, Kind = (byte)_line.Kind, Afloat = _afloat, Looked = _line.Looked, Running = _line.Running, Left = _line.Side < 0, Pulls = Controls.UseHeld, Tension = _rod == RodState.Draw ? Mathf.Clamp01(_drawn / FishRules.DrawSeconds) : _line.Tension, Danger = _line.Danger, Float = _floatSeen };
        }
    }
}
