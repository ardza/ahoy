using System.Collections.Generic;
using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// The ship going about its business while it sinks: the wheel turns with nobody at it, charts slide off the
    /// captain's desk, pans jump off their hooks. It costs no time and blocks no way.
    /// </summary>
    [DefaultExecutionOrder(-755)]
    public sealed class RoomLife : MonoBehaviour
    {
        sealed class Prop { public LooseThing Body; public Transform Look; public string Sound; public float Quiet; }

        static readonly Rect Cabin = Rect.MinMaxRect(-3.6f, ShipLayout.SternAft + 0.4f, 3.6f, ShipLayout.DeckAft - 0.4f);
        static readonly Rect Galley = Rect.MinMaxRect(-3f, ShipLayout.DeckFore + 0.4f, 3f, 10.7f);
        static readonly Rect Desk = Rect.MinMaxRect(-0.86f, -15.16f, 0.86f, -14.34f), Table = Rect.MinMaxRect(2.3f, 8.7f, 2.9f, 10f);

        readonly List<Prop> _props = new List<Prop>();
        Transform _wheel;
        Quaternion _wheelRest;
        float _turn, _speed;

        public void Build(Transform parent)
        {
            var paper = new Color(0.86f, 0.77f, 0.58f);
            var iron = new Color(0.25f, 0.26f, 0.28f);
            Add(parent, "loose_chart", new Vector3(-0.35f, 0.84f, -14.7f), Desk, Cabin, 0.13f, true, new Vector3(0.6f, 0.02f, 0.42f), paper, null);
            Add(parent, "loose_chart", new Vector3(0.3f, 0.84f, -14.85f), Desk, Cabin, 0.17f, true, new Vector3(0.6f, 0.02f, 0.42f), paper, null);
            Add(parent, "loose_book", new Vector3(0.6f, 0.84f, -14.55f), Desk, Cabin, 0.24f, false, new Vector3(0.2f, 0.07f, 0.28f), new Color(0.5f, 0.17f, 0.15f), "drop");
            Add(parent, "loose_bottle", new Vector3(-0.7f, 0.84f, -14.95f), Desk, Cabin, 0.2f, true, new Vector3(0.12f, 0.3f, 0.12f), new Color(0.16f, 0.35f, 0.25f), "glass");
            for (int i = 0; i < 4; i++)
                Add(parent, "loose_pan", new Vector3(-2.45f + 0.12f * i, 1.55f, 8.75f + 0.28f * i), default, Galley, 0.14f + 0.05f * i, false, new Vector3(0.3f, 0.1f, 0.3f), iron, "drop");
            for (int i = 0; i < 3; i++)
                Add(parent, "loose_plate", new Vector3(2.5f + 0.06f * i, 0.89f, 8.95f + 0.32f * i), Table, Galley, 0.16f + 0.04f * i, false, new Vector3(0.22f, 0.03f, 0.22f), new Color(0.85f, 0.84f, 0.78f), "glass");

            // Only the wheel itself turns, not the stand it's on.
            foreach (var t in ShipBuilder.Wheel.GetComponentsInChildren<Transform>()) if (t.name == "spokes") _wheel = t;
            if (_wheel != null) _wheelRest = _wheel.localRotation;
            ResetRooms();
        }

        void Add(Transform parent, string model, Vector3 at, Rect top, Rect room, float grip, bool floats, Vector3 size, Color tint, string sound)
        {
            var look = Art.Spawn(model, parent, size, tint, new Vector3(0f, size.y * 0.5f, 0f)).transform;
            _props.Add(new Prop { Body = new LooseThing { Start = at, Top = top, Room = room, Grip = grip, Floats = floats }, Look = look, Sound = sound });
        }

        public void ResetRooms()
        {
            foreach (var p in _props) { p.Body.Reset(); p.Quiet = 0f; Show(p); }
            _turn = _speed = 0f;
            if (_wheel != null) _wheel.localRotation = _wheelRest;
        }

        static void Show(Prop p) =>
            p.Look.SetLocalPositionAndRotation(p.Body.At, p.Body.OnHook ? Quaternion.FromToRotation(Vector3.up, ShipMotion.WorldUp) : Quaternion.Euler(0f, p.Body.Spin, 0f));

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f || Run.State == RunState.Title) return;
            var g = ShipMotion.Gravity;
            foreach (var p in _props)
            {
                p.Body.Step(dt, g);
                Show(p);
                p.Quiet -= dt;
                if (p.Sound == null || p.Body.Knock < 1.5f || p.Quiet > 0f) continue;
                p.Quiet = 0.6f;
                Sfx.PlayAt(p.Sound, p.Body.At, Mathf.Clamp01(p.Body.Knock / 9f));
            }
            if (_wheel == null) return;
            // The rudder drags it round as she rolls, and it overruns.
            _speed += (g.x * 26f - _turn * 0.9f - _speed * 0.8f) * dt;
            _turn += _speed * dt;
            _wheel.localRotation = _wheelRest * Quaternion.Euler(0f, 0f, _turn);
        }
    }
}
