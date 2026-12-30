// A captain on foot ashore, told where to go: the game's own movement and the game's own way of lifting a friend, with the buttons pressed from outside.
using Ahoy.Net;
using UnityEngine;
namespace Ahoy
{
    public sealed partial class Captain
    {
        sealed class NoReach { public void Clear() { } }
        public static bool OnFoot, Press; public static Vector2 Stick;
        CaptainMotor _motor; CaptainHands _hands => Hands; readonly NoReach _reach = new NoReach(); ICaptainBody _body; float _squashSpeed; bool _rescan, _holdSpent;
        bool Steering => _control && Run.State == RunState.Sea && !Run.MenuOpen; public bool Paddling => false; void StopHolding() { }
        public CaptainMotor Feet => _motor;

        /// Everything here is in the order in which the real one does it.
        bool Walk(float dt)
        {
            if (!OnFoot || Run.State != RunState.Sea && (_motor == null || !_motor.Lifted && !_motor.Hauling)) return false;
            if (_motor == null) { _motor = new CaptainMotor(GetComponent<CharacterController>()); _body = new CaptainStandIn(new GameObject("walker").transform); ShipProbe.Self = transform; }
            AtSea.LegSea.Current?.Row(_motor.OnRaft, false, 0, 0f, 0f);
            bool steer = Steering, busy = _motor.Hauling || _motor.Stumbling; if (!steer) Controls.GrabHeld = Controls.GrabDown = Controls.JumpDown = false;
            var wish = steer ? new Vector3(Stick.x, 0f, Stick.y) : Vector3.zero; bool armful = TickLift(steer, steer, dt, ref wish);
            if (steer && !busy && !armful && Controls.GrabDown && Duo.Friend != null) { var grip = Duo.Friend.GetComponent<LiftGrip>(); if (grip.CanUse(this)) { grip.Use(this); Press = true; } }
            _motor.Tick(new CaptainMotor.Order { Wish = wish, JumpDown = Controls.JumpDown, JumpHeld = Controls.JumpDown, LoadSpeed = Carrying ? Lifting.Pace : Hands.Speed, Burden = Carrying ? 0.6f : Hands.Burden, CanJump = Hands.Burden < 0.9f }, dt);
            _v = _motor.Velocity; _raft = _motor.OnRaft; _swim = _motor.Swimming; Controls.GrabDown = Controls.JumpDown = false;
            return true;
        }
        void TellWalk(ref CaptainState s)
        {
            if (!OnFoot || _motor == null || Run.State != RunState.Sea) return;
            s.Act = (byte)(_motor.Lifted ? BodyAct.Ride : _motor.Stumbling ? BodyAct.Stumble : Pulling ? BodyAct.Pull : _swim ? BodyAct.Swim : _motor.Hauling ? BodyAct.Climb : !_motor.Grounded && _motor.AirTime > 0.1f ? BodyAct.Fall : BodyAct.Move);
        }
        public void Put(Vector3 at) { _motor?.Warp(at, 0f); transform.position = at; Warps++; }
    }
}
