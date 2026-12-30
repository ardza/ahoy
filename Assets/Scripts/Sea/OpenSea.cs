using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// The raft as the open sea needs it. Whoever owns the raft object supplies this.
    public interface ISeaRaft
    {
        /// Put the raft here. ride: 0 bare, 1 evenly laden, 2 and over deep in the water, for how she sits and rolls.
        void Place(Vector3 at, float heading, float ride, bool aground);
    }

    /// <summary>
    /// The one way in. Nothing here runs unless Enabled is set and Begin is called after the leap: the first playable never touches it.
    /// Holds the voyage, steps it, and keeps islands and finds in the world around the raft. World x, z are the chart's own.
    /// </summary>
    public sealed class OpenSea : MonoBehaviour
    {
        /// Off until the raft phase is wired in.
        public static bool Enabled = AtStart;
        /// The switch: true puts "Set sail" on the haul screen.
        const bool AtStart = true;
        /// More to do ashore, each part once it is finished: for one captain, and for two once the friend's PC shows it too.
        public static LegMore Alone = AloneAtStart, ForTwo = ForTwoAtStart;
        /// Past the first island there is a second one to sail on to. Not on until it has been seen in the game.
        public static bool SailOn = SailOnAtStart; const bool SailOnAtStart = false;
        const LegMore AloneAtStart = LegMore.WashedUp | LegMore.Cairns | LegMore.Crew | LegMore.Fire | LegMore.Crabs | LegMore.Shark, ForTwoAtStart = AloneAtStart;
        public static OpenSea Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Enabled = AtStart; Alone = AloneAtStart; ForTwo = ForTwoAtStart; SailOn = SailOnAtStart; Current = null; }

        public Voyage Voyage { get; private set; }
        public FirstDay Lessons { get; private set; }
        /// Read once a step. Whoever owns input fills it in.
        public Func<VoyageHands> Hands = () => default;
        /// At the first safe moment after each dawn, with the text to store.
        public event Action<string> SaveReady;

        /// Longest time spent building land in one frame, in milliseconds.
        public const double BuildMs = 2.0;
        const float StepLength = 0.02f, IslandsWithin = 700f, FindsWithin = 340f;

        ISeaRaft raft; float owed, look; int savedDay;
        readonly Dictionary<long, IslandView> islands = new Dictionary<long, IslandView>();
        readonly Dictionary<long, FindView> finds = new Dictionary<long, FindView>();
        readonly List<long> gone = new List<long>(); readonly HashSet<long> wanted = new HashSet<long>();
        readonly Stopwatch clock = new Stopwatch();

        /// <summary>Start after the leap. haul and left are item ids: what is on the raft, and what went down. Null if the open sea is switched off.</summary>
        public static OpenSea Begin(uint seed, IEnumerable<string> haul, IEnumerable<string> left, IEnumerable<string> crew, ISeaRaft raft, int lessonsDone = 0) =>
            Enabled ? Open(new Voyage(seed, haul, left, crew), raft, lessonsDone) : null;

        /// Carry on from a dawn save. Null if switched off, or if the text cannot be read: offer a new voyage instead.
        public static OpenSea Continue(string save, ISeaRaft raft, int lessonsDone = 0)
        {
            var v = Enabled ? Voyage.Resume(save) : null; return v == null ? null : Open(v, raft, lessonsDone);
        }

        static OpenSea Open(Voyage v, ISeaRaft raft, int lessonsDone)
        {
            if (Current != null) Current.End();
            var s = new GameObject("Open sea").AddComponent<OpenSea>(); s.Voyage = v; s.raft = raft; s.Lessons = new FirstDay(lessonsDone); s.savedDay = v.Clock.Day; Current = s; return s;
        }

        public void End() { if (Current == this) Current = null; Destroy(gameObject); }

        void OnEnable() => Run.Restarting += End;
        void OnDisable() => Run.Restarting -= End;

        void Update()
        {
            if (Voyage == null) return;
            clock.Restart();
            if (!Run.Paused && !Voyage.Over)
            {
                owed = Mathf.Min(owed + Time.deltaTime, 0.1f);
                while (owed >= StepLength)
                {
                    var h = Hands(); // a stroke is one step long: input clears it once read
                    owed -= StepLength; Voyage.Step(StepLength, h); Lessons.Step(StepLength, Voyage);
                }
                if (Voyage.Clock.Day > savedDay && Voyage.CanSave) { savedDay = Voyage.Clock.Day; SaveReady?.Invoke(Voyage.Save()); }
            }
            var at = Voyage.Nav.At;
            raft?.Place(new Vector3(at.x, Voyage.Nav.Aground ? Voyage.Chart.Ground(at) + RaftNav.DraughtOf(Voyage.Ride) : SeaAt(at), at.y), Voyage.Nav.Heading, Voyage.Ride, Voyage.Nav.Aground);
            look -= Time.deltaTime; if (look <= 0f) { look = 0.5f; LookRound(at); }
            foreach (var f in finds) f.Value.Move(this);
            // The nearest land first, and never more than its share of the frame.
            IslandView first = null; float best = 1e9f;
            foreach (var i in islands) { float d = Chart2.Dist(i.Value.Find.At, at) - i.Value.Find.Radius; if (d < best) { best = d; first = i.Value; } }
            if (first != null && !first.Work(clock, BuildMs)) foreach (var i in islands) if (i.Value != first && i.Value.Work(clock, BuildMs)) break;
        }

        /// Height of the sea surface here: the tide and the same waves the water is drawn with.
        public float SeaAt(Vector2 p) => Voyage.Clock.Tide + ShipMotion.WaveHeight(p.x, p.y, Time.time);

        void LookRound(Vector2 at)
        {
            wanted.Clear(); bool started = false;
            foreach (var f in Voyage.Around(IslandsWithin))
            {
                float d = Chart2.Dist(f.At, at);
                if (f.IsIsland)
                {
                    wanted.Add(f.Id);
                    if (!islands.TryGetValue(f.Id, out var v)) { var shape = Voyage.Chart.ShapeSoon(f); if (started || shape == null) continue; started = true; islands[f.Id] = v = IslandView.Create(f, shape, transform); } // one new one at a time
                    v.Watch(d);
                }
                else if (d < FindsWithin && !Voyage.Finished(f)) { wanted.Add(f.Id); if (!finds.ContainsKey(f.Id)) finds[f.Id] = new FindView(f, Voyage.MemoryOf(f), transform); }
            }
            gone.Clear(); foreach (var i in islands) if (!wanted.Contains(i.Key) && Chart2.Dist(i.Value.Find.At, at) > IslandsWithin + 60f) gone.Add(i.Key);
            foreach (var k in gone) { Destroy(islands[k].gameObject); islands.Remove(k); }
            gone.Clear(); foreach (var f in finds) if (!wanted.Contains(f.Key)) gone.Add(f.Key);
            foreach (var k in gone) { finds[k].Drop(); finds.Remove(k); }
        }

        /// A find that is not an island: models by name, riding the swell. Leavings are one object for each piece.
        sealed class FindView
        {
            readonly Find find; readonly GameObject root; readonly DriftSite layout; readonly List<Transform> pieces = new List<Transform>();
            readonly List<Material> paints = new List<Material>();

            public FindView(Find f, int memory, Transform parent)
            {
                find = f; root = new GameObject(f.Kind.ToString()); root.transform.SetParent(parent, false);
                if (f.Kind == FindKind.Leavings)
                {
                    layout = new DriftSite(f, memory);
                    foreach (var p in layout.Pieces) pieces.Add(Make(PieceModel(p.Loot.Id), new Vector3(0.7f, 0.6f, 0.9f), new Color(0.55f, 0.38f, 0.24f)));
                }
                else if (f.Kind != FindKind.FogBank) pieces.Add(Make(Model(f), f.Kind == FindKind.Whale ? new Vector3(3f, 1.8f, 11f) : f.Kind == FindKind.OtherRaft ? new Vector3(3.6f, 0.4f, 3f) : new Vector3(5f, 4f, 9f), new Color(0.24f, 0.2f, 0.22f)));
            }

            Transform Make(string name, Vector3 size, Color tint)
            {
                var g = Art.Spawn(name, root.transform, size, tint); if (!Art.Has(name)) paints.Add(g.GetComponentInChildren<Renderer>().sharedMaterial); return g.transform;
            }

            static string PieceModel(string id) => id == "drink" ? "sea_cask" : id == "food" ? "sea_crate" : id == "board" ? "sea_plank" : "item_" + id;
            static string Model(Find f) => f.Kind == FindKind.Wreck ? "sea_wreck_" + f.Ship.ToString().ToLowerInvariant() : f.Kind == FindKind.Whale ? "sea_whale" : f.Kind == FindKind.OtherRaft ? "raft" : "sea_saint_orla";

            public void Move(OpenSea sea)
            {
                var live = sea.Voyage.Site is DriftSite d && d.Find == find ? d : layout;
                for (int i = 0; i < pieces.Count; i++)
                {
                    if (layout != null && live.Pieces[i].State == Bob.Aboard) { if (pieces[i].gameObject.activeSelf) pieces[i].gameObject.SetActive(false); continue; }
                    var at = find.At + (layout != null ? live.Pieces[i].Off : Vector2.zero);
                    // Wrecks and the Saint Orla sit too deep to follow every wave.
                    float y = sea.SeaAt(at); if (find.Kind == FindKind.Wreck || find.Kind == FindKind.SaintOrla) y = Mathf.Lerp(sea.Voyage.Clock.Tide, y, 0.25f);
                    pieces[i].SetPositionAndRotation(new Vector3(at.x, y, at.y), Quaternion.Euler(0f, find.Facing + i * 77f, 0f));
                }
            }

            public void Drop() { UnityEngine.Object.Destroy(root); foreach (var p in paints) UnityEngine.Object.Destroy(p); }
        }
    }
}
