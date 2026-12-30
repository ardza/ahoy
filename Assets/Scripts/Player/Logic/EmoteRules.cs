using UnityEngine;

namespace Ahoy
{
    /// <summary>One emote. What it is lives in its line of EmoteTable.All and nowhere else.</summary>
    public sealed class EmoteDef
    {
        /// Its number on the wire, 0 to 15. Its own for good: never change it, and never give it to another.
        public byte Number;
        /// The clip and its picture are both called emote_ and this.
        public string Id;
        /// What the wheel says.
        public string Name;
        /// The clip's length, at 30 frames a second.
        public int Frames;
        /// Goes round until something ends it. / And is kept in step by a clock both PCs share.
        public bool Loops, Dance;
        /// Both arms are in it, so not with anything held. Otherwise the right hand hangs and may hold something.
        public bool BothHands;
        /// Frames where the palms meet.
        public int[] Claps = System.Array.Empty<int>();
        /// How quickly it blends in: 15 is all but there in 0.15 s, 11 in 0.2.
        public float Blend = 15f;

        public const float Fps = 30f;
        public float Length => Frames / Fps;

        /// Where in the clip to be, this long after it began.
        public float At(float time) => Loops ? Mathf.Repeat(Mathf.Max(0f, time), Length) : Mathf.Clamp(time, 0f, Length);

        /// Do the palms meet after one moment and not later than the other? Seconds since it began.
        public bool ClapsBetween(float after, float until)
        {
            if (until <= after || until - after > 0.3f) return false; // a jump, not a step
            foreach (int f in Claps)
            {
                float at = f / Fps;
                if (Loops) at += Mathf.Max(0f, Mathf.Floor((until - at) / Length)) * Length; // the last time round
                if (at > after && at <= until) return true;
            }
            return false;
        }
    }

    public static class EmoteTable
    {
        /// Round the wheel, clockwise from the top. To take one out, delete its line (and its clip and picture); to add one, add a line
        /// with a number that has never been used. The wheel, the tap, the wire and the model all go by this.
        public static readonly EmoteDef[] All =
        {
            new EmoteDef { Number = 0, Id = "wave", Name = "Wave", Frames = 72 },
            new EmoteDef { Number = 1, Id = "jig", Name = "Dance", Frames = 360, Loops = true, Dance = true, BothHands = true, Blend = 11f },
            new EmoteDef { Number = 2, Id = "clap", Name = "Slow clap", Frames = 150, Loops = true, BothHands = true, Claps = new[] { 18, 78, 108 } },
            new EmoteDef { Number = 3, Id = "smooth", Name = "Smooth", Frames = 288, Loops = true, Dance = true, BothHands = true, Blend = 11f },
        };

        /// On the wire an emote is one of the acts from here to 63. The odd one out is the same again, begun afresh.
        public const int FirstAct = 32;
        public static byte ToAct(EmoteDef d, bool turn) => (byte)(FirstAct + d.Number * 2 + (turn ? 1 : 0));
        /// Null if it isn't an emote, or not one this copy knows.
        public static EmoteDef FromAct(byte act)
        {
            if (act >= FirstAct) foreach (var d in All) if (d.Number == (act - FirstAct) / 2) return d;
            return null;
        }
    }

    /// <summary>What the captain is about, as far as emotes are concerned.</summary>
    public struct EmoteState
    {
        /// On their own two feet with nothing else going on, and the player in charge.
        public bool Free;
        /// The stick is pushed. / A button for something else was pressed.
        public bool Walking, Acting;
        /// Something in the left hand, the right, or both arms round one thing.
        public bool Left, Right, Both;

        public bool Hands(EmoteDef d) => !Both && !Left && !(d.BothHands && Right);
    }

    /// <summary>
    /// Which emote is on and what becomes of it. Anything the player does ends it in the same frame: it only ever dresses up a
    /// captain who is standing about, and never makes them wait.
    /// </summary>
    public sealed class EmoteMind
    {
        /// A choice made on the move is kept this long for them to come to a stop.
        const float Patience = 0.7f;

