using Ahoy.AtSea;
using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// What is heard of the fishing, and the splashes, read off what is shown: the same for this captain and for the friend. How a fish was
    /// lost is only known on the PC of whoever lost it; CaptainFish says it there, and here it is guessed for the friend.
    /// </summary>
    sealed class FishSound
    {
        /// The twitches of FishShow's float: so far apart, and lowest so long after each begins. And when the held fish slaps.
        const float Twitch = 0.55f, Lowest = 0.14f, Flap = 0.5f, FlapAgain = 1.1f;
        readonly int _who; readonly float _loud; FishShow.State _was;
        public FishSound(int who) { _who = who; _loud = who == 0 ? 1f : 0.7f; }

        /// Every frame, after FishShow. seen: false while they aren't here at all; then nothing has happened, they are only out of sight.
        internal void Tick(in FishShow.State s, FishShow show, Vector3 feet, bool seen)
        {
            var was = _was; _was = s; if (!seen) { _was = default; return; }
            bool line = s.Rod == Captain.RodState.Line, fight = line && s.Phase == FishPhase.Fight, turned = line && s.Phase != was.Phase;
            if (line && was.Rod == Captain.RodState.Flying) { Sfx.PlayAt(s.Afloat ? "float_land" : "drop", s.Float, (s.Afloat ? 0.8f : 0.45f) * _loud); if (s.Afloat) Fx.Splash(s.Float, 0.2f); }
            if (line && s.Phase == FishPhase.Nibble && !turned && Dips(s.Since) > Dips(was.Since)) Sfx.PlayAt("float_dip", s.Float, 0.8f * _loud);
            if (turned && s.Phase == FishPhase.Bite && was.Rod == Captain.RodState.Line) { Sfx.PlayAt("float_under", s.Float, _loud); Fx.Splash(s.Float, 0.35f); }
            if (s.Rod == Captain.RodState.Show)
            {
                if (was.Rod == Captain.RodState.Line) { Sfx.PlayAt("fish_out", s.Float, _loud); Fx.Splash(s.Float, 0.5f); }
                else if (was.Rod == s.Rod && (was.Time < Flap && s.Time >= Flap || was.Time < FlapAgain && s.Time >= FlapAgain)) Sfx.PlayAt("fish_flap", show.GripLeft, 0.8f * _loud);
            }
            if (_who != 0 && s.Rod == Captain.RodState.Away && was.Rod == Captain.RodState.Line && was.Phase >= FishPhase.Nibble && was.Phase <= FishPhase.Fight)
            {
                if (was.Phase == FishPhase.Fight && was.Danger > 0.5f && was.Tension > 0.5f) Sfx.PlayAt("line_snap", feet + Vector3.up, 0.9f * _loud); else Sfx.PlayAt("float_dip", was.Float, 0.8f * _loud);
            }
            if (line || s.Rod == Captain.RodState.Flying && s.Time >= FishShow.Lead) { var off = s.Float - feet; off.y = 0f; Audio.Rod.Tell(_who, show.Tip, s.Float, off.magnitude, fight ? s.Tension : 0f); }
        }

        static int Dips(float since) => Mathf.FloorToInt((since - Lowest) / Twitch);
    }
}
