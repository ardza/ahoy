using System.Collections.Generic;
using UnityEngine;
using Ahoy.Net;

namespace Ahoy
{
    /// <summary>
    /// The other player's captain, as this PC sees them: the same body in another coat, put where their PC says it is. Nothing here
    /// can be bumped into, stopped or knocked over; all of that happens to them on their own PC.
    /// </summary>
    [DefaultExecutionOrder(60)] // after this PC's own captain
    public sealed class FriendCaptain : MonoBehaviour, IPlayer
    {
        struct Grip { public bool Held; public float Blend; public Vector3 From; public Quaternion Turn; }

        const float TakeSeconds = 0.17f;

        ICaptainBody _body;
        CarryPose _carry;
        PaddlePose _paddle;
        CaptainPose _pose;
        Transform _pivot;
        CaptainState _s;
        Quaternion _lean = Quaternion.identity;
        float _stride;
        BodyAct _act;
        readonly Grip[] _grips = new Grip[World.MostThings];
        readonly List<ItemDef> _held = new List<ItemDef>(5);

        /// There is somebody to see.
        public bool Shown { get; private set; }
        /// Standing on the raft.
        public bool Aboard => Shown && _s.OnRaft && Raft.Current != null;
        /// On their feet and with nothing against being taken hold of.
        internal bool CanBeLifted => Shown && !_s.OnRaft && !_s.InWater && (_act == BodyAct.Move || _act == BodyAct.Brace || _act == BodyAct.Fall);
        /// Whistled since the crew last listened.
        internal bool Whistled;
        /// Middle of the chest, for a camera to look at.
        public Vector3 Eyeline => transform.position + Vector3.up * 1.05f;

        public Transform Transform => transform;
        public Vector3 Velocity => _s.Vel;
        public IReadOnlyList<ItemDef> Held => _held;
        public IInteractable Focus => null;
        public bool Aiming => _s.Aiming;
        public bool ThrowReady => false;
        public bool InWater => _s.InWater;
        public void Stumble(Vector3 impulse, float seconds) { }
        public void ControlEnabled(bool on) { }
        public void Teleport(Vector3 pos, float yaw) { }
        public void DropAll() { }

        internal static FriendCaptain Create()
        {
            var go = new GameObject("Friend");
            DontDestroyOnLoad(go);
            go.AddComponent<LiftGrip>();
            return go.AddComponent<FriendCaptain>();
        }

        void Awake()
        {
            _pivot = new GameObject("Body").transform;
            _pivot.SetParent(transform, false);
            _body = CaptainModel.TryLoad(_pivot, true);
            if (_body == null) _body = new CaptainStandIn(_pivot, true);
            _carry = new CarryPose(transform, _body);
            _paddle = new PaddlePose(_pivot, _body); _eatPose = new EatPose(_pivot, _body); _spy = new SpyPose(_pivot, _body); _strike = new StrikePose(_pivot, _body); _make = new MakePose(_pivot, _body); _chart = new ChartPose(_pivot, _body); _eatPose.Loud = 0.65f;
            _body.Snap();
            _pivot.gameObject.SetActive(false);
        }

