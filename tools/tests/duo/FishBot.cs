// A captain who fishes from wherever they stand: casts out to sea, strikes, plays the fish and has it. The bite and the fight are the game's own; what the hands and the buttons do is cut down.
using Ahoy.AtSea;
using Ahoy.Net;
using UnityEngine;
namespace Ahoy
{
    public sealed partial class Captain
    {
        internal enum RodState { Away, Draw, Flying, Line, Show }
        RodState _rod; readonly FishLine _line = new FishLine(); Vector3 _float; float _rodTime; byte _cast; bool _told; internal FishWord Bit; internal int Cast_, Landed_, Lost_; internal string Plays = ""; float _sinceCast; // told as in the air for a moment, as the game does
        internal bool Fights => _rod == RodState.Line && _line.Phase == FishPhase.Fight; internal Vector3 Float => _float;
        internal string Fishy => $"{_rod} {_line.Phase} {_line.Kind} {_cast}";
        void TellRod(ref FishSight f) { if (_rod != RodState.Away) f = new FishSight { Rod = (byte)(_rod == RodState.Line && _sinceCast < 0.6f ? RodState.Flying : _rod), Phase = (byte)_line.Phase, Kind = (byte)_line.Kind, Afloat = true, Looked = _line.Looked, Running = _line.Running, Left = _line.Side < 0, Tension = _line.Tension, Danger = _line.Danger, Off = _float - transform.position }; }
        /// Metres out to sea from the island. how: "land", "lose" or "hold".
        internal void CastOut(float far, string how)
        {
            var g = LegSea.Current; var way = transform.position - g.Island.transform.position; way.y = 0f; way = way.sqrMagnitude < 1f ? Vector3.forward : way.normalized; _float = transform.position + way * far; _float.y = g.SeaAt(_float);
            _cast = g.Angling.Out(_float); _told = false; Bit = default; Cast_++; Plays = how; _line.Begin(FishKind.None, 1f, 1u); _rod = RodState.Line; _rodTime = 0f; _sinceCast = 0f;
        }
        internal void WindIn() { if (_rod != RodState.Line) { _rod = RodState.Away; return; } _rod = RodState.Away; LegSea.Current.Angling.In(_cast); }
        void Angle(float dt)
        {
            if (_rod == RodState.Away) return; var g = LegSea.Current; if (g == null) { _rod = RodState.Away; return; } _rodTime += dt; _sinceCast += dt;
            if (_rod == RodState.Show) { if (_rodTime > 2f) _rod = RodState.Away; return; }
            if (!_told && g.Angling.Told(_cast, out var f)) { _told = true; Bit = f; _line.Begin(f.Kind, Vector2.Distance(new Vector2(_float.x, _float.z), new Vector2(transform.position.x, transform.position.z)), f.Seed); }
            if (_told) _float = _line.Trail(transform.position, _float); var d = _float - transform.position; d.y = 0f; if (d.magnitude > 24f && !Fights) { Lost_++; WindIn(); return; } // as the game does: she drifts away from it
            if (Fights) _float = transform.position + d.normalized * _line.Out;
            bool bite = _line.Phase == FishPhase.Bite && _line.Time > 0.2f, fight = _line.Phase == FishPhase.Fight; if (Plays == "lose") bite = false;
            _line.Tick(bite, fight && !_line.Running, fight && _line.Running ? -_line.Side : 0f, Plays == "hold" && fight ? 0f : dt);
            if (_line.Phase == FishPhase.Landed) { Landed_++; g.Angling.Landed(_cast); _rod = RodState.Show; _rodTime = 0f; } else if (_line.Phase == FishPhase.Lost) { Lost_++; WindIn(); }
        }
    }
}
