using UnityEngine;

namespace Ahoy.AtSea
{
    /// What whoever leads sees of one captain this frame.
    public struct BodyWorld
    {
        /// Sitting, kneeling at the paddle or standing still.
        public bool Rests;
        /// Doc is near enough to see to them.
        public bool Doc;
        /// Holds the button by the friend who lies there, near enough to them, and has Doc's bag.
        public bool Helps, Bag, /* on the face */ Wet;
        /// How fast they get hungry: a good stew holds. 1 as usual.
        public float Hunger;
        /// Warmth lost a second. Counts for nothing while BodyRules.Cold is off.
        public float Chill;
    }

    /// <summary>
    /// The captains' bodies, by whoever leads: what empties them, what hurts them, who gets up again and how. Knows nothing of places or buttons.
    /// The one body each of them has: food, drink, rest, Doc, his bag and rum all come through here, and so does every blow.
    /// </summary>
    public sealed class BodyMind
    {
        sealed class One
        {
            public readonly SeaBody Self; public float Limp, Weak, Treated = 1f, Full = 0.4f, Nicks, Faint, Got, Time = 99f, DocTime; public bool Wet; public DownPhase Phase; public HurtBy By; public HowUp How; public byte Turn; public bool Last;
            public One(SeaBody self) { Self = self; }
            public void Go(DownPhase to) { Phase = to; Time = 0f; Turn++; Got = DocTime = 0f; }
        }
        readonly One[] c; float over = -1f; bool two;
        public ThiefMark Mark;
        /// How often each way of going down has come, by HurtBy, and of getting up, by HowUp: for trying it out.
        public readonly int[] Went = new int[7], Got = new int[6];
        public bool Over { get; private set; }

        /// first, second: where their hunger and thirst are kept.
        public BodyMind(SeaBody first, SeaBody second) { c = new[] { new One(first), new One(second) }; }

        public SeaBody Self(int who) => c[who & 1].Self;
        public DownPhase Phase(int who) => c[who & 1].Phase;

        public BodyNow Now(int who)
        {
            var b = c[who & 1]; return new BodyNow { Food = b.Self.Food, Water = b.Self.Water, Warmth = b.Self.Warmth, Limp = b.Limp, Weak = b.Weak, Full = b.Full, Phase = b.Phase, By = b.By, How = b.How, Got = b.Got, Time = b.Time, Turn = b.Turn, Last = b.Last };
        }
        public BodiesNow Now() => new BodiesNow { One = Now(0), Two = Now(1), Mark = Mark, Over = Over };

        // ------------------------------------------------------------ what happens to them

        /// Every blow there is. What it came to: None if they were spared.
        public Blow Hurt(int who, Blow blow, HurtBy by)
        {
            var b = c[who & 1]; if (blow == Blow.None || Over || b.Phase != DownPhase.Up || b.Time < BodyRules.Spared) return Blow.None;
            if (blow == Blow.Nick) { b.Nicks = BodyRules.Nicked(b.Nicks); if (b.Nicks < 1f) return Blow.Nick; b.Nicks = 0f; blow = b.Limp > 0f || b.Weak > 0f ? Blow.Stagger : Blow.Limp; } // nobody goes down from a crab
            if (blow == Blow.Stagger) return blow;
            b.By = by; if (blow == Blow.Limp && b.Limp <= 0f && b.Weak <= 0f) { b.Limp = BodyRules.Limps; b.Treated = 1f; return blow; }
            Down(b, by); return Blow.Down;
        }

        void Down(One b, HurtBy by)
        {
            // Alone and not over the last time yet: that was the last time.
            b.Last = !two && b.Weak > 0f; b.By = by; b.How = HowUp.None; b.Faint = 0f; Went[(int)by]++; b.Go(DownPhase.Down);
        }

        /// It is down, and does them good. wets, feeds: as SeaBody counts them.
        public void Fed(int who, float feeds, float wets)
        {
            var b = c[who & 1]; if (feeds > 0f) { b.Self.Eat(feeds); b.Limp = Mathf.Max(0f, b.Limp - BodyRules.Meal * Mathf.Min(1f, feeds / 0.6f)); b.Weak = Mathf.Max(0f, b.Weak - BodyRules.Meal * Mathf.Min(1f, feeds / 0.6f)); }
            if (wets <= 0f) return; float had = b.Self.Water; b.Self.Drink(wets); b.Full = Mathf.Min(1f, b.Full + (b.Self.Water - had) * BodyRules.FromDrink);
        }
        /// Rum, or a bandage: how many times faster it mends from now on.
        public void Treat(int who, float times) { var b = c[who & 1]; if (b.Limp > 0f || b.Weak > 0f) b.Treated = Mathf.Max(b.Treated, times); }
        public bool Hurts(int who) => c[who & 1].Limp > 0f || c[who & 1].Weak > 0f;

        /// This much of what was in them is gone.
        public void Peed(int who, float much) { var b = c[who & 1]; b.Full = Mathf.Max(0f, b.Full - much); }

        /// Whoever lies there would rather not wait. False: not yet, not from this one, or there is nobody lying there.
        public bool Wake(int who)
        {
            var b = c[who & 1]; if (b.Phase != DownPhase.Down || b.Last || Over || b.Time < BodyRules.LiesFirst || two && c[1 - (who & 1)].Phase == DownPhase.Down) return false; Rise(b, HowUp.Alone); return true;
        }

