using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>
    /// The fruit on one bush. What hangs there is exactly what can still be eaten: a bit for each in the spot's byte, which both PCs have.
    /// </summary>
    sealed class LegFruit
    {
        /// Where their stalks are, in the bush's own space, as the model was made. They hang a little outwards.
        public static readonly Vector3[] Hang = { new Vector3(0.302f, 0.780f, 0.483f), new Vector3(0.537f, 1.100f, -0.056f), new Vector3(0.131f, 0.752f, -0.616f), new Vector3(-0.449f, 1.080f, -0.351f), new Vector3(-0.528f, 1.000f, 0.214f) };
        static Quaternion Lean(Vector3 h) { float r = Mathf.Sqrt(h.x * h.x + h.z * h.z); return Quaternion.FromToRotation(Vector3.down, new Vector3(h.x / r * 0.276f, -0.961f, h.z / r * 0.276f)); }
        const float LetGo = EatPose.Taken, GiveUp = 2.5f;

        readonly LegSea sea; readonly int spot; readonly Vector3[] at = new Vector3[Hang.Length]; readonly GameObject[] shown = new GameObject[Hang.Length];
        /// Seconds since this captain asked for it, or -1; and how long the friend's hand still needs to get to it.
        readonly float[] asked = new float[Hang.Length], lingers = new float[Hang.Length];
        /// How far a new one has grown: 1 is ripe.
        readonly float[] grown = new float[Hang.Length]; const float GrowSeconds = 30f;
        byte was; bool up; readonly float yaw, size;

        public LegFruit(LegSea s, int n)
        {
            sea = s; spot = n; was = s.State.Spots[n]; var place = s.Plan.Shape.Spots[s.Plan.Spots[n]].At; var bush = new IslandProp { At = place, Scale = 1f }; float near = 4f;
            foreach (var p in s.Plan.Shape.Props) if (p.Name == "isle_fruit_bush") { float d = new Vector2(p.At.x - place.x, p.At.z - place.z).magnitude; if (d < near) { near = d; bush = p; } }
            for (int i = 0; i < at.Length; i++) { asked[i] = -1f; grown[i] = 1f; }
            for (int i = 0; i < at.Length; i++) at[i] = s.Island.transform.TransformPoint(bush.At + Quaternion.Euler(0f, bush.Yaw, 0f) * (Hang[i] + Lean(Hang[i]) * new Vector3(0f, -EatPose.Middle, 0f)) * bush.Scale);
            yaw = bush.Yaw; size = bush.Scale;
            s.Thing("Eat fruit", () => at[Mathf.Max(0, Nearest())], 1.25f, p => Nearest() >= 0 && Captain.CanEat && !p.InWater, p => Pick());
        }

        bool Left(int i) => (sea.State.Spots[spot] >> i & 1) != 0;
        bool Hangs(int i) => Left(i) && asked[i] < 0f && grown[i] >= 1f;

        /// The one nearest the captain's hand, or -1.
        int Nearest()
        {
            var me = Links.Player; if (me == null || me.Transform == null) return -1; var hand = me.Transform.TransformPoint(new Vector3(0.18f, 0.9f, 0.25f)); int best = -1; float least = float.MaxValue;
            for (int i = 0; i < at.Length; i++) if (Hangs(i)) { float d = (at[i] - hand).sqrMagnitude; if (d < least) { least = d; best = i; } }
            return best;
        }

        void Pick()
        {
            int i = Nearest(); if (i < 0) return;
            asked[i] = 0f; sea.Ask(LegDeed.Spot, spot | i << 4); Captain.Instance.Eat(BodyAct.Eat, EatPose.Fruit, at[i]);
        }

        public void Tick(float dt)
        {
            if (!up)
            {
                if (!sea.Island.Solid) return;
                up = true; var turn = sea.Island.transform.rotation * Quaternion.Euler(0f, yaw, 0f);
                for (int i = 0; i < at.Length; i++) { shown[i] = Art.Spawn("isle_fruit", sea.Island.transform, new Vector3(0.2f, 0.2f, 0.2f), new Color(0.94f, 0.48f, 0.12f)); var lean = turn * Lean(Hang[i]); shown[i].transform.SetPositionAndRotation(at[i] + lean * new Vector3(0f, EatPose.Middle * size, 0f), lean * Quaternion.Euler(0f, i * 73f, 0f)); shown[i].transform.localScale = Vector3.one * size; shown[i].SetActive(Hangs(i)); }
                was = sea.State.Spots[spot];
            }
            byte now = sea.State.Spots[spot];
            for (int i = 0; i < at.Length; i++)
            {
                // The friend took this one: it goes as their hand gets to it.
                if ((was >> i & 1) != 0 && !Left(i) && asked[i] < 0f) { lingers[i] = LetGo; sea.PickedAt = at[i]; }
                if ((was >> i & 1) == 0 && Left(i)) grown[i] = 0.05f;
                if (grown[i] < 1f) { grown[i] = Mathf.Min(1f, grown[i] + dt / GrowSeconds); shown[i].transform.localScale = Vector3.one * (size * grown[i]); }
                lingers[i] -= dt; bool hangs = Left(i) || lingers[i] > 0f;
                if (asked[i] >= 0f)
                {
                    // Gone from under the hand at once, whatever the way to the other PC takes. Still there after a good while: it was never given.
                    asked[i] += dt; hangs = asked[i] < LetGo; if (asked[i] > GiveUp || !Left(i) && !hangs) asked[i] = -1f;
                }
                if (shown[i].activeSelf == hangs) continue;
                shown[i].SetActive(hangs); if (!hangs) Fx.Puff(at[i], 0.25f, new Color(0.35f, 0.6f, 0.25f, 0.5f));
            }
            was = now;
        }
    }
}
