using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>
    /// The captains' bodies out in the world, on both PCs: what this PC's captain runs into is told to whoever leads, whoever leads looks who is near enough
    /// to help, and both know from the same few numbers who lies where, how far they have got and what each of the two is seen doing. The rules: BodyMind.
    /// What this PC's captain does about it: Captain (CaptainDown). There only while LegMore.Body is on.
    /// </summary>
    public sealed class LegBody
    {
        /// How long this PC goes by its own guess that its captain is down, until whoever leads has said so. / Lying in the water: so long, and the sea has carried them to land.
        const float Guess = 1.6f, Sinks = 0.8f;

        readonly LegSea sea; readonly float[] time = { 99f, 99f }, got = new float[2], rasp = { 3f, 5f }; readonly int[] turn = { -1, -1 }; readonly LegThief thief;
        HurtBy guessed; float guess, shut, sinking, doused; int cares;
        /// Get up by oneself, and what may be done to the friend who lies there. Only what is shown over them: the captain sees to the buttons (CaptainDown).
        internal readonly LegThing Self, Friend;

        internal LegBody(LegSea s)
        {
            sea = s; thief = new LegThief(s);
            Self = s.Thing("Get up", () => Here(Me) + Vector3.up * 0.75f, 0f, p => MayWake, null); Self.Hold(() => { }, () => 0f);
            Friend = s.Thing("Pee on them", () => Here(1 - Me) + Vector3.up * 0.7f, BodyRules.Reach - 0.2f, p => CanHelp(p) && BodyRules.CanPee(Mine.Water), null); Friend.Hold(() => { }, () => 0f); Friend.By = Act.Pee;
        }

        internal void End() => thief.End();
        /// The marks belong to the island they have left.
        internal void Further() => thief.End();

        static int Me => Net.Duo.Me;
        static IPlayer Of(int who) => who == Me ? Links.Player : Net.Duo.Friend;
        static Vector3 Here(int who) { var p = Of(who); return p != null && p.Transform != null ? p.Transform.position : Vector3.zero; }

        // ------------------------------------------------------------ how they are

        ref BodiesNow All => ref sea.State.Bodies;
        public BodyNow Now(int who) => All.Of(who);
        public BodyNow Mine => All.Of(Me);
        /// Seconds since they went down, or began to get up.
        public float Time(int who) => time[who & 1];
        /// This PC's captain lies there. / Lies there, or isn't on their own feet yet.
        public bool Lies => guess > 0f || Mine.Phase == DownPhase.Down;
        public bool Felled => guess > 0f || Mine.Phase != DownPhase.Up;
        public bool Over => All.Over;
        /// Their eyes are shut.
        internal bool Shut => shut > 0f || sinking > 0f || Mine.Phase == DownPhase.Rising && Mine.How == HowUp.Alone && time[Me] < BodyRules.Shut;

        /// They may get up by themselves now.
        public bool MayWake => Mine.Phase == DownPhase.Down && !Mine.Last && !Over && shut <= 0f && Mine.How == HowUp.None && time[Me] >= BodyRules.LiesFirst && !(Net.Duo.FriendAtSea && Now(1 - Me).Phase == DownPhase.Down);
        /// The friend lies there. / This PC's captain is near enough to them to do something about it. / How far they have got.
        internal bool FriendLies => Net.Duo.FriendAtSea && Now(1 - Me).Phase == DownPhase.Down;
        internal bool Beside => CanHelp(Links.Player);
        internal float Got => Mathf.Clamp01(got[1 - Me]);
        bool CanHelp(IPlayer p) => p != null && !Felled && !p.InWater && Net.Duo.FriendAtSea && Now(1 - Me).Phase == DownPhase.Down && Now(1 - Me).How != HowUp.Doc && Flat(Here(1 - Me) - p.Transform.position) < BodyRules.Reach - 0.2f;
        static float Flat(Vector3 d) { float up = Mathf.Abs(d.y); d.y = 0f; return up > 1.8f ? 99f : d.magnitude; }

        // ------------------------------------------------------------ this PC's captain

        /// Every blow this PC's captain gets, from wherever. What it will come to, as far as can be told from here: None if they are spared.
        public Blow Hurt(Blow blow, HurtBy by)
        {
            var p = Links.Player; if (p == null || blow == Blow.None || Felled || Over || time[Me] < BodyRules.Spared) return Blow.None;
            sea.Ask(LegDeed.Body, BodyRules.Say(blow, by)); if (blow == Blow.Limp && Mine.Limps) blow = Blow.Down;
            if (blow == Blow.Down) { guess = Guess; guessed = by; p.DropAll(); Links.Shake(0.9f, p.Transform.position); Controls.Rumble(1f, 0.8f, 0.5f); Sfx.Bark("wren", "stumble"); }
            return blow;
        }

        /// Struck by something that knocks them about as well: the shark, something that falls, a wave with a plank in it. push: m/s.
        public Blow Struck(Blow blow, HurtBy by, Vector3 push)
        {
            var p = Links.Player; var came = Hurt(blow, by); if (came == Blow.None || p == null) return came;
            if (came != Blow.Down) { Links.Shake(came == Blow.Limp ? 0.7f : 0.3f, p.Transform.position); Controls.Rumble(0.9f, 0.7f, 0.4f); }
            if (came >= Blow.Stagger && came != Blow.Down) p.Stumble(push, came == Blow.Limp ? 0.6f : 0.4f); return came;
        }

        /// Held long enough: up they get, by themselves.
        internal void WakeSelf() { if (!MayWake) return; shut = BodyRules.Shut + 0.6f; sea.Ask(LegDeed.Body, BodyRules.Say(BodyRules.Says.WakeMyself)); }
        /// This PC's captain lies on the sand where the sea has thrown them, and gets up weak: LegSea.WakeWeak.
        internal void Washed() { if (Mine.Phase != DownPhase.Up) return; shut = BodyRules.Shut + 0.6f; sea.Ask(LegDeed.Body, BodyRules.Say(BodyRules.Says.Washed)); }
        /// So much of what was in them, 0 .. 1.
        internal void Peed(float much) => sea.Ask(LegDeed.Body, BodyRules.Say(BodyRules.Says.Peed, Mathf.Clamp(Mathf.RoundToInt(much * 31f), 1, 31)));
        /// The stream comes down here, for this frame. True while it does something to the fire.
        internal bool Wets(Vector3 at, float dt)
        {
            if (sea.Fire == null || !sea.State.FireLit || (sea.Fire.World(Vector3.zero) - at).sqrMagnitude > 0.55f * 0.55f) { doused = 0f; return false; }
            doused += dt; if (doused > BodyRules.Douses && sea.State.FireWood <= BodyRules.SmallFire) { doused = -1f; sea.Ask(LegDeed.Body, BodyRules.Say(BodyRules.Says.Doused)); } return true;
        }

        // ------------------------------------------------------------ what is seen of it: for either captain, on either PC

        /// They came down from somewhere, and that was it.
        internal bool FromFall(int who) => (who == Me && guess > 0f && Now(who).Phase == DownPhase.Up ? guessed : Now(who).By) == HurtBy.Fall;
        /// What somebody who lies there or gets up is seen doing, and how far into that they are. False: they are on their own feet.
        public bool Lying(int who, out BodyAct act, out float at)
        {
            var b = Now(who); act = BodyAct.Down; at = time[who & 1]; bool own = who == Me && guess > 0f && b.Phase == DownPhase.Up; if (b.Phase == DownPhase.Up && !own) return false; if (own) { at = Guess - guess; return true; }
            float t = time[who & 1], held = Mathf.Clamp01(got[who & 1]) * BodyRules.Seconds(b.How);
            if (b.Phase == DownPhase.Down) { if (b.How == HowUp.None || b.How == HowUp.Doc) return true; return Woken(b.How, held, ref act, ref at); }
            if (b.How == HowUp.Alone || b.How == HowUp.Doc) { t -= b.How == HowUp.Alone ? BodyRules.Shut : 0f; if (t < 0f) { at = 99f; return true; } act = BodyAct.WakeAlone; at = t; return true; }
            if (t < 0.25f) return Woken(b.How, BodyRules.Seconds(b.How) + t, ref act, ref at); act = BodyAct.PulledUp; at = t - 0.25f; return true;
        }
        bool Woken(HowUp how, float held, ref BodyAct act, ref float at)
        {
            if (how == HowUp.Wet) { if (held < Lands) return true; act = BodyAct.WakeWet; at = held - Lands; return true; }
            if (how == HowUp.Salts) { if (held < 0.6f) return true; act = BodyAct.WakeWet; at = held - 0.27f; return true; }
            act = BodyAct.WakeDry; at = held; return true;
        }
        /// So long until they splutter: his hand is up just when the button may be let go. / And the stream stops this much later.
        static readonly float Lands = BodyRules.Seconds(HowUp.Wet) - 2.33f; const float Stops = 0.8f;

        /// What the one who helps is seen doing, and how far before the other they stand for it. False: nobody is being helped.
        public bool Helping(int who, out BodyAct act, out float at, out float before)
        {
            var b = Now(1 - (who & 1)); act = BodyAct.Move; at = 0f; before = 0.36f; if (b.Phase == DownPhase.Up || b.How == HowUp.None || b.How > HowUp.Salts || Now(who).Phase != DownPhase.Up || who == Me && guess > 0f) return false;
            float t = time[1 - (who & 1)], held = b.Phase == DownPhase.Down ? Mathf.Clamp01(got[1 - (who & 1)]) * BodyRules.Seconds(b.How) : BodyRules.Seconds(b.How) + t;
            if (b.Phase == DownPhase.Rising && t >= 0.25f) { act = BodyAct.PullUp; at = t - 0.25f; before = Along(PullAt, PullFar, at); return t < BodyRules.Rises(b.How); }
            if (b.How == HowUp.Wet) { float ends = Lands + Stops; act = held < ends ? BodyAct.Pee : BodyAct.PeeEnd; at = held < ends ? held : held - ends; return true; }
            act = BodyAct.ShakeSlap; at = b.How == HowUp.Dry ? held : held < 0.9f ? held : held < 1.5f ? 0.9f : held + 2.2f; before = Along(ShakeAt, ShakeFar, at); return true;
        }
        static readonly float[] PullAt = { 0.27f, 0.53f, 0.8f, 1.07f, 1.33f, 1.6f, 1.87f, 2.13f, 2.4f }, PullFar = { 0.36f, 0.45f, 0.6f, 0.6f, 0.65f, 0.79f, 0.91f, 1.07f, 1.2f }, ShakeAt = { 0.17f, 0.5f, 0.83f, 3f, 3.33f, 3.67f }, ShakeFar = { 0.36f, 0.01f, -0.33f, -0.33f, -0.01f, 0.36f };
        static float Along(float[] at, float[] far, float t) { int i = 0; while (i < at.Length && at[i] < t) i++; return i == 0 ? far[0] : i == at.Length ? far[i - 1] : Mathf.Lerp(far[i - 1], far[i], (t - at[i - 1]) / (at[i] - at[i - 1])); }

        /// At it, and near enough to the place for it to look like anything.
        internal bool AtHelp(int who, Vector3 stands, out BodyAct act, out float at)
        {
            if (!Helping(who, out act, out at, out float before)) return false; var l = Of(1 - who)?.Transform; if (l == null) return false; var d = l.position + l.forward * before - stands; d.y = 0f; return d.sqrMagnitude < 0.45f * 0.45f;
        }

        /// The stream runs, and where their face is: only while that is what wakes them.
        internal bool OnFace(int who, out Vector3 face)
        {
            face = default; if (!Helping(who, out var act, out float at, out _)) return false; var l = Of(1 - who)?.Transform; if (l == null || act == BodyAct.PeeEnd ? at > 0.13f : act != BodyAct.Pee || at < 0.53f) return false;
            if (l == null) return false; face = l.position - l.forward * 0.95f + Vector3.up * 0.16f; return true;
        }

        // ------------------------------------------------------------ whoever leads

        BodyMind Mind => sea.Leg.Voyage.Bodies;

        internal bool Keeps(in LegAsk a, int who)
        {
            if (a.Deed != LegDeed.Body) return false; var m = Mind; if (m == null) return true;
            switch (BodyRules.What(a.Which))
            {
                case BodyRules.Says.Hurt: m.Hurt(who, BodyRules.BlowOf(a.Which), BodyRules.ByOf(a.Which)); break;
                case BodyRules.Says.WakeMyself: if (m.Wake(who)) thief.Comes(who, Of(who), m); break;
                case BodyRules.Says.Peed: m.Peed(who, BodyRules.Much(a.Which) / 31f); break;
                case BodyRules.Says.Washed: m.Washed(who); break;
                case BodyRules.Says.Doused: if (sea.Fire != null && Of(who) != null && Flat(sea.Fire.World(Vector3.zero) - Here(who)) < 4f && sea.Leg.Voyage.Douse()) Sfx.PlayAt("sizzle", sea.Fire.World(Vector3.zero), 1f); break;
            }
            return true;
        }

        /// Before the voyage takes its step.
        internal void Think(in LegAsk one, in LegAsk two)
        {
            var folk = sea.Leg.Voyage.Folk; bool both = Net.Duo.FriendAtSea; Look(ref folk[0], 0, one, both); if (both) Look(ref folk[1], 1, two, true);
        }

        void Look(ref BodyWorld w, int who, in LegAsk ask, bool both)
        {
            var p = Of(who); w.Helps = w.Bag = w.Doc = w.Rests = false; w.Chill = 0f; if (p == null || p.Transform == null) return; var at = p.Transform.position;
            w.Rests = ask.Paddling || p.Velocity.sqrMagnitude < 0.2f; w.Doc = Doc(out var doc) && Flat(doc - at) < BodyRules.DocReach;
            w.Wet = ask.Hold == LegHold.WakeWet; if (!both || ask.Hold != LegHold.Wake && !w.Wet) return; var o = Of(1 - who); w.Helps = o != null && Flat(o.Transform.position - at) < BodyRules.Reach + 0.4f; w.Bag = Bag(who);
        }

        static readonly int BagNumber = ItemCatalog.All.FindIndex(d => d.Id == "docbag");
        static bool Bag(int who) { if (who == 1) return Net.Duo.FriendHolds(BagNumber); return Carries(); }
        /// This PC's captain has Doc's bag on them.
        internal static bool Carries() { var h = Links.Player?.Held; if (h != null) for (int i = 0; i < h.Count; i++) if (h[i].Id == "docbag") return true; return false; }

        /// He never goes ashore: wherever the raft is, so is he.
        static bool Doc(out Vector3 at)
        {
            at = default; var rig = CrewRig.Current; var raft = Raft.Current; if (rig == null || raft == null) return false;
            for (int i = 0; i < 3; i++) if (rig.Id(i) == "doc" && rig.Seat(i, out var seat)) { at = raft.transform.TransformPoint(seat); return true; }
            return false;
        }

        // ------------------------------------------------------------ every frame, on both PCs

        internal void Tick(float dt)
        {
            for (int who = 0; who < 2; who++) Follow(who, dt);
            var b = Mine; if (guess > 0f && ((guess -= dt) <= 0f || b.Phase != DownPhase.Up)) guess = 0f; shut = b.Phase == DownPhase.Rising ? 0f : Mathf.Max(0f, shut - dt);
            Ashore(dt); thief.Tick(dt); sea.Hurt.Follow(Mathf.Max(b.Limp, b.Weak));
            // Doc sees to whoever lies near him.
            bool doc = false; for (int who = 0; who < 2; who++) doc |= Now(who).Phase == DownPhase.Down && Now(who).How == HowUp.Doc; if (doc && cares++ % 20 == 0) CrewRig.Current?.Feels("doc", CrewAct.Work, 0.6f); if (!doc) cares = 0;
        }

        void Follow(int who, float dt)
        {
            var b = Now(who); bool news = turn[who] != b.Turn;
            if (news)
            {
                bool first = turn[who] < 0; turn[who] = b.Turn; time[who] = who == Me && guess > 0f && b.Phase == DownPhase.Down ? Guess - guess : b.Time; got[who] = b.Got; var p = Of(who);
                if (!first && b.Phase == DownPhase.Down && p != null) { Sfx.PlayAt("land", p.Transform.position, 0.7f); if (who == Me && guess <= 0f) { p.DropAll(); Links.Shake(0.4f, p.Transform.position); Controls.Rumble(0.7f, 0.5f, 0.5f); } }
                if (!first && b.Phase == DownPhase.Rising && who == Me) Controls.Rumble(0.2f, 0.4f, 0.2f);
            }
            float was = time[who]; time[who] += dt; if (Mathf.Abs(b.Time - time[who]) > 0.6f && b.Time < 59f) time[who] = b.Time;
            // On the guest's PC the word comes a few times a second, and a little late: it goes on by itself in between.
            if (b.Phase != DownPhase.Down || b.How == HowUp.None) got[who] = 0f; else { got[who] = Mathf.Min(1.05f, got[who] + dt / BodyRules.Seconds(b.How)); if (Mathf.Abs(b.Got - got[who]) > 0.12f || sea.Leg.Leads) got[who] = b.Got; }
            Heard(who, b, was, time[who], dt);
        }

        /// Two things only: a dry throat, and coming round.
        void Heard(int who, in BodyNow b, float was, float now, float dt)
        {
            var p = Of(who); if (p == null || p.Transform == null) return; var mouth = p.Transform.position + Vector3.up * 1.4f; float loud = who == Me ? 0.7f : 0.45f; bool At(float t) => was < t && now >= t;
            if (b.Phase == DownPhase.Down && b.How == HowUp.Dry) { float held = got[who] * BodyRules.Seconds(HowUp.Dry), before = held - dt; if (before < 2.37f && held >= 2.37f || before < 2.73f && held >= 2.73f) Sfx.PlayAt("clap", p.Transform.position + Vector3.up * 0.3f, 0.6f); }
            if (b.Phase == DownPhase.Rising)
            {
                float from = b.How == HowUp.Alone ? BodyRules.Shut : 0f; bool alone = b.How == HowUp.Alone || b.How == HowUp.Doc;
                if (alone && (At(from + 1.07f) || At(from + 1.53f)) || !alone && At(0.05f)) Sfx.PlayAt("cough", p.Transform.position + Vector3.up * 0.4f, loud);
            }
            float every = b.Phase == DownPhase.Up ? BodyRules.Rasps(b) : 0f; if (every <= 0f || p.InWater) { rasp[who] = 2.5f; return; }
            if ((rasp[who] -= dt) > 0f) return; rasp[who] = every * (0.8f + 0.5f * Hash.Unit(Hash.Mix((uint)(now * 10f) + 1u, (uint)who + 7u))); Sfx.PlayAt("breath_dry", mouth, loud);
        }

        /// Nobody lies there and drowns: the water carries them in, to the raft or to the sand, whichever is nearer.
        void Ashore(float dt)
        {
            var p = Links.Player; if (p == null || !Lies || !p.InWater) { sinking = 0f; return; }
            if ((sinking += dt) < Sinks) return; sinking = 0f; shut = 0.4f; p.Teleport(Land(p.Transform.position), p.Transform.eulerAngles.y);
        }

        Vector3 Land(Vector3 from)
        {
            var raft = Raft.Current; var t = sea.Island.transform; var l = t.InverseTransformPoint(from); var shape = sea.Plan.Shape; float edge = sea.Plan.Island.Radius, off = Mathf.Sqrt(l.x * l.x + l.z * l.z);
            float board = raft != null && raft.gameObject.activeInHierarchy ? Flat(new Vector3(raft.transform.position.x - from.x, 0f, raft.transform.position.z - from.z)) : float.MaxValue;
            var there = raft != null ? raft.transform.TransformPoint(new Vector3(0f, 0.05f, Me == 0 ? 0.35f : -0.45f)) : from; if (off - edge > board) return there;
            for (float r = 1f; r < Mathf.Min(board, 90f); r += 1.5f) for (int k = 0; k < 16; k++)
            {
                float a = k * Mathf.PI / 8f, x = l.x + Mathf.Sin(a) * r, z = l.z + Mathf.Cos(a) * r; if (x * x + z * z > edge * edge) continue; float h = shape.Height(x, z); if (h < 0.35f || h > 1.3f || shape.Slope(x, z) > 20f) continue;
                if (sea.Leg.Shore != null && sea.Leg.Shore.Ready && !sea.Leg.Shore.Reached(x, z)) continue; return t.TransformPoint(new Vector3(x, h + 0.05f, z));
            }
            return there;
        }
    }
}
