using UnityEngine;

namespace Ahoy.AtSea
{
    /// What the hands are doing to the raft this moment.
    public struct RaftHands
    {
        public float Steer;             // -1 port .. 1 starboard, on the steering oar
        public float Sail;              // 0 furled .. 1 sheeted in
        public bool StrokeLeft, StrokeRight; // one paddle stroke; true for one step only
        public bool Back;               // strokes go astern
        public bool Shove, Haul;        // push off the sand; drag her up it
        public bool Moor;               // tied to something ashore
        public bool SeaAnchor;          // something heavy over the side: slows drift and holds the bow to the waves
    }

    /// <summary>
    /// How the raft moves. Heavy: it takes a few seconds to gather way and glides after. Responsive: the bow answers at once.
    /// Light, it is quick and gets pushed about; laden, it is slow, steady and low. Stepped by time, no Unity needed. Heading in degrees, 0 = +Z.
    /// </summary>
    public sealed class RaftNav
    {
        public Vector2 At, Velocity;    // over the ground
        public float Heading, Turning;  // degrees, degrees per second
        public bool Aground { get; private set; }
        public float Hauled;            // metres dragged up the beach above where she floats
        public bool Moored;
        public float Depth { get; private set; } = 40f;
        /// Set for one step when she runs onto something: speed and how side-on (0 straight in .. 1 broadside).
        public float HitSpeed { get; private set; }
        public float HitSide { get; private set; }
        public float SpeedThroughWater { get; private set; }

        float strokeWait; int lastSide;

        /// How heavily she rides: 0 bare, 1 ten load on twelve boards. More boards, or a float underneath, carry the same load higher.
        public static float RideOf(int load, int boards, int floats) => Mathf.Max(0f, load - 2f * floats) / (SeaTuning.EvenLoad * Mathf.Max(3, boards) / SeaTuning.FullBoards);
        /// Both are 0 through the wide middle, where the raft is forgiving, and reach 1 only at the extremes.
        public static float LightOf(float ride) => Chart2.Smooth01((0.6f - ride) / 0.5f);
        public static float HeavyOf(float ride) => Chart2.Smooth01((ride - 1.1f) / 0.9f);
        public static float DraughtOf(float ride) => SeaTuning.Draught + SeaTuning.DraughtPerRide * Mathf.Min(ride, 2.2f);

        /// Pull of a sail for an angle between bow and downwind: best on the quarter, nothing within about 50 degrees of the wind.
        public static float SailPull(float off)
        {
            off = Mathf.Abs(off);
            if (off < 50f) return Mathf.Lerp(0.85f, 1f, off / 50f);
            if (off < 95f) return Mathf.Lerp(1f, 0.72f, (off - 50f) / 45f);
            if (off < 130f) return Mathf.Lerp(0.72f, 0f, (off - 95f) / 35f);
            return Mathf.Lerp(0f, -0.12f, (off - 130f) / 20f);
        }