        ChartPose _chart;
        /// They hold the map open. / They look through the spyglass, and which way, degrees.
        internal bool Reads => Shown && _s.TwoHanded && _s.Right == ItemCatalog.MapNumber + 1;
        internal bool Spies => Shown && _act == BodyAct.Spy;
        internal float LookYaw => _s.LookYaw;
        EatPose _eatPose; SpyPose _spy; StrikePose _strike; MakePose _make; float _blowAt;
        /// The number after the one they strike with, or 0: the best in their hands, as on their own PC.
        int StrikesWith { get { var r = ItemCatalog.Numbered(_s.Right - 1); var l = ItemCatalog.Numbered(_s.Left - 1); return l != null && (r == null || StrikeRules.Kind(r.Id) != (SwingKind)(int)_pose.ActLength && StrikeRules.Kind(l.Id) == (SwingKind)(int)_pose.ActLength) ? _s.Left : _s.Right; } }
        /// The hand they eat with. With the thing itself at their mouth, the one that has something to eat or drink in it.
        bool EatsLeft
        {
            get
            {
                if (!EatPose.InHand(_act, _pose.ActLength)) return _s.Right != 0 || _held.Count > 0 && _s.Left == 0 && !Using.Enabled;
                var d = _s.Right != 0 ? ItemCatalog.Numbered(_s.Right - 1) : null; return d == null || !ItemCatalog.IsFish(d.Id) && ItemCatalog.ShellSlot(_s.Right - 1) < 0 && d.Id != "hardtack" && d.Id != "limes" && d.Id != "rum" && d.Id != "water";
            }
        }
        /// What their hand goes to: the fruit that has just gone from the bush by them, or whatever is in front of them.
        Vector3 EatsAt(AtSea.LegSea sea)
        {
            var p = transform.position; if (sea != null && _pose.ActLength == EatPose.Fruit && (sea.PickedAt - p).sqrMagnitude < 4f) return sea.PickedAt;
            return p + transform.rotation * new Vector3(0.05f, _pose.ActLength == EatPose.Spring ? 0.2f : _pose.ActLength == EatPose.Fruit ? 0.85f : 0.55f, 0.6f);
        }

        void OnDestroy() { _fish?.Dispose(); _paddle?.Clear(); _eatPose?.Clear(); _body?.Dispose(); }

        void Update()
        {
            Whistled = false; // the crew listened earlier this frame
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            var rig = Duo.Rig;
            bool see = Duo.On && rig.S.Friend(out _s) && !_s.Hidden;
            if (see != Shown)
            {
                Shown = see;
                _pivot.gameObject.SetActive(see);
                _up = 0f; _rode = false;
                if (see) { _body.Snap(); _lean = Quaternion.identity; _stride = _s.Stride; _act = (BodyAct)_s.Act; }
            }
            if (!see || dt <= 0f) return;

            // On the raft they go where the raft has gone since their place on it was worked out.
            var raft = Links.Raft?.Transform;
            bool riding = _s.OnRaft && raft != null;
            float turned = riding ? Pack.Between(Pack.Heading(rig.RaftThen.Rot), Pack.Heading(raft.rotation)) : 0f;
            transform.SetPositionAndRotation(riding ? raft.TransformPoint(rig.RaftThen.In(_s.Pos)) : _s.Pos, Quaternion.Euler(0f, _s.Yaw + turned, 0f));

            var emote = Emotes.Enabled ? EmoteTable.FromAct(_s.Act) : null;
            var act = emote != null ? BodyAct.Emote : _s.Act >= EmoteTable.FirstAct ? BodyAct.Move : (BodyAct)Mathf.Min(_s.Act, (int)BodyAct.PullUp);
            // Lying there and being got up go by what both PCs know, so that the two of them keep the same time.
            var flesh = AtSea.LegSea.Current?.Body; int them = 1 - Duo.Me; if (flesh != null) { if (flesh.Lying(them, out var lies, out float at) || flesh.AtHelp(them, transform.position, out lies, out at)) { emote = null; act = lies; _s.ActTime = at; if (lies == BodyAct.Down) _s.ActLength = flesh.FromFall(them) ? 1f : 0f; } else if (act >= BodyAct.Down && act <= BodyAct.PullUp && act != BodyAct.Pee && act != BodyAct.PeeEnd) act = BodyAct.Move; }
            OnShoulders(act == BodyAct.Ride, dt);
            // The arms keep the time that the raft moves by here.
            // Off the raft the same kneeling is digging, at the pace their own PC shows it.
            if (act == BodyAct.Paddle) _s.ActTime = _s.OnRaft ? rig.S.FriendStroke : Mathf.Repeat(_s.ActTime / Captain.DigStroke, 1f);
            Sounds(act);
            Emoting(emote, dt);
            if (act == BodyAct.Eat || act == BodyAct.Drink || act == BodyAct.Strike) _s.ActLength = Mathf.Round(_s.ActLength); // one of EatPose's kinds, back from a byte
            _act = act;
            _pose = new CaptainPose { Act = act, Speed = _s.Speed, ActTime = _s.ActTime, ActLength = _s.ActLength, TwoHanded = _s.TwoHanded && !Reads, Aiming = _s.Aiming, Stride = _s.Stride, Emote = emote, Limps = _s.Limps };
            var lift = Duo.Lift; if (lift.Kind == LiftKind.Shoulders && lift.By != Duo.Me) _pose.Lifting = _pose.TwoHanded = true;
            _body.Tick(_pose, dt);
        }

