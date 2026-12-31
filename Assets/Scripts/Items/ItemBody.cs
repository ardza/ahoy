using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// How a loose item behaves: slides when the deck tilts, floats for ten seconds if it can, then goes under.
    /// Below decks and on the flooded deck it floats about for as long as you like: only the open sea takes things.
    /// </summary>
    public sealed class ItemBody : MonoBehaviour
    {
        public const float FloatSeconds = 10f;
        const float GoneDepth = 5f;

        ItemObject _item;
        Rigidbody _body;
        Light _glow;
        Vector3 _calmUp;
        float _check;

        public Vector3 Middle => transform.TransformPoint(new Vector3(0f, _item.Def.Bounds.y * (_item.Def.Id == "torch" ? 1f : 0.5f), 0f));
        public bool Afloat => _item.WetSince >= 0f && !_item.Held && !_item.Aboard;

        public void Begin(ItemObject item)
        {
            _item = item;
            _body = item.Body;
            _calmUp = ShipMotion.WorldUp;
            if (ItemCatalog.Burns(item.Def.Id))
            {
                var g = new GameObject("glow");
                g.transform.SetParent(transform, false);
                g.transform.localPosition = new Vector3(0f, item.Def.Bounds.y * 0.5f, 0f);
                _glow = g.AddComponent<Light>();
                _glow.type = LightType.Point;
                _glow.color = new Color(1f, 0.66f, 0.3f);
                _glow.range = 6f;
                _glow.intensity = 4f;
                _glow.shadows = LightShadows.None;
            }
        }

        void Update()
        {
            if (_glow == null) return;
            bool lit = !Afloat && _item.Lit;
            if (_glow.enabled != lit) _glow.enabled = lit;
            if (!lit) return;
            // To see by, once it can be carried about out there: further, and from higher up, so that the light falls round the feet and not only on them.
            bool far = Using.Here; float strong = far ? 10f : 4f; _glow.range = far ? 13f : 6f;
            _glow.transform.position = transform.TransformPoint(new Vector3(0f, _item.Def.Bounds.y * 0.5f, 0f)) + Vector3.up * (far && _item.Held ? 0.55f : 0f);
            _glow.intensity = strong * (1f + 0.125f * Mathf.Sin(Time.time * 11f) * Mathf.Sin(Time.time * 7.3f));
        }

        void FixedUpdate()
        {
            if (_item == null) return;
            if (_item.Held || _item.Aboard) { _item.WetSince = -1f; _away = 0f; return; }
            if (_body.isKinematic) { if (Net.Duo.Carried(_body)) { if (ShipMotion.AtSea) Fetch(Middle, ShipMotion.SeaDepth(Middle)); else Watch(); } return; }

            if (ShipMotion.AtSea) { OutHere(); return; }

            // Sleeping bodies don't notice that gravity has moved.
            if (Vector3.Angle(_calmUp, ShipMotion.WorldUp) > 1.5f) { _calmUp = ShipMotion.WorldUp; if (_body.IsSleeping()) _body.WakeUp(); }

            var p = Middle;
            float depth = ShipSolids.WaterDepth(p);
            bool overShip = ShipSolids.OverHull(p, 0.15f);
            Wet(p, depth, overShip);

            if (depth > -0.1f) Water(depth, overShip);

            if (depth > GoneDepth && !overShip) { if (Net.Duo.Sinks(_item)) ItemSpawner.Sink(_item); return; }
            if ((_check -= Time.fixedDeltaTime) < 0f) { _check = 0.5f; Rescue(p); }
        }

        /// Out at sea nothing sinks for good: everything floats, drifts for the beach, and if nobody fetches it the sea lays it there.
        void OutHere()
        {
            var sea = AtSea.LegSea.Current; if (sea == null) return;
            var p = Middle; if (float.IsNaN(p.x + p.y + p.z)) { sea.LayAshore(_item); return; }
            float depth = ShipMotion.SeaDepth(p), wet = Mathf.Clamp01((depth + 0.1f) / 0.25f);
            if (depth >= -0.15f) Wet(p, depth, false); else if (sea.Dry(p)) _item.WetSince = -1f; // not because it floats high
            if (wet > 0f)
            {
                float dt = Time.fixedDeltaTime;
                _body.AddForce(Vector3.up * (ShipMotion.GravityStrength * wet * (1f + Mathf.Clamp01(depth) * 0.8f)), ForceMode.Acceleration);
                _body.linearVelocity = Vector3.Lerp(_body.linearVelocity, sea.Shoreward(p) * 0.6f, 1f - Mathf.Exp(-2.6f * wet * dt));
                _body.angularVelocity *= Mathf.Exp(-2f * wet * dt);
                _body.AddTorque(Vector3.Cross(transform.up, Vector3.up) * (4f * wet), ForceMode.Acceleration);
                if (_body.IsSleeping()) _body.WakeUp();
            }
            Fetch(p, depth);
        }

        /// The sea lays it on the beach once it's been long enough in the water, or somewhere nobody could get at it. The host sees to this for what the friend's PC moves, too.
        void Fetch(Vector3 p, float depth)
        {
            var sea = AtSea.LegSea.Current; if (sea == null || (_check -= Time.fixedDeltaTime) >= 0f) return;
            _check = 0.5f; if (depth < 0.15f && sea.LeftThere(p)) { _item.WetSince = -1f; _away = 0f; return; } // on the island they have sailed on from
            if (_body.isKinematic) { if (depth < -0.15f) { if (sea.Dry(p)) _item.WetSince = -1f; } else if (_item.WetSince < 0f) _item.WetSince = Time.time; }
            // In the shallows or on a rock at the water's edge, where nobody gets at it from the beach: a minute, or two with a captain about.
            _away = sea.AtHand(p) ? 0f : _away + (Near(p) ? 0.25f : 0.5f);
            if (sea.Buried(p) || _away > 60f || depth > 3f || _item.WetSince >= 0f && Time.time - _item.WetSince > AshoreAfter && !Near(p)) sea.LayAshore(_item);
        }
        float _away;
        /// Seconds in the water before it's found on the beach instead.
        const float AshoreAfter = 45f;
        static bool Near(Vector3 p) => Links.Player != null && (Links.Player.Transform.position - p).sqrMagnitude < 36f;

        void Wet(Vector3 p, float depth, bool overShip)
        {
            if (overShip) _item.WetSince = -1f;
            else if (depth > 0f && _item.WetSince < 0f)
            {
                _item.WetSince = Time.time;
                Sfx.PlayAt(_item.Def.Load >= 2 ? "splash_big" : "splash_small", p, 0.8f);
            }
        }

        /// The other PC moves it. Only the splash is made here.
        void Watch() { var p = Middle; Wet(p, ShipSolids.WaterDepth(p), ShipSolids.OverHull(p, 0.15f)); }

        void OnCollisionEnter(Collision c) { if (Net.Duo.On && _item != null) Net.Duo.Bumped(_item, c); }

        void Water(float depth, bool overShip)
        {
            float dt = Time.fixedDeltaTime;
            var up = ShipMotion.WorldUp;
            float wet = Mathf.Clamp01((depth + 0.1f) / 0.25f);
            bool floats = !_item.Def.Sinks && (_item.WetSince < 0f || Time.time - _item.WetSince < FloatSeconds);
            float lift = floats ? 1f + Mathf.Clamp01(depth) * 0.8f : 0.8f;
            _body.AddForce(up * (ShipMotion.GravityStrength * wet * lift), ForceMode.Acceleration);
            // Afloat, things travel with the raft's current, so a near miss stays near.
            var stream = overShip || Raft.Current == null ? Vector3.zero : Raft.Current.Drift * 0.7f;
            float drag = floats ? 2.6f : 1.6f;
            _body.linearVelocity = Vector3.Lerp(_body.linearVelocity, stream, 1f - Mathf.Exp(-drag * wet * dt));
            _body.angularVelocity *= Mathf.Exp(-2f * wet * dt);
            if (floats) _body.AddTorque(Vector3.Cross(transform.up, up) * (4f * wet), ForceMode.Acceleration);
            if (_body.IsSleeping()) _body.WakeUp();
        }

        /// Whatever goes wrong, an item is never lost inside a wall or off the edge of the world.
        void Rescue(Vector3 p)
        {
            bool sane = !float.IsNaN(p.x + p.y + p.z);
            if (!sane || p.sqrMagnitude > 80f * 80f || p.y < -40f) { if (Net.Duo.Sinks(_item)) ItemSpawner.Sink(_item); return; }
            if (!ShipSolids.Inside(p)) return;
            var to = p.y < -0.4f ? new Vector3(Mathf.Clamp(p.x, -1f, 1f), ShipLayout.HoldFloorY + 0.4f, Mathf.Clamp(p.z, -2f, -0.8f)) : DeckPlan.Nudge(new Vector3(p.x, 0.4f, p.z), 0.45f);
            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
            _body.position = to;
            transform.position = to;
        }
    }
}