        /// Thrown up on a beach by the sea: on the way up at once, and as weak as if they had lain there.
        public void Washed(int who) { var b = c[who & 1]; if (Over || b.Phase != DownPhase.Up || b.Time < 1f) return; b.By = HurtBy.Wreck; Rise(b, HowUp.Alone); }

        void Rise(One b, HowUp how)
        {
            b.How = how; Got[(int)how]++; b.Go(DownPhase.Rising); b.Treated = 1f; b.Nicks = 0f; b.Faint = BodyRules.FaintSeconds - BodyRules.Reprieve;
            b.Weak = how == HowUp.Alone ? BodyRules.Alone : 0f; b.Limp = how == HowUp.Wet || how == HowUp.Dry ? BodyRules.Helped : how == HowUp.Salts ? BodyRules.Salted : 0f;
            if (how != HowUp.Salts && how != HowUp.Doc) return; b.Self.Food = Mathf.Max(b.Self.Food, 0.3f); b.Self.Water = Mathf.Max(b.Self.Water, 0.3f); // a sip and a bite out of the bag
        }

        // ------------------------------------------------------------ time

        /// both: there is a friend at sea with them.
        public void Step(float dt, bool both, in BodyWorld one, in BodyWorld other)
        {
            if (Over) return; two = both; Step(c[0], one, dt); if (two) Step(c[1], other, dt); else if (c[1].Phase != DownPhase.Up) c[1].Go(DownPhase.Up);
            if (two) { Help(c[0], c[1], one, dt); Help(c[1], c[0], other, dt); }
            DocHelps(c[0], one, dt); if (two) DocHelps(c[1], other, dt);
            // Nobody left to help, and nobody to wait for.
            bool lost = two ? c[0].Phase == DownPhase.Down && c[1].Phase == DownPhase.Down && !one.Doc && !other.Doc : c[0].Phase == DownPhase.Down && c[0].Last && !one.Doc;
            if (!lost) { over = -1f; return; } if (over < 0f) over = BodyRules.OverAfter; if ((over -= dt) <= 0f) Over = true;
        }

        void Step(One b, in BodyWorld w, float dt)
        {
            b.Time += dt; b.Nicks = BodyRules.NickLeft(b.Nicks, dt);
            if (b.Phase == DownPhase.Down) return; // whoever lies there gets no hungrier
            var s = b.Self; float food = s.Food, water = s.Water; s.Water = Mathf.Max(0f, water - dt / BodyRules.WaterLasts); s.Food = Mathf.Max(0f, food - dt * w.Hunger / BodyRules.FoodLasts); if (BodyRules.Cold) s.Warmth = Mathf.Clamp01(s.Warmth - w.Chill * dt);
            if (s.Water > SeaTuning.Desperate) b.Full = Mathf.Min(1f, b.Full + dt / BodyRules.FillsIn);
            if (b.Phase == DownPhase.Rising) { if (b.Time >= BodyRules.Rises(b.How)) b.Go(DownPhase.Up); return; }

            float mends = dt * (s.Food > SeaTuning.Worn && s.Water > SeaTuning.Worn ? 2f : 1f) * (w.Rests ? 2f : 1f) * Mathf.Max(b.Treated, w.Doc ? BodyRules.DocBy : 1f);
            b.Limp = Mathf.Max(0f, b.Limp - mends); b.Weak = Mathf.Max(0f, b.Weak - mends); if (b.Limp <= 0f && b.Weak <= 0f) b.Treated = 1f;

            int worst = (s.Hunger == Need.Desperate ? 1 : 0) + (s.Thirst == Need.Desperate ? 1 : 0) + (BodyRules.Cold && s.Cold == Need.Desperate ? 1 : 0);
            b.Faint = worst >= 2 ? b.Faint + dt : Mathf.MoveTowards(b.Faint, 0f, dt * 2f); if (b.Faint >= BodyRules.FaintSeconds) Down(b, BodyRules.Cold && s.Cold == Need.Desperate ? HurtBy.Cold : HurtBy.Need);
        }

        /// him gets b up. Letting go stops it, and it begins again from the beginning.
        void Help(One him, One b, in BodyWorld w, float dt)
        {
            if (b.Phase != DownPhase.Down || b.How == HowUp.Doc) return;
            if (!w.Helps || him.Phase != DownPhase.Up) { b.How = HowUp.None; b.Got = 0f; return; }
            if (b.How != HowUp.None && b.Wet != w.Wet) { b.How = HowUp.None; b.Got = 0f; } // the other button: from the beginning
            if (b.How == HowUp.None) { b.Wet = w.Wet; b.How = BodyRules.Way(w.Wet, w.Bag, him.Self.Water); }
            b.Got += dt / BodyRules.Seconds(b.How); if (b.Got < 1f) return; if (b.How == HowUp.Wet) him.Full = Mathf.Max(0f, him.Full - BodyRules.Takes); Rise(b, b.How);
        }

        /// He takes a look first, and leaves them alone while the friend is at it.
        void DocHelps(One b, in BodyWorld w, float dt)
        {
            if (b.Phase != DownPhase.Down || b.How != HowUp.None && b.How != HowUp.Doc) return;
            if (!w.Doc) { if (b.How == HowUp.Doc) b.How = HowUp.None; b.Got = b.DocTime = 0f; return; }
            if ((b.DocTime += dt) < BodyRules.DocLooks) return; b.How = HowUp.Doc; b.Got += dt / BodyRules.Seconds(HowUp.Doc); if (b.Got >= 1f) Rise(b, HowUp.Doc);
        }
    }
}
