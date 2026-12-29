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
        public bool Aboard => Shown && _s.OnRaft;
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
            return go.AddComponent<FriendCaptain>();
        }

        void Awake()
        {
            _pivot = new GameObject("Body").transform;
            _pivot.SetParent(transform, false);
            _body = CaptainModel.TryLoad(_pivot, true);
            if (_body == null) _body = new CaptainStandIn(_pivot, true);
            _carry = new CarryPose(transform, _body);
            _paddle = new PaddlePose(_pivot);
            _body.Snap();
            _pivot.gameObject.SetActive(false);
        }

        void OnDestroy() { _paddle?.Clear(); _body?.Dispose(); }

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
                if (see) { _body.Snap(); _lean = Quaternion.identity; _stride = _s.Stride; _act = (BodyAct)_s.Act; }
            }
            if (!see || dt <= 0f) return;

            // On the raft they go where the raft has gone since their place on it was worked out.
            var raft = Links.Raft?.Transform;
            bool riding = _s.OnRaft && raft != null;
            float turned = riding ? Pack.Between(Pack.Heading(rig.RaftThen.Rot), Pack.Heading(raft.rotation)) : 0f;
            transform.SetPositionAndRotation(riding ? raft.TransformPoint(rig.RaftThen.In(_s.Pos)) : _s.Pos, Quaternion.Euler(0f, _s.Yaw + turned, 0f));

            var act = (BodyAct)Mathf.Min(_s.Act, (int)BodyAct.Paddle);
            // The arms keep the time that the raft moves by here.
            if (act == BodyAct.Paddle) _s.ActTime = rig.S.FriendStroke;
            Sounds(act);
            _act = act;
            _pose = new CaptainPose { Act = act, Speed = _s.Speed, ActTime = _s.ActTime, ActLength = _s.ActLength, TwoHanded = _s.TwoHanded, Aiming = _s.Aiming, Stride = _s.Stride };
            _body.Tick(_pose, dt);
        }

        void Sounds(BodyAct act)
        {
            var p = transform.position;
            bool wet = Run.State != RunState.Sea && ShipProbe.Depth(p) > 0.03f;
            if (act != _act)
            {
                if (act == BodyAct.Swim) Sfx.PlayAt("splash_big", p, 0.8f);
                else if (_act == BodyAct.Fall && act == BodyAct.Move) Sfx.PlayAt("land", p, 0.5f);
                else if (act == BodyAct.Stumble) Sfx.PlayAt("land", p, 0.7f);
            }
            float half = Mathf.Floor(_s.Stride * 2f);
            if (act == BodyAct.Move && _s.Speed > 0.4f && half != Mathf.Floor(_stride * 2f)) Sfx.PlayAt(wet ? "step_wet" : "step_wood", p, Mathf.Lerp(0.2f, 0.5f, _s.Speed / 7f));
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
                _paddle.Tick(_pose, sea != null && sea.State.Oar, dt);
            }
            Carry(dt);
        }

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
                    g.Held = false;
                    continue;
                }
                _held.Add(it.Def);
                if (!g.Held)
                {
                    g = new Grip { Held = true, From = it.transform.position, Turn = it.transform.rotation };
                    if (Shown) { _body.Grab(); Sfx.PlayAt("grab", it.transform.position, 0.6f); }
                }
                if (!Shown || !it.Held) continue;
                g.Blend = Mathf.MoveTowards(g.Blend, 1f, dt / TakeSeconds);
                var slot = SlotOf(i + 1, it.Def);
                _carry.At(slot, it.Def, out var pos, out var rot);
                float k = Mathf.SmoothStep(0f, 1f, g.Blend);
                it.transform.SetPositionAndRotation(Vector3.Lerp(g.From, pos, k), Quaternion.Slerp(g.Turn, rot, k));
                it.transform.localScale = Vector3.one * (slot == CarrySlot.Pocket ? Mathf.Max(0.001f, 1f - g.Blend) : 1f);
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