        float _up, _upYaw, _upFall, _upWait; bool _rode; byte _upNumber; Vector3 _upAt;

        /// On this captain's shoulders they are where the shoulders are, here and now, whatever their PC last said: that is how it looked
        /// to them a while ago. Until their PC shows them leaving they are still up there, or on the way down if it was this end that let go.
        void OnShoulders(bool riding, float dt)
        {
            var me = Captain.Instance; var l = Duo.Lift;
            bool mine = me != null && l.Kind == LiftKind.Shoulders && l.By == Duo.Me;
            if (mine && l.Number != _upNumber) { _upNumber = l.Number; _rode = false; }
            if (riding) _rode = true;
            bool up = mine && (riding || !_rode);
            if (!up && _up <= 0f) return;
            if (up || riding && !Duo.LiftEndedHere && me != null)
            {
                _upAt = me.transform.position + Vector3.up * Lifting.Shoulder; _upYaw = me.transform.eulerAngles.y; _upFall = _upWait = 0f;
                _up = Mathf.MoveTowards(_up, 1f, dt / Lifting.UpSeconds);
            }
            else
            {
                _upWait += dt; _upFall += ShipMotion.GravityStrength * dt;
                float low = ShipProbe.Ray(_upAt + Vector3.up * 0.6f, Vector3.down, 4f, false, out var h) ? h.point.y : _upAt.y;
                _upAt.y = Mathf.Max(Mathf.Min(low, _upAt.y), _upAt.y - _upFall * dt);
                if (!riding || _upWait > 1.5f) _up = Mathf.MoveTowards(_up, 0f, dt / 0.25f);
            }
            float k = Mathf.SmoothStep(0f, 1f, _up);
            transform.SetPositionAndRotation(Vector3.Lerp(transform.position, _upAt, k), Quaternion.Euler(0f, Mathf.LerpAngle(transform.eulerAngles.y, _upYaw, k), 0f));
        }

        /// Their hand goes out, or up if they sit on somebody's shoulders: for something they did that puts nothing in it yet.
        public void Reach() { if (Shown) _body.Grab(); }

        EmoteDef _emote; byte _emoteAct; float _emoteTime;

        /// How far into its clip to show the emote, and any clap in it that has just come round.
        void Emoting(EmoteDef emote, float dt)
        {
            bool same = emote != null && _emote == emote && _emoteAct == _s.Act;
            _emote = emote; _emoteAct = _s.Act;
            if (emote == null) return;
            if (emote.ClapsBetween(same ? _emoteTime : _s.ActTime - dt, _s.ActTime)) Emotes.Clap(transform);
            _emoteTime = _s.ActTime; _s.ActTime = Emotes.ClipTime(emote, _emoteTime);
        }

