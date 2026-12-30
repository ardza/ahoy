using System.Collections.Generic;
using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// One of the crew, thinking: when they may come, how they get to the raft and what happens to them on the way. It has no
    /// body and touches no scene, so one PC can run it and any number can show the result. Tick it once a frame, then read Now.
    /// They are moved along planned routes and never pushed by anything, so they can't be shoved into a wall or lost.
    /// </summary>
    public abstract class CrewMind
    {
        public readonly string Id;
        protected readonly CrewPlaces Places;
        public CrewState Now;
        /// Not on the ship at all this run.
        public bool Away;

        /// On the deck beside the gap in the port rail.
        static readonly Vector3 Gangway = new Vector3(-3.55f, 0f, 0.9f);
        /// The foot and the head of the store's stairs, and the way out of the cabin.
        static readonly Vector3 StairFoot = new Vector3(-2.1f, ShipLayout.HoldFloorY, -4.42f), StairHead = new Vector3(-2.1f, 0f, -7.98f),
            BehindDoor = new Vector3(0.6f, 0f, -9.75f), Doorway = new Vector3(0.2f, 0f, -9.1f), PastDoor = new Vector3(0f, 0f, -8.6f);
        protected const float Girth = 0.28f;
        const float SwimIn = 1.25f, SwimOut = 1.05f, Afloat = 0.95f;
        /// The furthest they will jump; past that they go in and swim.
        const float LeapReach = 3.3f;
        /// Alone behind a jammed door, it takes this long to shoulder it open.
        public const float DoorSeconds = 7f;
        const float DownSeconds = 1.2f, StandSeconds = 2.5f;

        readonly List<Vector3> _path = new List<Vector3>();
        int _leg;
        bool _byMast, _strayed, _swimming, _overboard, _atDoor;
        float _along, _sure, _airless, _jumpTime, _setOff;
        protected Vector3 From, To;

        protected CrewMind(string id, CrewPlaces places) { Id = id; Places = places; }

        protected abstract float RunSpeed { get; }
        /// Pip bobs along on the deck instead: he can't swim, and he jumps for the raft from wherever he is.
        protected virtual float SwimSpeed => 0f;
        bool Swims => SwimSpeed > 0f;

        public bool Aboard => Now.Phase == CrewPhase.Seated;
        /// On the way and needing nothing more from anyone.
        public virtual bool Coming => Now.Phase == CrewPhase.Turning || Now.Phase == CrewPhase.Running || Now.Phase == CrewPhase.Waiting || Now.Phase == CrewPhase.Down
                                      || Now.Phase == CrewPhase.Swimming || Now.Phase == CrewPhase.Jumping;
        /// On their feet where a barrel could meet them.
        public bool Afoot => Now.Phase == CrewPhase.Running || Now.Phase == CrewPhase.Waiting || Now.Phase == CrewPhase.Down;
        /// Has put a shoulder to the jammed door for long enough.
        public bool ForcesDoor => Now.Phase == CrewPhase.Waiting && _atDoor && Now.Time > DoorSeconds;
        /// The loose thing that knocked them down this frame, or -1.
        public int Struck { get; private set; } = -1;

        /// Would setting off work if asked now? This is also whether they have a prompt.
        public abstract bool CanCome { get; }
        public abstract void Reset();
        /// Back to the start of a run, if they are in it.
        public void Restart() { Reset(); if (Away) Lose(); }
        protected abstract void Think(CrewWorld w, float dt);

        public void Tick(CrewWorld w, float dt)
        {
            Struck = -1;
            Now.Time += dt;
            var was = Now.At;
            Think(w, dt);
            Now.Speed = Now.Phase == CrewPhase.Seated || dt <= 0f ? 0f : (Now.At - was).magnitude / dt;
        }

        /// Someone else does the thinking, on another PC: be as they say, and answer questions as if it had been thought here.
        public void Follow(in CrewState s, float dt)
        {
            var was = Now; Struck = -1;
            Now = s;
            Now.Time = s.Phase == was.Phase ? was.Time + dt : 0f;
            Now.Speed = s.Phase == CrewPhase.Seated || dt <= 0f ? 0f : (s.At - was.At).magnitude / dt;
            Places.Put(Id, s.Seat);
            Told();
        }
        /// Now has just been set from outside.
        protected virtual void Told() { }

        protected void Begin(CrewPhase phase, Vector3 at, float yaw)
        {
            Now = new CrewState { Phase = phase, At = at, Yaw = yaw, Seat = -1 };
            _path.Clear();
            _leg = 0; Struck = -1;
            _byMast = _strayed = _swimming = _overboard = _atDoor = false;
            _along = _sure = _airless = _jumpTime = _setOff = 0f;
        }

        protected void Go(CrewPhase phase) { Now.Phase = phase; Now.Time = 0f; }

        /// Holds a place on the raft from now on. False if there is none.
        protected bool TakePlace()
        {
            if (!Places.Claim(Id, out int place)) return false;
            Now.Seat = (sbyte)place;
            return true;
        }

        /// Straight to a place on the raft, for a run that begins out at sea.
        internal bool PutAboard(CrewWorld w)
        {
            if (Away || Now.Seat < 0 && !TakePlace()) return false;
            Now.At = w.Seats[Now.Seat]; Go(CrewPhase.Seated); return true;
        }

        /// Gone for good this run. If they had a place, someone else can have it.
        public void Lose()
        {
            Places.Free(Id);
            Now.Seat = -1;
            Go(CrewPhase.Gone);
        }

        /// The end, unseen: straight to the raft if they were on the way to it.
        public void Arrive(CrewWorld w)
        {
            if (!Coming || Now.Seat < 0) return;
            Now.At = w.Seats[Now.Seat];
            Go(CrewPhase.Seated);
        }

        // ------------------------------------------------------------------ on the way

        protected void SetOff(CrewWorld w) { _setOff = 0f; Plan(w); Go(CrewPhase.Running); }

        /// The phases every one of them shares. False if this isn't one of those.
        protected bool Travel(CrewWorld w, float dt)
        {
            switch (Now.Phase)
            {
                case CrewPhase.Running: case CrewPhase.Waiting: case CrewPhase.Swimming: Follow(w, dt); return true;
                case CrewPhase.Down:
                    Slide(w, dt);
                    if (Now.Time > DownSeconds) { _sure = StandSeconds; Plan(w); Go(CrewPhase.Running); }
                    return true;
                case CrewPhase.Jumping: Jump(w, dt); return true;
                case CrewPhase.Seated: if (Now.Seat >= 0) Now.At = w.Seats[Now.Seat]; return true;
                case CrewPhase.Gone: return true;
                default: return false;
            }
        }

        void Plan(CrewWorld w)
        {
            _leg = 0; _path.Clear();
            _strayed = false;
            var p = Now.At;
            if (p.y < -0.3f && ShipLayout.Below(p.x, p.z, 0.3f))
            {
                if (p.z > ShipLayout.AftStairsBottom.z - 0.05f) _path.Add(StairFoot);
                _path.Add(p = StairHead);
            }
            else if (ShipSolids.InCabin(p) || p.y < 1f && p.z < ShipLayout.DeckAft)
            {
                if (p.z < BehindDoor.z - 0.05f) _path.Add(BehindDoor);
                if (p.z < Doorway.z - 0.05f) _path.Add(Doorway);
                _path.Add(p = PastDoor);
            }
            _byMast = w.MastDown;
            if (!_byMast) { _path.AddRange(DeckPlan.Route(p, Gangway)); return; }
            // Onto the bank of the mast at the nearest good spot, then along it to the tip.
            FallenMast.Locate(p.x, p.z, w.Lift, out float s, out float side);
            _along = Mathf.Clamp(s, 1f, 3f);
            if (_path.Count == 0 && Mathf.Abs(side) < FallenMast.DeckHalf && s > 0f) return;
            _path.AddRange(DeckPlan.Route(p, FallenMast.PointAt(_along, w.Lift)));
        }

        void Follow(CrewWorld w, float dt)
        {
            _setOff += dt; _sure -= dt;
            if (_overboard) { SwimToRaft(w, dt); return; }
            if (!_byMast && w.MastDown)
            {
                if (Swims && Now.At.y > -0.4f && UnderMast(Now.At, 1.45f)) { KnockAside(); return; }
                Plan(w);
            }
            if (Swims && Meet(w)) return;

            float speed = Pace(Now.At), step = speed * dt;
            var way = Vector3.zero;
            for (int guard = 0; step > 1e-5f && _leg < _path.Count && guard < 8; guard++)
            {
                var p = Now.At;
                var to = Flat(_path[_leg] - p);
                float d = to.magnitude;
                if (Swims && Barred(w, p, to)) { Wait(w, to, dt); return; }
                if (d < 0.02f) { _leg++; continue; }
                way = to / d;
                bool bent = Swims && p.y > -0.3f && Avoid(w, p, ref way);
                if (bent) _strayed = true;
                else if (_strayed)
                {
                    // Past it. The next corner may no longer be in a straight line from here.
                    _strayed = false;
                    if (!DeckPlan.ClearLine(p, _path[_leg], 0.28f)) { Plan(w); continue; }
                }
                float now = Mathf.Min(step, bent ? 0.1f : d);
                Now.At = Feet(w, p + way * now, dt);
                step -= now;
                if (!bent && now >= d - 1e-4f) _leg++;
            }
            if (Now.Phase == CrewPhase.Waiting) Go(CrewPhase.Running);
            _atDoor = false;
            if (_leg >= _path.Count && step > 1e-5f)
            {
                if (!_byMast) { Leave(w); return; }
                float last = FallenMast.Length - 0.25f;
                _along = Mathf.Min(last, _along + step);
                var on = FallenMast.PointAt(_along, w.Lift) + Vector3.up * FallenMast.Radius;
                Floor = on.y;
                if (Swims) on.y = Mathf.Max(on.y, Surface(on) - Afloat);
                // Eases onto the middle line rather than snapping to it.
                Now.At = Toward(Now.At, on, step * 1.8f);
                way = FallenMast.Along;
                if (_along >= last && (Now.At - on).magnitude < 0.4f) { Leave(w); return; }
            }
            Face(way, 12f, dt);
            if (Swims) Float();
            if (Drowned(dt)) { Lose(); return; }
            if (!Swims && _setOff > 14f || _setOff > 40f) Launch(w); // whatever went wrong, they get there
        }

        /// How fast the going is here: slower in deep water and on the stairs.
        float Pace(Vector3 p)
        {
            if (!Swims) return RunSpeed;
            if (_swimming) return SwimSpeed;
            float v = RunSpeed * Mathf.Lerp(1f, 0.55f, Mathf.InverseLerp(0.35f, 1.15f, Surface(p) - p.y));
            return p.y < -0.05f && p.z < ShipLayout.AftStairsBottom.z && p.z > ShipLayout.AftStairsTop.z ? v * 0.7f : v;
        }

        void Float()
        {
            float deep = Surface(Now.At) - Floor;
            _swimming = deep > (_swimming ? SwimOut : SwimIn);
            if (_swimming != (Now.Phase == CrewPhase.Swimming)) Go(_swimming ? CrewPhase.Swimming : CrewPhase.Running);
        }

        /// Under a roof with no air left for three seconds.
        bool Drowned(float dt)
        {
            _airless = Surface(Now.At) > Mathf.Max(Roof(Now.At), Now.At.y > -0.3f ? Ceiling : -9f) - 0.1f ? _airless + dt : 0f;
            return _airless > 3f;
        }

        const float Ceiling = ShipLayout.QuarterdeckY - ShipSolids.WallThick;

        /// What is over their heads on the way: the deck, the lintel of the cabin door, the cabin's ceiling or the sky.
        static float Roof(Vector3 p)
        {
            if (p.y < -0.3f) return p.z > ShipLayout.AftHatch.yMax - 0.35f ? -ShipSolids.DeckThick : 99f;
            if (p.z > -10f && p.z < -8.65f) return ShipLayout.DoorHeight;
            return p.z < ShipLayout.DeckAft ? Ceiling : 99f;
        }

        // ------------------------------------------------------------------ what is in the way

        /// A jammed door ahead, or a mast about to land there.
        bool Barred(CrewWorld w, Vector3 p, Vector3 to)
        {
            if (w.DoorShut && p.z < Doorway.z && _path[_leg].z > BehindDoor.z + 0.01f && p.y > -0.5f) { _atDoor = true; return true; }
            if (!w.MastFalling || p.y < -0.4f || UnderMast(p, 1.7f)) return false;
            var q = p + to.normalized * Mathf.Min(0.5f, to.magnitude);
            return UnderMast(q, 1.7f);
        }

        void Wait(CrewWorld w, Vector3 way, float dt)
        {
            if (Now.Phase != CrewPhase.Waiting) Go(CrewPhase.Waiting);
            Face(way, 8f, dt);
            Now.At = Feet(w, Now.At, dt);
            if (Drowned(dt)) Lose();
        }

        static bool UnderMast(Vector3 p, float half)
        {
            FallenMast.Locate(p.x, p.z, 0f, out float s, out float side);
            return s > -0.6f && s < FallenMast.Length && Mathf.Abs(side) < half;
        }

        /// The mast has landed on them: bowled over, clear of it on the side they were.
        void KnockAside()
        {
            FallenMast.Locate(Now.At.x, Now.At.z, 0f, out float s, out float side);
            var a = FallenMast.Along;
            float push = (side < 0f ? -1.6f : 1.6f) - side;
            From = Now.At;
            To = DeckPlan.Nudge(new Vector3(From.x + a.z * push, 0f, From.z - a.x * push), 0.34f);
            Go(CrewPhase.Down);
        }

        /// A rolling barrel sits them down. Not twice running, or it could pin them.
        bool Meet(CrewWorld w)
        {
            var p = Now.At;
            if (_sure > 0f || _swimming || p.y < -0.4f || p.y > 0.75f) return false;
            for (int i = 0; i < w.RollerCount; i++)
            {
                var b = w.Rollers[i];
                float dx = p.x - b.At.x, dz = p.z - b.At.y, d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d > b.Radius + 0.38f || d < 1e-3f || (b.Speed.x * dx + b.Speed.y * dz) / d < 1.8f) continue;
                Struck = i;
                From = To = p;
                Go(CrewPhase.Down);
                return true;
            }
            return false;
        }

        void Slide(CrewWorld w, float dt)
        {
            var flat = Flat(To - From);
            if (flat.sqrMagnitude < 1e-4f) { Now.At = Feet(w, Now.At, dt); return; }
            float k = Mathf.Clamp01(Now.Time / 0.4f);
            var p = Vector3.Lerp(From, To, k);
            Now.At = new Vector3(p.x, Mathf.Max(0f, Surface(p) - Afloat) + 0.35f * Mathf.Sin(Mathf.PI * k), p.z);
        }

        /// Bends the way round loose barrels and crates, if there is room. True if it did.
        bool Avoid(CrewWorld w, Vector3 p, ref Vector3 way)
        {
            for (int i = 0; i < w.RollerCount; i++)
            {
                var b = w.Rollers[i];
                float rx = b.At.x - p.x, rz = b.At.y - p.z, ahead = rx * way.x + rz * way.z, need = b.Radius + 0.42f;
                if (ahead < -0.2f || ahead > 1.6f) continue;
                // Where it will be by then, more or less.
                float soon = Mathf.Clamp(ahead / RunSpeed, 0f, 0.4f);
                rx += b.Speed.x * soon; rz += b.Speed.y * soon;
                float side = rx * way.z - rz * way.x; // positive: it lies to the right
                if (Mathf.Abs(side) > need) continue;
                float turn = (need - Mathf.Abs(side)) / need * 1.5f;
                if (Bend(p, ref way, side > 0f ? -turn : turn) || Bend(p, ref way, side > 0f ? turn : -turn)) return true;
            }
            return false;
        }

        static bool Bend(Vector3 p, ref Vector3 way, float turn)
        {
            var bent = new Vector3(way.x + way.z * turn, 0f, way.z - way.x * turn).normalized;
            if (!DeckPlan.Free(p.x + bent.x * 0.4f, p.z + bent.z * 0.4f, 0.3f) || !DeckPlan.Free(p.x + bent.x * 0.1f, p.z + bent.z * 0.1f, 0.3f)) return false;
            way = bent;
            return true;
        }

        // ------------------------------------------------------------------ off the ship

        void Leave(CrewWorld w)
        {
            if (!Swims || w.Gap(Now.At) <= LeapReach) { Launch(w); return; }
            // Too far: over the side, and swim for it.
            var way = Flat(w.Raft - Now.At).normalized;
            From = Now.At;
            To = From + way * 2.6f;
            _overboard = true;
            _jumpTime = 0.6f + 0.13f * Mathf.Max(0f, From.y - Surface(To) + Afloat);
            Go(CrewPhase.Jumping);
        }

        void Launch(CrewWorld w)
        {
            _overboard = false;
            From = Now.At;
            _jumpTime = 0.5f + Flat(w.Seats[Now.Seat] - From).magnitude * 0.075f;
            Go(CrewPhase.Jumping);
        }

        void Jump(CrewWorld w, float dt)
        {
            float k = Mathf.Clamp01(Now.Time / _jumpTime);
            var to = w.Seats[Mathf.Max(0, (int)Now.Seat)];
            if (_overboard) { to = To; to.y = Surface(To) - Afloat; }
            Now.At = Vector3.Lerp(From, to, k) + ShipMotion.WorldUp * ((0.9f + _jumpTime) * (_overboard ? 1.6f : 4f) * k * (1f - k));
            Face(to - From, 10f, dt);
            if (k < 1f) return;
            if (_overboard) { _swimming = true; Go(CrewPhase.Swimming); }
            else { Now.At = to; Go(CrewPhase.Seated); }
        }

        void SwimToRaft(CrewWorld w, float dt)
        {
            var p = Now.At;
            if (w.Gap(p) < 0.6f) { Launch(w); return; }
            var way = Flat(w.Raft - p).normalized;
            p += way * (SwimSpeed * dt);
            float y = Surface(p) - Afloat;
            if (w.MastDown) y = Mathf.Max(y, FallenMast.TopAt(p.x, p.z, w.Lift)); // over the mast, if it lies between
            Now.At = new Vector3(p.x, Rise(Now.At.y, y, dt), p.z);
            Face(way, 8f, dt);
            if (_setOff > 40f) Launch(w);
        }

        // ------------------------------------------------------------------ footing

        /// The boards under them, whatever the water is doing.
        protected float Floor { get; private set; }

        /// Feet on the highest thing under this spot, or afloat above it.
        protected Vector3 Feet(CrewWorld w, Vector3 p, float dt)
        {
            float mast = w.MastDown && p.y > -0.5f ? FallenMast.TopAt(p.x, p.z, w.Lift) : float.NegativeInfinity;
            if (!Swims)
            {
                Floor = Mathf.Max(0f, mast);
                return new Vector3(p.x, Mathf.Max(Floor, ShipSolids.SeaHeight(p.x, p.z) - 0.75f), p.z);
            }
            float y = ShipSolids.FloorBelow(p.x, p.z, Mathf.Max(p.y + 0.45f, p.y > -0.5f ? 0.1f : float.NegativeInfinity));
            Floor = y = Mathf.Max(y, mast);
            if (_swimming)
            {
                // Head above water, but under the beams.
                y = Mathf.Max(y, Mathf.Min(Surface(p) - Afloat, Roof(p) - 1.55f));
            }
            return new Vector3(p.x, Rise(p.y, y, dt), p.z);
        }

        /// Steps are taken at once; bigger changes, and anything afloat, are eased.
        float Rise(float now, float want, float dt) => _swimming ? now + Mathf.Clamp((want - now) * (1f - Mathf.Exp(-7f * dt)), -3f * dt, 3f * dt) : Mathf.Abs(want - now) < 0.3f ? want : Mathf.MoveTowards(now, want, 5f * dt);

        /// Height of the water's surface here: the flood in the rooms below, the sea everywhere else.
        protected static float Surface(Vector3 p)
        {
            if (!ShipMotion.InsideHold(p)) return ShipSolids.SeaHeight(p.x, p.z);
            var up = ShipMotion.WorldUp;
            return (ShipMotion.HoldWater - p.x * up.x - p.z * up.z) / Mathf.Max(0.3f, up.y);
        }

        protected static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        protected static Vector3 Toward(Vector3 p, Vector3 to, float most)
        {
            var d = to - p;
            float m = d.magnitude;
            return m <= most || m < 1e-6f ? to : p + d * (most / m);
        }

        protected static float YawOf(Vector3 way) => Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;

        /// Eases round to look that way.
        protected void Face(Vector3 way, float rate, float dt)
        {
            if (way.x * way.x + way.z * way.z < 1e-4f) return;
            float turn = YawOf(way) - Now.Yaw;
            turn -= 360f * Mathf.FloorToInt((turn + 180f) / 360f);
            Now.Yaw += turn * (1f - Mathf.Exp(-rate * dt));
        }
    }
}
