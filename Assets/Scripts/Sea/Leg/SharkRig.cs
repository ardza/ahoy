using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>
    /// The shark in the world. Whoever leads minds it here; every PC shows it, judges its own captain's blows and its own captain's bites, and says so.
    /// </summary>
    sealed class SharkRig
    {
        const float Flung = 4.6f, Afloat = 4f;
        /// How steeply the raft dips under it: a quarter of a metre at that edge.
        const float Dip = 0.14f;

        readonly LegSea sea; readonly LegShark mind; readonly SharkBody body; SharkLife kept;
        float aground, turned; int soon = -1, again = 0, struck = -1, bitten = -1, scrapes, wounds, told = -1; SharkDid did; SharkPhase was; bool low;
        static int Me => Net.Duo.Me;
        ref SharkState State => ref sea.State.Shark;

        internal SharkRig(LegSea s)
        {
            sea = s; body = new SharkBody(s.transform);
            if (s.Leg.Leads) { mind = new LegShark(s.Plan.Seed, SharkMemory.Load()) { Wear = s.State.Wear }; Keep(); }
            Swing.Threat = Threat; Swing.Struck = Struck;
            s.Thing("Haul it in", () => body.At + Vector3.up * 0.6f, 3.2f, p => State.Phase == SharkPhase.Dead && LegSea.OnRaft, null).Hold(s.HaulShark, () => State.Hauled);
            Remember();
        }

        internal void End() { if (Swing.Threat == Threat) Swing.Threat = null; if (Swing.Struck == Struck) Swing.Struck = null; Audio.Shark.Off(); SharkWater.Clear(); body.End(); if (Raft.Current != null) Raft.Current.Hangs = default; }

        void Remember() { ref var s = ref State; did = s.Did; scrapes = s.Scrapes; wounds = s.Wounds; was = s.Phase; }

        // ------------------------------------------------------------ whoever leads

        /// Asks that are for the shark. True: seen to.
        internal bool Keeps(in LegAsk a, int who)
        {
            if (a.Deed != LegDeed.Strike && a.Deed != LegDeed.Bitten) return false;
            if (mind != null) { if (a.Deed == LegDeed.Strike && (a.Which & 7) == SharkRules.SoonHit) mind.TooSoon(SharkRules.BlowGo(a.Which)); else if (a.Deed == LegDeed.Strike) mind.Struck(SharkRules.BlowWith(a.Which), SharkRules.BlowGo(a.Which)); else if (SharkRules.BlowGo(a.Which) == (mind.State.Go & 31)) mind.Bitten(who); }
            return true;
        }

        /// Whoever leads, after the raft has moved.
        internal void Think(in LegAsk one, in LegAsk two, float dt)
        {
            ref var s = ref sea.State; var raft = Raft.Current; if (raft == null) { mind.NoRaft(dt); sea.Leg.Voyage.SharkNow = s.Shark = mind.State; mind.Wear = default; return; }
            Look(0, Links.Player, one, raft.transform); Look(1, Net.Duo.FriendAtSea ? Net.Duo.Friend : null, two, raft.transform);
            mind.Loot.Clear(); if (mind.State.Comes) Lay(raft.transform);
            if (s.Aground) aground += dt; else { if (aground > 5f) mind.PushedOff(); aground = 0f; }
            if (sea.Angling != null && sea.Angling.Splashing()) mind.Lure(dt);
            mind.Bait = s.Rigs.Baited; mind.Wear = sea.Leg.Voyage.WearSeen;
            mind.Step(s.Time, dt, s.At, s.Heading, s.Aground, sea.Plan.Island.Off(s.At));
            if (mind.Bait != s.Rigs.Baited) sea.Making?.BaitTaken();
            var d = mind.Did(out int which); if (d == SharkDid.Took) DragOff(which, raft); else if (d == SharkDid.Hauled) sea.Leg.Voyage.Meat(which);
            sea.Leg.Voyage.SharkNow = s.Shark = mind.State; sea.Leg.Voyage.Gnawed(mind.Wear); s.Wear = sea.Leg.Voyage.WearNow; Keep();
        }

        internal void Mended(int place) { if (mind != null) mind.Wear[place] = WearStage.None; }

        void Keep() { var l = mind.Life; if (l.Equals(kept)) return; kept = l; SharkMemory.Save(l); }

        void Look(int who, IPlayer p, in LegAsk a, Transform raft)
        {
            ref var c = ref mind.Captain(who); c = default; if (p == null || p.Transform == null) return;
            var at = p.Transform.position; var l = raft.InverseTransformPoint(at);
            c.Here = true; c.Aboard = a.Aboard; c.At = sea.Plan.OnChart(at); c.OnRaft = new Vector2(l.x, l.z); c.Swims = p.InWater && Deep(at); c.Hauls = a.Hold == LegHold.Haul;
        }

        bool Deep(Vector3 world)
        {
            var l = sea.Island.transform.InverseTransformPoint(world); float r = sea.Plan.Island.Radius;
            return l.x * l.x + l.z * l.z > r * r || sea.Plan.Shape.Height(l.x, l.z) < -SharkRules.Deep;
        }

        /// What it could drag off. Never the oar, the Bell, or anything to eat or drink.
        void Lay(Transform raft)
        {
            var live = ItemSpawner.Live;
            for (int i = 0; i < live.Count; i++)
            {
                var it = live[i]; if (it == null || !it.Aboard || it.Number < 0) continue; var l = raft.InverseTransformPoint(it.transform.position); var id = it.Def.Id;
                mind.Loot.Add(new SharkLoot { Number = it.Number, OnRaft = new Vector2(l.x, l.z), Kept = id == "oar" || id == "bell" || id == "water" || id == "hardtack" || id == "limes" || id == "pole" || id == "hooks" });
            }
        }

        void DragOff(int number, Raft raft)
        {
            ItemObject it = null; var live = ItemSpawner.Live; for (int i = 0; i < live.Count; i++) if (live[i] != null && live[i].Number == number && live[i].Aboard) it = live[i];
            if (it == null) return;
            var out_ = Outward(raft.transform); var at = it.transform.position; at += out_ * (Afloat + SharkRules.FromEdge(OnBoards(at, raft.transform), State.Edge)); at.y = sea.SeaAt(at) + 0.1f; var rot = it.transform.rotation;
            raft.GiveUp(it); Raft.LetLoose(it, at, rot); it.Body.linearVelocity = out_ * 1.5f; Net.Duo.WashUp(number, at, rot);
        }

        static Vector2 OnBoards(Vector3 world, Transform raft) { var l = raft.InverseTransformPoint(world); return new Vector2(l.x, l.z); }
        /// Away from the raft at the side it comes at, level.
        Vector3 Outward(Transform raft) { var o = SharkRules.Out(State.Edge); var w = raft.TransformDirection(new Vector3(o.x, 0f, o.y)); w.y = 0f; return w.normalized; }

        // ------------------------------------------------------------ this PC's captain

        float Before => State.BiteAt - sea.State.Time;

        bool Threat() => State.Comes && LegSea.OnRaft && struck != State.Go && Before > -SharkRules.HangSeconds;

        /// Did that hit it? Once for every blow, whatever it was struck at.
        bool Struck(ItemObject with, Vector3 from, Vector3 faces)
        {
            ref var s = ref State; var raft = Raft.Current; if (raft == null || struck == s.Go) return false;
            var hit = SharkRules.With(with != null ? with.Def.Id : null); var out_ = raft.transform.InverseTransformDirection(faces); bool lands;
            if (s.Phase == SharkPhase.Swimmer) lands = SharkRules.Passes(hit, s, sea.Plan.OnChart(from));
            else
            {
                if (!s.Comes || !LegSea.OnRaft) return false;
                lands = SharkRules.Lands(hit, s, Before, OnBoards(from, raft.transform), new Vector2(out_.x, out_.z));
                if (!lands && soon != s.Go && SharkRules.TooSoon(hit, s, Before, OnBoards(from, raft.transform))) { soon = s.Go; sea.Ask(LegDeed.Strike, SharkRules.Blow((SharkHit)SharkRules.SoonHit, s.Go)); }
            }
            if (!lands) return false;
            struck = s.Go; sea.Ask(LegDeed.Strike, SharkRules.Blow(hit, s.Go)); Heard(SharkRules.Wounds(hit)); return true;
        }

        void Heard(bool blade) => Audio.Shark.Struck(blade, body.At + Vector3.up * 0.3f);

        // ------------------------------------------------------------ every PC, every frame

        internal void Show(float dt)
        {
            ref var s = ref State; var raft = Raft.Current; var me = Links.Player;
            // Nothing left to come for: it is seen to go.
            if (raft == null) { if (s.Comes) return; was = s.Phase; did = s.Did; scrapes = s.Scrapes; wounds = s.Wounds; low = s.Low; again = 0; body.Show(sea, s, null, Before, dt); if (s.Phase == SharkPhase.None) SharkWater.Clear(); else SharkWater.Show(s, sea.State.Time, body.At, s.Heading, body.Low); return; }
            if (s.Comes && told != s.Go) { told = s.Go; Bump(raft, s); }
            if (s.Phase == SharkPhase.Rush && was != SharkPhase.Rush && LegSea.OnRaft) Captain.Instance.CancelCargo();
            // The friend's blow is heard here when the host has counted it.
            if ((s.Wounds > wounds || s.Scrapes != scrapes && s.Scrapes > scrapes) && struck != s.Go) Heard(s.Wounds > wounds);
            if (s.Phase == SharkPhase.Dead && was != SharkPhase.Dead) Sfx.PlayAt("shark_roll", body.At, 1f);
            if (s.Phase == SharkPhase.Leaving && was != SharkPhase.Leaving) { Sfx.PlayAt("shark_tail", body.At, 1f); if (struck != s.Go && s.Wounds == wounds && s.Scrapes == scrapes) Audio.Shark.Off(); }
            if (s.Did != did && s.Did == SharkDid.KnockedIn && s.Whom == Me && LegSea.OnRaft) Captain.Instance.KnockIn(Outward(raft.transform) * Flung);
            if (s.Did != did && s.Did == SharkDid.Took) Sfx.PlayAt("splash_big", body.At, 0.7f);
            if (me != null && bitten != s.Go && me.InWater && SharkRules.Bites(s, Me, sea.Plan.OnChart(me.Transform.position)))
            {
                bitten = s.Go; sea.Ask(LegDeed.Bitten, SharkRules.Blow(0, s.Go)); sea.Bitten(Chart2.Dir(s.Heading));
            }
            // It hangs on that side and she dips; hit, it falls back into the sea and she swings up again.
            raft.Hangs = Towards(s) * (Dip * SharkRules.Up(s, sea.State.Time));
            if (s.Low && !low) Sfx.PlayAt("splash_small", body.At, 0.8f); low = s.Low; // it has ducked
            if ((was == SharkPhase.Rush || was == SharkPhase.Hold) && !s.Comes && s.Phase != SharkPhase.None && (struck == s.Go || s.Wounds > wounds || s.Scrapes != scrapes))
            {
                bool cut = s.Wounds > wounds; var at = body.At; at.y = sea.SeaAt(at); Sfx.PlayAt("splash_big", at, cut ? 1f : 0.6f); raft.Knock(Towards(s) * (cut ? -0.7f : -0.4f));
            }
            // Hanging there it lets go and bites again, twice: the raft feels it.
            if (s.Phase != SharkPhase.Hold || s.Low || was != SharkPhase.Hold) again = 0;
            else if (again < SharkRules.Rebites.Length && Before <= -SharkRules.Rebites[again])
            {
                again++; var o = SharkRules.Spot(s.Edge, s.Along); raft.Knock(Towards(s), 0.3f); Sfx.PlayAt("shark_wood", raft.transform.TransformPoint(new Vector3(o.x, 0f, o.y)), 0.8f);
                if (LegSea.OnRaft) { Links.Shake(0.15f, raft.transform.position); Controls.Rumble(0.25f, 0.15f, 0.12f); }
            }
            did = s.Did; scrapes = s.Scrapes; wounds = s.Wounds; was = s.Phase;
            body.Show(sea, s, raft.transform, Before, dt); Sound(s, dt);
            if (s.Phase == SharkPhase.None) SharkWater.Clear(); else SharkWater.Show(s, sea.State.Time, body.At, s.Heading, body.Low);
        }

        /// How she heels when it is at that place: towards the edge, and a little towards the corner it is nearer to.
        static Vector2 Towards(in SharkState s) { var h = RaftNow.Deck * 0.5f; var o = SharkRules.Spot(s.Edge, s.Along); return new Vector2(o.x / h.x, o.y / h.y); }

        void Bump(Raft raft, in SharkState s)
        {
            float left = Before; if (left <= 0f) return; var o = SharkRules.Spot(s.Edge, s.Along);
            raft.Knock(Towards(s)); if (LegSea.OnRaft) { Links.Shake(0.35f, raft.transform.position); Controls.Rumble(0.5f, 0.3f, 0.25f); }
            Audio.Shark.Bites(new Vector3(o.x, 0f, o.y), left);
        }

        void Sound(in SharkState s, float dt)
        {
            turned = s.Phase == told_ ? turned + dt : 0f; told_ = s.Phase; if (s.Phase == SharkPhase.None || s.Phase == SharkPhase.Leaving && turned > 1.5f) return;
            var p = s.Phase == SharkPhase.Fin ? Audio.SharkPhase.Fin : s.Phase == SharkPhase.Rush ? Audio.SharkPhase.Rush : s.Phase == SharkPhase.Hold ? Audio.SharkPhase.Hold : s.Phase == SharkPhase.Swimmer ? Audio.SharkPhase.Swimmer : s.Phase == SharkPhase.Dead ? Audio.SharkPhase.Dead : Audio.SharkPhase.Under;
            float k = s.Phase == SharkPhase.Rush ? 1f - Before / SharkRules.RushSeconds : s.Phase == SharkPhase.Hold ? -Before / SharkRules.HoldSeconds : s.Phase == SharkPhase.Dead ? s.Hauled : turned / 10f;
            Audio.Shark.Tell(p, body.Fin, Mathf.Clamp01(k));
        }
        SharkPhase told_;
    }
}