        public void Step(float dt, in RaftHands h, SeaChart chart, float time, Vector2 wind, float ride, bool hasSail, bool hasOar, float vigour = 1f)
        {
            HitSpeed = 0f; HitSide = 0f;
            float light = LightOf(ride), laden = HeavyOf(ride), heavy = 0.72f + 0.38f * Mathf.Min(ride, 2.4f);
            var water = chart.Current(At, time); var clock = new SeaClock(time);
            Vector2 bow = Chart2.Dir(Heading), side = new Vector2(bow.y, -bow.x), rel = Velocity - water;
            float u = Chart2.Dot(rel, bow), v = Chart2.Dot(rel, side);
            SpeedThroughWater = u;

            float push = 0f, turn = Mathf.Clamp(h.Steer, -1f, 1f) * (SeaTuning.SteerStill + SeaTuning.SteerMoving * Mathf.Clamp(u, -1f, 2f) * 0.5f);
            var app = wind - Velocity; float aw = app.magnitude;
            if (hasSail && h.Sail > 0f) push += SeaTuning.SailForce * SeaTuning.SailTidy * h.Sail * aw * SailPull(Chart2.Turn(Heading, Chart2.Heading(app)));
            var blow = app * (SeaTuning.Leeway * aw * (1f + 1.2f * light - 0.5f * laden));   // the wind has its way with a light raft
            push += Chart2.Dot(blow, bow); float lee = Chart2.Dot(blow, side);

            strokeWait -= dt;
            if ((h.StrokeLeft || h.StrokeRight) && strokeWait <= 0f)
            {
                int s = h.StrokeLeft && h.StrokeRight ? 0 : h.StrokeLeft ? -1 : 1;
                float kick = (hasOar ? SeaTuning.PaddleOar : SeaTuning.PaddleHands) * vigour * (s != 0 && s == lastSide ? 0.75f : 1f) / heavy;
                if (h.Back) kick *= -0.7f;
                Velocity += bow * kick; Turning -= s * (s == lastSide ? 9f : 4.5f) / heavy;
                lastSide = s; strokeWait = SeaTuning.StrokeGap;
            }

            float drag = (SeaTuning.DragSmooth * u + SeaTuning.DragRough * u * Mathf.Abs(u)) * (0.78f + 0.3f * Mathf.Min(ride, 2.4f));
            float slip = (SeaTuning.DragSmooth * v + SeaTuning.DragRough * v * Mathf.Abs(v)) * SeaTuning.SideDrag;
            if (h.SeaAnchor) { drag *= 5f; slip *= 5f; push *= 0.4f; }
            Velocity += (bow * (push - drag) + side * (lee - slip)) * (dt / heavy);
            Turning += (turn / (heavy * (1f + 0.25f * laden)) - SeaTuning.TurnDamp * Turning) * dt;

            // The ground.
            float draught = DraughtOf(ride);
            Depth = clock.Tide - chart.Ground(At);
            bool touching = Depth < draught + Hauled;
            if (touching && !Aground)
            {
                HitSpeed = Velocity.magnitude;
                var ahead = At + bow * 1.5f; var beam = At + side * 1.5f;
                float g0 = chart.Ground(At), ga = Mathf.Abs(chart.Ground(ahead) - g0), gb = Mathf.Abs(chart.Ground(beam) - g0);
                HitSide = gb / Mathf.Max(0.01f, ga + gb);
            }
            Aground = touching;
            if (Aground)
            {
                float stop = Mathf.Exp(-5f * dt); Velocity = Velocity * stop; Turning *= stop;
                if (h.Haul) Hauled = Mathf.Min(0.9f, Hauled + dt * 0.13f * vigour / heavy);
                if (h.Shove)
                {
                    if (Hauled > 0f) Hauled = Mathf.Max(0f, Hauled - dt * 0.2f * (hasOar ? 1.5f : 1f) * vigour / heavy);
                    else
                    {
                        // Lift and shove towards deeper water. Heavy, or left high by the tide, she goes a hand's breadth at a time: slow, never stuck.
                        var isle = chart.IslandAt(At); float need = draught - Depth;
                        if (isle != null) At += (isle.ToChart(chart.Shape(isle).Gap) - At).normalized * (dt * Mathf.Lerp(0.55f, 0.09f, need / 0.7f) * (hasOar ? 1.4f : 1f) * vigour / heavy);
                    }
                }
            }
            else Hauled = Mathf.Max(0f, Hauled - dt * 0.05f);

            Moored = h.Moor && (Aground || Depth < 3f);
            if (Moored) Velocity = Velocity * Mathf.Exp(-3f * dt);
            // Aground, nothing but hauling takes her further up: paddling at the sand gets nowhere.
            if (Aground && chart.Ground(At + Velocity * dt) > chart.Ground(At) + 0.0005f) Velocity = Vector2.zero;
            At += Velocity * dt; Heading = (Heading + Turning * dt) % 360f;
        }
    }
}