        void Sounds(BodyAct act)
        {
            var p = transform.position;
            bool wet = Run.State != RunState.Sea && ShipProbe.Depth(p) > 0.03f;
            if (act != _act)
            {
                if (act == BodyAct.Swim) Sfx.PlayAt("splash_big", p, 0.8f);
                else if (_act == BodyAct.Fall && act == BodyAct.Move) Sfx.PlayAt("land", p, 0.5f);
                else if (act == BodyAct.Spy || _act == BodyAct.Spy) Sfx.PlayAt(act == BodyAct.Spy ? "glass_open" : "glass_shut", p, 0.4f);
                else if (act == BodyAct.Stumble) Sfx.PlayAt("land", p, 0.7f);
            }
            // One after another without a pause between them, too.
            if (act == BodyAct.Strike && (_act != act || _s.ActTime < _blowAt - 0.1f)) Sfx.PlayAt("throw", p + Vector3.up, 0.45f); _blowAt = _s.ActTime;
            float half = Mathf.Floor(_s.Stride * 2f);
            if (act == BodyAct.Move && _s.Speed > 0.4f && half != Mathf.Floor(_stride * 2f))
            {
                bool sand = ShipMotion.AtSea && !_s.OnRaft && !wet, rock = sand && ShipProbe.OnRock(p); float v = Mathf.Lerp(0.2f, 0.5f, _s.Speed / 7f);
                Sfx.PlayAt(rock ? "step_rock" : wet || sand ? "step_wet" : "step_wood", p, sand && !rock ? v * 0.45f : v);
            }
            _stride = _s.Stride;
        }

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (!Duo.On) { _held.Clear(); return; }
            if (Shown && dt > 0f)
            {
                float upright = _s.InWater || _s.OnRaft ? 1f : _act == BodyAct.Slide || _act == BodyAct.Climb ? 0f : 0.6f;
                var want = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, ShipMotion.WorldUp), upright);
                _lean = Quaternion.Slerp(want, _lean, Mathf.Exp(-9f * dt));
                _pivot.localPosition = Vector3.zero;
                _pivot.rotation = _lean * transform.rotation;
                var sea = AtSea.LegSea.Current;
                _paddle.Tick(_pose, sea != null && sea.State.Oar && _s.OnRaft, dt);
                var mouthful = ItemCatalog.Numbered((EatsLeft ? _s.Left : _s.Right) - 1); _eatPose.Of = mouthful != null ? mouthful.Id : null;
                _eatPose.OtherFree = (EatsLeft ? _s.Right : _s.Left) == 0; _eatPose.Tick(_pose, EatsAt(sea), EatsLeft, dt);
                _spy.Tick(_act == BodyAct.Spy, _s.Right != 0, transform.rotation * Quaternion.Euler(_s.LookPitch, 0f, 0f), dt);
                _strike.Tick(_pose, _s.Left != 0 && StrikesWith == _s.Left, dt); _make.Tick(_pose, transform.position + transform.forward * 0.8f + Vector3.up * (_pose.ActLength > 0.5f ? 0.3f : 1f), false, dt); _chart.Tick(Reads, dt); ShowFlesh(dt);
            }
            Fishes(dt); Carry(dt);
        }

        BodyPose _flesh; PeeStream _stream;
        void ShowFlesh(float dt)
        {
            var f = AtSea.LegSea.Current?.Body; if (f == null) { _stream?.Off(); return; } int them = 1 - Duo.Me; _flesh ??= new BodyPose(_pivot, _body); _flesh.Tick(_pose, f.Now(them), _s.Right == 0 && _s.Left == 0, dt);
            bool face = f.OnFace(them, out var at) && _act >= BodyAct.Pee && _act <= BodyAct.PullUp, own = !face && (_act == BodyAct.Pee && _s.ActTime > 0.53f || _act == BodyAct.PeeEnd && _s.ActTime < 0.13f) && !f.Helping(them, out _, out _, out _);
            if (!face && !own) { _stream?.Off(); return; } _stream ??= new PeeStream(_pivot); _stream.Tick(face ? at : (Vector3?)null, dt);
        }

        FishShow _fish; byte _rod, _bites; float _rodTime, _biteTime;
        /// They have a fish on the line, there.
        internal bool Fights(out Vector3 at) { at = _s.Fish.Near(transform.position); return Shown && _s.Fish.On && _s.Fish.Phase == (byte)AtSea.FishPhase.Fight; }

        /// The pole, the line, the float and the fish, as their PC shows them.
        void Fishes(float dt)
        {
            var f = Shown ? _s.Fish : default; if (!f.On && _fish == null) return; _fish ??= new FishShow(_pivot, _body, _paddle.RestCarry);
            if (f.Rod != _rod) { _rod = f.Rod; _rodTime = 0f; } else _rodTime += dt; if (f.Phase != _bites) { _bites = f.Phase; _biteTime = 0f; } else _biteTime += dt;
            var s = new FishShow.State { Rod = (Captain.RodState)f.Rod, Time = _rodTime, Drawn = f.Tension, Float = f.On ? f.Near(transform.position) : _floatAt, Afloat = f.Afloat, Phase = (AtSea.FishPhase)f.Phase, Since = _biteTime, Kind = (AtSea.FishKind)f.Kind, Looked = f.Looked, Side = f.Left ? -1 : 1, Running = f.Running, Tension = f.Tension, Danger = f.Danger, Pulls = f.Pulls }; _fish.Tick(s, dt); _fishSound.Tick(s, _fish, transform.position, Shown);
            if (f.On) _floatAt = f.Near(transform.position);
        }
        Vector3 _floatAt; readonly FishSound _fishSound = new FishSound(1);

        /// Whatever both have agreed is theirs, in the hands their PC says it's in.
        void Carry(float dt)
        {
            var all = Duo.World.Things; int them = 1 - Duo.Me;
            _held.Clear();
            for (int i = 0; i < all.Length; i++)
            {
                ref var g = ref _grips[i]; var it = Duo.Item(i);
                bool has = all[i].Place == Place.Held && all[i].Who == them && it != null && !it.Aboard;
                if (!has)
                {
                    if (g.Held && Shown && all[i].Place == Place.Flying && all[i].Who == them) { _body.Throw(0f); Sfx.PlayAt("throw", Eyeline, 0.7f); }
                    if (g.Held && it != null) FishShow.Veil(it, Captain.RodState.Away); g.Held = false;
                    continue;
                }
                _held.Add(it.Def);
                if (!g.Held)
                {
                    g = new Grip { Held = true, From = it.transform.position, Turn = it.transform.rotation };
                    if (Shown) { _body.Grab(); Sfx.PlayAt("grab", it.transform.position, 0.6f); }
                }
                if (ItemCatalog.Burns(it.Def.Id) && (_s.Right == i + 1 || _s.Left == i + 1)) if (it.Lit != _s.Lit) { it.Lit = _s.Lit; Sfx.PlayAt(it.Lit ? "lantern_on" : "lantern_off", it.transform.position, 0.45f); }
                if (!Shown || !it.Held) continue;
                g.Blend = Mathf.MoveTowards(g.Blend, 1f, dt / TakeSeconds);
                var slot = SlotOf(i + 1, it.Def);
                _carry.At(slot, it.Def, out var pos, out var rot);
                float k = Mathf.SmoothStep(0f, 1f, g.Blend);
                it.transform.SetPositionAndRotation(Vector3.Lerp(g.From, pos, k), Quaternion.Slerp(g.Turn, rot, k));
                it.transform.localScale = Vector3.one * (slot == CarrySlot.Pocket ? Mathf.Max(0.001f, 1f - g.Blend) : 1f);
                FishShow.Veil(it, (Captain.RodState)(Shown ? _s.Fish.Rod : 0));
                if (it.Def.Id == "spyglass") _spy.Hold(it.transform); else if (i == ItemCatalog.MapNumber) _chart.Hold(it.transform); else if (_act == BodyAct.Strike) { if (i + 1 == StrikesWith) _strike.Hold(it.transform); } else if (EatPose.InHand(_act, _pose.ActLength) && slot == (_pose.TwoHanded ? CarrySlot.BothHands : EatsLeft ? CarrySlot.LeftHand : CarrySlot.RightHand)) _eatPose.Tip(it.transform);
            }
        }

        CarrySlot SlotOf(int n, ItemDef d)
        {
            if (_s.Right == n) return _s.TwoHanded ? CarrySlot.BothHands : CarrySlot.RightHand;
            if (_s.Left == n) return CarrySlot.LeftHand;
            // Word of the grab came before the picture of it.
            return d.Size == ItemSize.Pocket ? CarrySlot.Pocket : d.Hands == 2 ? CarrySlot.BothHands : CarrySlot.RightHand;
        }
    }
}
