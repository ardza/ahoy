using UnityEngine;

namespace Ahoy
{
    /// <summary>Straight lengths of rope, for nets.</summary>
    static class Rope
    {
        static readonly Color Tint = new Color(0.72f, 0.6f, 0.4f);
        static Mesh _cube;
        static Material _paint;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _cube = null; _paint = null; }

        public static void Strand(Transform parent, Vector3 at, Quaternion turn, Vector3 size)
        {
            if (_cube == null) _cube = ShipBuilder.Column("rope", new[] { new Vector2(-0.5f, -0.5f), new Vector2(0.5f, -0.5f), new Vector2(0.5f, 0.5f), new Vector2(-0.5f, 0.5f) }, new[] { 0.5f, 0.5f, 0.5f, 0.5f }, -0.5f);
            if (_paint == null) _paint = Art.Paint(Tint);
            var t = ShipBuilder.Show("strand", _cube, _paint, parent).transform;
            t.localPosition = at; t.localRotation = turn; t.localScale = size;
        }
    }

    /// <summary>
    /// The seas that break over the port rail on each big roll. Each reaches further across the deck than the last.
    /// Anyone in the way who isn't holding on is knocked down.
    /// </summary>
    [DefaultExecutionOrder(-750)]
    public sealed class WaveRig : MonoBehaviour
    {
        const float Groan = 1.4f;
        int _next, _warned, _roll;
        float _hitIn = -1f;

        public void ResetWaves() { _next = _warned = 0; _hitIn = -1f; }

        public void Roll()
        {
            if (_next >= RunClock.BigRolls.Length) return;
            _roll = _next++;
            _hitIn = 0.12f; // the ship is right over; now the water arrives
        }

        void Update()
        {
            if (Run.State != RunState.Scramble || Time.deltaTime <= 0f) return;
            // The hull complains on the low side before each roll: time to grab a rail.
            if (_warned < RunClock.BigRolls.Length && Run.Elapsed > RunClock.BigRolls[_warned] - Groan)
            {
                _warned++;
                Sfx.PlayAt("wood_creak", new Vector3(-3.5f, 0.5f, 0f), 1f);
                Controls.Rumble(0.35f, 0f, 0.5f);
            }
            if (_hitIn < 0f) return;
            _hitIn -= Time.deltaTime;
            if (_hitIn < 0f) Hit();
        }

        void Hit()
        {
            var at = new Vector3(-3.6f, 0.3f, 1f);
            Sfx.PlayAt("wave_hit", at, 0.7f + 0.1f * _roll);
            Links.Shake(0.35f + 0.18f * _roll, at);
            var who = Links.Player;
            if (who == null || who.InWater) return;
            var p = who.Transform.position;
            if (p.y > 1.2f || !ShipSolids.OnOpenDeck(p) || p.x > RunRules.WaveReach(_roll)) return;
            // In over the rail, across the deck and out again.
            who.Stumble(new Vector3(2.6f + 0.7f * _roll, 1.6f, 0.6f), 1f);
        }
    }

    /// <summary>A net down the ship's side for whoever goes overboard too soon. Works from the water or the raft.</summary>
    public sealed class BoardingNet : MonoBehaviour, IInteractable
    {
        float _side;
        Vector3 _foot;

        public string Prompt => "Climb back aboard";
        public float HoldSeconds => 0.7f;
        public Vector3 PromptPoint
        {
            get
            {
                float y = Links.Player != null ? Links.Player.Transform.position.y + 1.1f : -1f;
                return new Vector3(_foot.x, Mathf.Clamp(y, -4f, 0.8f), _foot.z);
            }
        }

        public bool CanUse(IPlayer p)
        {
            if (p == null || !Practice.Active && (Run.State != RunState.Scramble || Run.Remaining < 2f)) return false;
            var at = p.Transform.position;
            return at.x * _side > ShipLayout.DeckHalfWidth + 0.05f && at.y < 0.6f && Mathf.Abs(at.x - _foot.x) < 2.4f && Mathf.Abs(at.z - _foot.z) < 1.9f;
        }

        public void Use(IPlayer p)
        {
            if (!CanUse(p)) return;
            Sfx.PlayAt("grab", p.Transform.position, 0.8f);
            p.Teleport(new Vector3(_side * 3.3f, 0.05f, _foot.z), _side > 0f ? 270f : 90f);
        }

        public static void Build(Transform parent, float side, float z)
        {
            var go = new GameObject("boarding net");
            go.transform.SetParent(parent, false);
            var n = go.AddComponent<BoardingNet>();
            n._side = side;
            n._foot = new Vector3(side * (ShipLayout.DeckHalfWidth + 0.55f), 0f, z);
            var reach = go.AddComponent<BoxCollider>();
            reach.isTrigger = true;
            reach.center = new Vector3(side * (ShipLayout.DeckHalfWidth + 0.7f), -1.6f, z);
            reach.size = new Vector3(0.7f, 5f, 1.8f);
            float x = side * (ShipLayout.DeckHalfWidth + 0.42f);
            for (int i = 0; i < 5; i++) Rope.Strand(go.transform, new Vector3(x, -1.75f, z + (i - 2) * 0.35f), Quaternion.identity, new Vector3(0.05f, 3.5f, 0.05f));
            for (int i = 0; i < 9; i++) Rope.Strand(go.transform, new Vector3(x, -0.25f - i * 0.38f, z), Quaternion.identity, new Vector3(0.045f, 0.045f, 1.5f));
        }
    }

    /// <summary>The line from the gangway to the raft. It hangs slack, frays at 0:52 and parts.</summary>
    [DefaultExecutionOrder(-740)]
    public sealed class MooringLine : MonoBehaviour
    {
        const int N = 14;
        static readonly Vector3 Post = new Vector3(-3.95f, 0.85f, 1.85f), Cleat = new Vector3(1.6f, 0.08f, 1.2f);
        LineRenderer _line;
        float _fray = -1f;

        public void Build()
        {
            _line = gameObject.AddComponent<LineRenderer>();
            _line.sharedMaterial = Art.Paint(new Color(0.75f, 0.62f, 0.42f));
            _line.positionCount = N;
            _line.numCapVertices = 2;
            _line.useWorldSpace = true;
            ResetLine();
        }

        public void ResetLine() { _fray = -1f; _line.enabled = true; _line.widthMultiplier = 0.07f; }

        public void Fray() { if (_fray < 0f) { _fray = 0f; Sfx.PlayAt("wood_crack", Post, 0.5f); } }

        void LateUpdate()
        {
            var raft = Links.Raft?.Transform;
            if (_line == null || !_line.enabled || raft == null) return;
            var end = raft.TransformPoint(Cleat);
            float k = 0f;
            if (_fray >= 0f)
            {
                _fray += Time.deltaTime;
                k = Mathf.Clamp01((_fray - 1.6f) / 0.7f); // holds by a thread, then whips away
                _line.widthMultiplier = 0.07f * (1f - 0.5f * Mathf.Clamp01(_fray));
                if (k >= 1f) { _line.enabled = false; return; }
            }
            var from = Vector3.Lerp(Post, end + Vector3.up * 0.8f, k * 0.9f);
            float sag = Mathf.Lerp(1.1f, 0.25f, RaftRules.Drift01(ShipMotion.Time));
            if (_fray >= 0f && _fray < 1.6f) sag += 0.12f * _fray * Mathf.Sin(_fray * 60f);
            for (int i = 0; i < N; i++)
            {
                float t = i / (N - 1f);
                _line.SetPosition(i, Vector3.Lerp(from, end, t) - ShipMotion.WorldUp * (sag * 4f * t * (1f - t)));
            }
        }
    }
}