        /// Null: none.
        public EmoteDef Now { get; private set; }
        /// Seconds since it began.
        public float Time { get; private set; }
        /// Flips with each beginning.
        public bool Turn { get; private set; }
        /// The palms met this frame.
        public bool Clapped { get; private set; }

        float _patience; EmoteDef _asked;

        /// Chosen from the wheel. If it is on already, it goes on.
        public void Ask(EmoteDef d) { if (d != null && d != Now) { _asked = d; _patience = Patience; } }

        public void End() { Now = null; Clapped = false; _patience = 0f; }

        public void Step(float dt, in EmoteState s)
        {
            Clapped = false;
            if (Now != null && (!s.Free || s.Walking || s.Acting || !s.Hands(Now))) Now = null;
            if (_patience > 0f)
            {
                _patience = s.Acting ? 0f : _patience - dt;
                if (_patience > 0f && s.Free && !s.Walking && s.Hands(_asked)) { Now = _asked; Time = 0f; Turn = !Turn; _patience = 0f; return; }
            }
            if (Now == null) return;
            float before = Time; Time += dt;
            Clapped = Now.ClapsBetween(before, Time);
            if (!Now.Loops && Time >= Now.Length) End();
        }
    }

    /// <summary>One button: a tap, or a hold that opens the wheel until it is let go.</summary>
    public sealed class EmotePress
    {
        const float Hold = 0.18f;
        public enum Out { None, Tap, LetGo }
        public bool Open { get; private set; }
        float _held; bool _down, _spent;

        public Out Tick(bool held, float dt)
        {
            if (!held)
            {
                var o = !_down || _spent ? Out.None : Open ? Out.LetGo : Out.Tap;
                _down = _spent = Open = false; _held = 0f;
                return o;
            }
            _down = true; _held += dt;
            Open = !_spent && _held >= Hold;
            return Out.None;
        }

        /// Away without choosing. Nothing more until the button has been let go.
        public void Cancel() { if (_down) _spent = true; Open = false; }
    }

    /// <summary>Which of a ring of things is pointed at. The first is at the top and the rest go round clockwise, however many there are.</summary>
    public sealed class WheelPick
    {
        /// Of the way out: a mouse and a stick have to go this far to mean something.
        const float Least = 0.35f, StickLeast = 0.55f, MouseReach = 110f;
        public int Chosen { get; private set; } = -1;
        /// Where it points, 1 at the rim.
        public Vector2 Pointer { get; private set; }

        public void Clear() { Chosen = -1; Pointer = Vector2.zero; }

        /// mouse: pixels moved this frame. stick: as it is now. Let go of the stick, and the last choice stands.
        public void Tick(int count, Vector2 mouse, Vector2 stick)
        {
            bool aimed = stick.magnitude >= StickLeast;
            if (aimed) Pointer = Vector2.ClampMagnitude(stick, 1f);
            else if (mouse != Vector2.zero) Pointer = Vector2.ClampMagnitude(Pointer + mouse / MouseReach, 1f);
            else return;
            if (count <= 0) { Chosen = -1; return; }
            if (Pointer.magnitude < Least) { if (!aimed) Chosen = -1; return; }
            float step = 360f / count, at = Mathf.Repeat(Mathf.Atan2(Pointer.x, Pointer.y) * Mathf.Rad2Deg, 360f);
            // Leaving a neighbour takes a little more than reaching it, so a thumb on the line between two doesn't flicker.
            if (Chosen >= 0 && Chosen < count && Mathf.Abs(Mathf.DeltaAngle(at, Chosen * step)) < step * 0.5f + Mathf.Min(6f, step * 0.12f)) return;
            Chosen = Mathf.RoundToInt(at / step) % count;
        }

        /// Where the middle of one of them sits, on a circle of one.
        public static Vector2 Place(int i, int count) { float a = i * 2f * Mathf.PI / Mathf.Max(1, count); return new Vector2(Mathf.Sin(a), Mathf.Cos(a)); }
    }
}
