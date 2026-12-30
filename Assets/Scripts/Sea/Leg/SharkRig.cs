using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>
    /// The shark in the world. Whoever leads minds it here; every PC shows it, judges its own captain's blows and its own captain's bites, and says so.
    /// </summary>
    sealed class SharkRig
    {
        /// The nose is this far ahead of the middle of the body, and its back this far above it.
        const float Nose = 2.275f, Back = 0.62f;
        const float Flung = 4.6f, Afloat = 4f;
        /// How steeply the raft dips under it: a quarter of a metre at that edge.
        const float Dip = 0.14f;

        readonly LegSea sea; readonly LegShark mind; readonly SharkBody body; SharkLife kept;
        float aground, turned; int soon = -1, struck = -1, bitten = -1, scrapes, wounds, told = -1; SharkDid did; SharkPhase was; bool low;
        static int Me => Net.Duo.Me;
        ref SharkState State => ref sea.State.Shark;

        internal SharkRig(LegSea s)
        {
            sea = s; body = new SharkBody(s.transform);
            if (s.Leg.Leads) { mind = new LegShark(s.Plan.Seed, SharkMemory.Load()); Keep(); }
            Swing.Threat = Threat; Swing.Struck = Struck;
            s.Thing("Haul it in", () => body.At + Vector3.up * 0.6f, 3.2f, p => State.Phase == SharkPhase.Dead && LegSea.OnRaft, null).Hold(s.HaulShark, () => State.Hauled);
            Remember();
        }

        internal void End() { if (Swing.Threat == Threat) Swing.Threat = null; if (Swing.Struck == Struck) Swing.Struck = null; Audio.Shark.Off(); SharkWater.Clear(); if (Raft.Current != null) Raft.Current.Hangs = default; foreach (var c in cracks) if (c != null) Object.Destroy(c); }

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
            ref var s = ref sea.State; var raft = Raft.Current; if (raft == null) return;
            Look(0, Links.Player, one, raft.transform); Look(1, Net.Duo.FriendAtSea ? Net.Duo.Friend : null, two, raft.transform);
            mind.Loot.Clear(); if (mind.State.Comes) Lay(raft.transform);
            if (s.Aground) aground += dt; else { if (aground > 5f) mind.PushedOff(); aground = 0f; }
            if (sea.Angling != null && sea.Angling.Splashing()) mind.Lure(dt);
            mind.Step(s.Time, dt, s.At, s.Heading, s.Aground, Chart2.Dist(s.At, sea.Plan.Island.At) - sea.Plan.Island.Radius);
            var d = mind.Did(out int which); if (d == SharkDid.Took) DragOff(which, raft); else if (d == SharkDid.Hauled) sea.Leg.Voyage.Meat(which);
            sea.Leg.Voyage.SharkNow = s.Shark = mind.State; Keep();
        }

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
            ref var s = ref State; var raft = Raft.Current; var me = Links.Player; if (raft == null) return;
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
            raft.Hangs = SharkRules.Out(s.Edge) * (Dip * SharkRules.Up(s, sea.State.Time));
            if (s.Low && !low) Sfx.PlayAt("splash_small", body.At, 0.8f); low = s.Low; // it has ducked
            if ((was == SharkPhase.Rush || was == SharkPhase.Hold) && !s.Comes && s.Phase != SharkPhase.None && (struck == s.Go || s.Wounds > wounds || s.Scrapes != scrapes))
            {
                bool cut = s.Wounds > wounds; var at = body.At; at.y = sea.SeaAt(at); Sfx.PlayAt("splash_big", at, cut ? 1f : 0.6f); raft.Knock(SharkRules.Out(s.Edge) * (cut ? -0.7f : -0.4f));
            }
            did = s.Did; scrapes = s.Scrapes; wounds = s.Wounds; was = s.Phase;
            body.Show(sea, s, raft.transform, Before, dt); Sound(s, dt); Cracks(raft, s.Cracks);
            if (s.Phase == SharkPhase.None) SharkWater.Clear(); else SharkWater.Show(s, sea.State.Time, body.At, s.Heading, body.Low);
        }

        // Boards it has cracked: a dark split across them, only to look at. The same ones on both PCs.
        readonly GameObject[] cracks = new GameObject[3];
        void Cracks(Raft raft, int many)
        {
            for (int i = 0; i < cracks.Length; i++)
            {
                if (cracks[i] != null || i >= many) continue;
                float a = Hash.Unit(Hash.Mix(sea.State.Seed, 0xC4Au + (uint)i)), b = Hash.Unit(Hash.Mix(sea.State.Seed, 0xC5Au + (uint)i));
                cracks[i] = Art.Spawn("raft_crack", raft.transform, new Vector3(0.9f, 0.012f, 0.05f), new Color(0.16f, 0.1f, 0.07f)); cracks[i].transform.localPosition = new Vector3((a - 0.5f) * 2.2f, 0.012f, (b - 0.5f) * 1.9f); cracks[i].transform.localRotation = Quaternion.Euler(0f, 60f * a - 30f, 0f);
            }
        }

        void Bump(Raft raft, in SharkState s)
        {
            float left = Before; if (left <= 0f) return; var o = SharkRules.Out(s.Edge); var h = ShipLayout.RaftSize * 0.5f;
            raft.Knock(o); if (LegSea.OnRaft) { Links.Shake(0.35f, raft.transform.position); Controls.Rumble(0.5f, 0.3f, 0.25f); }
            Audio.Shark.Bites(new Vector3(o.x * h.x, 0f, o.y * h.y), left);
        }

        void Sound(in SharkState s, float dt)
        {
            turned = s.Phase == told_ ? turned + dt : 0f; told_ = s.Phase; if (s.Phase == SharkPhase.None || s.Phase == SharkPhase.Leaving && turned > 1.5f) return;
            var p = s.Phase == SharkPhase.Fin ? Audio.SharkPhase.Fin : s.Phase == SharkPhase.Rush ? Audio.SharkPhase.Rush : s.Phase == SharkPhase.Hold ? Audio.SharkPhase.Hold : s.Phase == SharkPhase.Swimmer ? Audio.SharkPhase.Swimmer : s.Phase == SharkPhase.Dead ? Audio.SharkPhase.Dead : Audio.SharkPhase.Under;
            float k = s.Phase == SharkPhase.Rush ? 1f - Before / SharkRules.RushSeconds : s.Phase == SharkPhase.Hold ? -Before / SharkRules.HoldSeconds : s.Phase == SharkPhase.Dead ? s.Hauled : turned / 10f;
            Audio.Shark.Tell(p, body.Fin, Mathf.Clamp01(k));
        }
        SharkPhase told_;

        // ------------------------------------------------------------ what is seen of it

        /// A plain shape that is where it should be and does what it should, until the model is there.
        sealed class SharkBody
        {
            static readonly Color Slate = new Color(0.17f, 0.21f, 0.24f), Pale = new Color(0.55f, 0.56f, 0.52f), Raw = new Color(0.42f, 0.2f, 0.2f);
            readonly Transform root, turn; readonly GameObject whole, torn; readonly GameObject[] marks = new GameObject[8], healed = new GameObject[8]; float depth = 3f, roll, up, high; bool shown;
            /// Thrown back it takes this long to be under, so that one sees the blow.
            const float Sinks = 0.8f;
            internal Vector3 At { get; private set; }
            /// From the surface down to its back. Below zero: out of the water.
            internal float Low { get; private set; }
            internal Vector3 Fin => At + root.rotation * new Vector3(0f, 0.9f, -0.2f);

            internal SharkBody(Transform under)
            {
                root = new GameObject("shark").transform; root.SetParent(under, false); turn = new GameObject("turn").transform; turn.SetParent(root, false);
                Box("body", new Vector3(0f, 0f, 0.3f), new Vector3(1.45f, 1.15f, 3.7f), Slate); Box("tail", new Vector3(0f, 0.2f, -2.1f), new Vector3(0.12f, 1.3f, 0.7f), Slate); Box("belly", new Vector3(0f, -0.5f, 0.3f), new Vector3(1.2f, 0.3f, 3.2f), Pale);
                whole = Box("fin", new Vector3(0f, 1f, -0.2f), new Vector3(0.12f, 0.95f, 0.8f), Slate); torn = Box("torn fin", new Vector3(0f, 0.85f, -0.05f), new Vector3(0.12f, 0.6f, 0.5f), Slate);
                // Wounds, then scrapes: raw while that visit lasts, and pale from the next one on.
                for (int i = 0; i < marks.Length; i++)
                {
                    float s = i % 2 == 0 ? 1f : -1f; var at = i == 0 ? new Vector3(0.7f, 0.2f, 0.6f) : i == 1 ? new Vector3(0f, 1.1f, -0.45f) : new Vector3(0.71f * s, 0.05f + 0.12f * (i % 3), 1.4f - 0.45f * i); var size = i == 0 ? new Vector3(0.1f, 0.12f, 1.2f) : i == 1 ? new Vector3(0.1f, 0.12f, 0.3f) : new Vector3(0.08f, 0.06f, 0.35f);
                    marks[i] = Box("mark", at, size, Raw); healed[i] = Box("scar", at, size, Pale);
                }
                root.gameObject.SetActive(false);
            }

            GameObject Box(string name, Vector3 at, Vector3 size, Color c) => Art.Spawn("shark_" + name.Replace(' ', '_'), turn, size, c, at);

            static float Depth(SharkPhase p, float t) => p == SharkPhase.Fin || p == SharkPhase.Swimmer ? 0.35f : p == SharkPhase.Under ? 2.2f : p == SharkPhase.Bump ? 1.6f : p == SharkPhase.Rush ? 0.5f : p == SharkPhase.Hold ? 0f : p == SharkPhase.Turn ? 1.8f : p == SharkPhase.Dead ? -0.1f : 3f;

            internal void Show(LegSea sea, in SharkState s, Transform raft, float before, float dt)
            {
                bool on = s.Phase != SharkPhase.None; if (on != shown) { shown = on; root.gameObject.SetActive(on); depth = s.Phase == SharkPhase.Dead ? 0f : 1.5f; roll = s.Phase == SharkPhase.Dead ? 1f : 0f; up = 0f; }
                if (!on) return;
                depth += (Depth(s.Phase, 0f) - depth) * (1f - Mathf.Exp(-(s.Phase == SharkPhase.Rush || s.Phase == SharkPhase.Hold ? 9f : 2.2f) * dt)); roll = Mathf.MoveTowards(roll, s.Phase == SharkPhase.Dead ? 1f : 0f, dt * 0.6f); up = s.Comes && !s.Low ? SharkRules.Up(before) : Mathf.MoveTowards(up, 0f, dt / Sinks);
                // Up, everything goes by its nose: in over the edge, as high above the deck as it is there, on both PCs. The rest of it hangs down from that into the sea.
                float steep = SharkRules.Steep * up, way = s.Heading + (s.Comes && !s.Low ? SharkRules.Shake(before) : 0f), level = Mathf.Cos(steep * Mathf.Deg2Rad); var d = Chart2.Dir(way); var at = sea.Plan.World(s.At - d * (Nose * level)); float top = sea.SeaAt(at);
                if (s.Comes) { var o = SharkRules.Coming(s.Edge, Mathf.Min(before, 0f), s.Low); high = raft.TransformPoint(new Vector3(o.x, 0f, o.y)).y + SharkRules.High - Nose * Mathf.Sin(SharkRules.Steep * Mathf.Deg2Rad) - top; }
                at.y = top + Mathf.Lerp(-depth - Back, high, up); At = at; Low = top - at.y - Back;
                root.SetPositionAndRotation(at, Quaternion.Euler(-steep, way, 0f)); turn.localRotation = Quaternion.Euler(0f, 0f, 160f * Mathf.SmoothStep(0f, 1f, roll) + (s.Wounds == 2 && s.Phase != SharkPhase.Dead ? 9f : 0f));
                Set(whole, s.Wounds < 2); Set(torn, s.Wounds >= 2);
                for (int i = 0; i < marks.Length; i++) { bool has = i < 2 ? s.Wounds > i : (s.Scrapes >> i - 2 & 1) != 0, fresh = Fresh(s, i); Set(marks[i], has && fresh); Set(healed[i], has && !fresh); }
            }

            /// The first two bits are the wounds, the other six the scrapes.
            static bool Fresh(in SharkState s, int i) => (s.Fresh >> i & 1) != 0;
            static void Set(GameObject g, bool on) { if (g.activeSelf != on) g.SetActive(on); }
        }
    }
}
