using UnityEngine;

namespace Ahoy.AtSea
{
    /// Goes on the wire: new ones at the end.
    public enum FishKind : byte { None, Silver, Snapper, Tunny }
    public enum FishPhase : byte { None, Flying, Waiting, Nibble, Bite, Fight, Landed, Lost }
    /// Why nothing came of it.
    public enum FishLost : byte { None, Early, Late, Slack, Tight, WoundIn }

    /// What whoever holds the pole tells the one who leads, each once for every cast. In: nothing came of it. Landed: they have it.
    public enum FishDo : byte { None, Out, In, Landed }
    /// Cast: which one, counted by the captain who makes it. At: where the float is, on the chart, for Out.
    public struct FishAsk { public FishDo Do; public byte Cast; public Vector2 At; }
    /// What will bite on that cast, or None if nothing ever does, and the number that all of it goes by.
    public struct FishWord { public bool Any; public byte Cast; public FishKind Kind; public uint Seed; }

    /// <summary>
    /// Which fish there are, for whoever leads: who has which one on the hook, and that nobody lands one twice. The one tunny of a voyage is
    /// only ever on one hook, and free again as soon as it is lost.
    /// </summary>
    public sealed class FishBook
    {
        struct One { public bool Any, Out; public FishWord Word; }
        readonly One[] one = new One[2]; readonly uint seed; uint casts; bool had;
        /// Every second or third voyage there is a tunny about.
        public readonly bool Tunny;
        public FishBook(uint seed) { this.seed = seed; Tunny = Hash.Unit(Hash.Mix(seed, 0x7A11u)) < 0.4f; }

        bool Taken(int who) => one[who].Out && one[who].Word.Kind == FishKind.Tunny;

        /// A float has landed. The same cast told twice has the same answer.
        public FishWord Out(int who, byte cast, float depth, float shore, bool cover)
        {
            ref var o = ref one[who]; if (o.Any && o.Out && o.Word.Cast == cast) return o.Word;
            o.Out = false; uint s = Hash.Mix(Hash.Mix(seed, 0xF15Bu), ++casts);
            o = new One { Any = true, Out = true, Word = new FishWord { Any = true, Cast = cast, Seed = s, Kind = FishRules.Comes(depth, shore, cover, Tunny && !had && !Taken(1 - who), Hash.Unit(s)) } }; return o.Word;
        }
        public void In(int who, byte cast) { if (one[who].Word.Cast == cast) one[who].Out = false; }
        /// They have gone, or put the pole away without a word.
        public void Free(int who) => one[who].Out = false;
        /// It is in: what it is, once for each cast, or None.
        public FishKind Landed(int who, byte cast)
        {
            ref var o = ref one[who]; if (!o.Out || o.Word.Cast != cast) return FishKind.None;
            o.Out = false; if (o.Word.Kind == FishKind.Tunny) { if (had) return FishKind.None; had = true; } return o.Word.Kind;
        }
    }

    /// <summary>What each fish is like to catch. Numbers only, all first guesses: docs/fishing.md.</summary>
    public readonly struct FishNature
    {
        /// Seconds of pulling at rest that wear it out; seconds it runs and rests; how hard it pulls, 1 the hardest.
        public readonly float Tires, RunLow, RunHigh, RestLow, RestHigh, Pull;
        /// Metres of line it takes in a second of running.
        public readonly float Speed;
        FishNature(float tires, float runLow, float runHigh, float restLow, float restHigh, float pull, float speed) { Tires = tires; RunLow = runLow; RunHigh = runHigh; RestLow = restLow; RestHigh = restHigh; Pull = pull; Speed = speed; }
        static readonly FishNature Silver = new FishNature(5f, 0.7f, 1.5f, 1.0f, 2.0f, 0.45f, 1.2f), Snapper = new FishNature(13f, 1.5f, 3.0f, 1.2f, 2.6f, 0.7f, 1.0f), Tunny = new FishNature(32f, 2.2f, 4.0f, 1.2f, 2.8f, 1f, 2.2f);
        public static FishNature Of(FishKind k) => k == FishKind.Tunny ? Tunny : k == FishKind.Snapper ? Snapper : Silver;
    }

    public static class FishRules
    {
        public const float ShortCast = 4f, LongCast = 14f, DrawSeconds = 1.1f, Shallowest = 0.6f;
        /// The float goes under for this long. On a slow line the holder's own PC counts it, so nobody is late through no fault of theirs.
        public const float StrikeSeconds = 0.7f;
        /// How far a cast goes after drawing back this long.
        public static float Cast(float drawn) { float k = Mathf.Clamp01(drawn / DrawSeconds); return Mathf.Lerp(ShortCast, LongCast, k * k * (3f - 2f * k)); }
        public static bool Fishable(float depth) => depth >= Shallowest;

        /// Which fish may come where. shore: metres from the beach. tunny: this voyage has one, and it hasn't been had yet.
        public static FishKind Comes(float depth, float shore, bool cover, bool tunny, float luck)
        {
            if (!Fishable(depth)) return FishKind.None;
            float t = tunny && depth > 3f && shore > 25f ? 0.2f : 0f, s = depth > 2f || cover ? cover ? 0.45f : 0.3f : 0f, small = shore < 25f ? 1f : 0.35f, all = t + s + small; luck *= all;
            return luck < t ? FishKind.Tunny : luck < t + s ? FishKind.Snapper : FishKind.Silver;
        }

        /// What one helping gives, in Body.Eat's measure, and how many there are.
        public static float Feeds(FishKind k, bool cooked) => k == FishKind.Tunny ? cooked ? 0.7f : 0.35f : k == FishKind.Snapper ? cooked ? 0.7f : 0.2f : cooked ? 0.7f : 0.2f;
        public static int Helpings(FishKind k, bool cooked) => k == FishKind.Tunny ? cooked ? 4 : 2 : k == FishKind.Snapper ? 2 : 1;
    }

    /// <summary>
    /// One cast, from the float landing to the fish in the hands or gone. Runs on the PC of whoever holds the pole. Told what the button and
    /// the stick do; says how the line is. No scene and no clock of its own, so it can be tried outside Unity.
    /// </summary>
    public sealed class FishLine
    {
        public const float SlackSeconds = 2f, TightSeconds = 1f;
        /// Outside these the line is too slack or too tight.
        public const float Slack = 0.15f, Tight = 0.85f;

        public FishPhase Phase { get; private set; }
        public FishKind Kind { get; private set; }
        public FishLost Why { get; private set; }
        /// 0 hanging .. 1 about to part.
        public float Tension { get; private set; }
        /// How near to losing it, 0 .. 1: for the creak, the shaking rod and the rumble.
        public float Danger => Mathf.Clamp01(Mathf.Max(_slack / SlackSeconds, _tight / TightSeconds));
        /// The fish is running, and which way: -1 to the left of whoever holds the pole, 1 to the right.
        public bool Running { get; private set; }
        public int Side { get; private set; }
        /// 1 fresh .. 0 worn out.
        public float Strength { get; private set; }
        /// Metres of line out.
        public float Out { get; private set; }
        /// Seconds since the phase began. A look: a shape is at the float, and may leave again.
        public float Time { get; private set; }
        public bool Looked { get; private set; }

        FishNature _n; Rng _r; float _cast, _left, _look, _slack, _tight, _strike;

        /// kind: what will bite, or None if nothing ever does here.
        public void Begin(FishKind kind, float cast, uint seed)
        {
            _r = new Rng(seed); Kind = kind; _n = FishNature.Of(kind); Out = _cast = cast; Strength = 1f; Tension = 0f; _slack = _tight = 0f; Why = FishLost.None; Running = false; Side = _r.Chance(0.5f) ? 1 : -1;
            Go(FishPhase.Waiting, _r.Range(8f, 25f)); _look = _r.Range(2.5f, 6f); Looked = false;
        }

        /// A line lets the float lie where it fell until it is taut; from there on the float comes along, as the raft drifts or the sea carries it. from: whoever holds the pole.
        public Vector3 Trail(Vector3 from, Vector3 at)
        {
            if (Phase != FishPhase.Waiting && Phase != FishPhase.Nibble && Phase != FishPhase.Bite) return at; var d = at - from; d.y = 0f; float far = d.magnitude, most = Mathf.Max(_cast + 1f, 3f);
            if (far > most) { var to = from + d * (most / far); at.x = to.x; at.z = to.z; far = most; } Out = Mathf.Max(far, 1.2f); return at;
        }

        void Go(FishPhase p, float seconds) { Phase = p; _left = seconds; Time = 0f; }
        void Lose(FishLost why) { Why = why; Tension = 0f; Running = false; Go(FishPhase.Lost, 0f); }

        /// pressed: Use went down this frame. held: it is down. lean: -1 left .. 1 right.
        public void Tick(bool pressed, bool held, float lean, float dt)
        {
            // Small steps, so that a slow PC fights the same fish.
            bool first = true; for (float t = dt; t > 1e-5f;) { float h = Mathf.Min(t, 1f / 60f); Step(pressed && first, held, lean, h); first = false; t -= h; }
        }

        void Step(bool pressed, bool held, float lean, float dt)
        {
            Time += dt;
            switch (Phase)
            {
                case FishPhase.Waiting:
                    if (pressed) { Lose(FishLost.WoundIn); return; }
                    if (Kind == FishKind.None) return;
                    if ((_look -= dt) <= 0f) { Looked = !Looked; _look = Looked ? _r.Range(1.2f, 2.5f) : _r.Range(2.5f, 6f); }
                    if ((_left -= dt) <= 0f) { Looked = true; Go(FishPhase.Nibble, _r.Range(1f, 4f)); }
                    return;
                case FishPhase.Nibble:
                    if (pressed) { Lose(FishLost.Early); return; }
                    if ((_left -= dt) <= 0f) Go(FishPhase.Bite, FishRules.StrikeSeconds);
                    return;
                case FishPhase.Bite:
                    if (pressed) { Go(FishPhase.Fight, 0f); Tension = 0.5f; _strike = 0.5f; Rest(); return; }
                    if ((_left -= dt) <= 0f) Lose(FishLost.Late);
                    return;
                case FishPhase.Fight: Fight(held, lean, dt); return;
            }
        }

        void Rest() { Running = false; _left = _r.Range(_n.RestLow, _n.RestHigh); }
        void Run() { Running = true; if (_r.Chance(0.6f)) Side = -Side; _left = _r.Range(_n.RunLow, _n.RunHigh) * Mathf.Lerp(0.6f, 1f, Strength); }

        void Fight(bool held, float lean, float dt)
        {
            if (_strike > 0f) _strike -= dt;
            if ((_left -= dt) <= 0f) { if (Running) Rest(); else Run(); }
            // Leaning against the run: right when it goes left.
            float against = Running ? Mathf.Clamp(-lean * Side, -1f, 1f) : 0f, fresh = Mathf.Lerp(0.55f, 1f, Strength);
            // Where the line would settle. Pulling at rest is right; pulling against a run isn't; nothing at all at rest goes slack.
            float to = Running ? held ? 0.8f + 0.55f * _n.Pull * fresh : 0.32f + 0.3f * _n.Pull * fresh : held ? 0.55f + 0.1f * _n.Pull : 0f; if (Running) to += 0.08f * against;
            Tension = Mathf.MoveTowards(Tension, to, dt * (to > Tension ? Running && held ? 1f + 1.6f * _n.Pull : 1.1f : 0.9f)); Tension = Mathf.Clamp01(Tension);

            bool calm = _strike <= 0f; _slack = calm && Tension < Slack ? _slack + dt : Mathf.Max(0f, _slack - dt * 1.5f); _tight = Tension > Tight ? _tight + dt * (0.85f + 0.3f * _n.Pull) : Mathf.Max(0f, _tight - dt * 0.35f);
            if (_slack >= SlackSeconds) { Lose(FishLost.Slack); return; } if (_tight >= TightSeconds) { Lose(FishLost.Tight); return; }

            // It wears itself out by running against a line that isn't slack, and is worn out by being pulled.
            float tire = Tension < Slack ? 0f : Running ? 0.35f * (1f + Mathf.Max(0f, against)) : held ? 1f : 0f; Strength = Mathf.Max(0f, Strength - tire * dt / _n.Tires);
            Out = Mathf.Clamp(Out + (Running ? held ? 0.2f : 1f : held ? -1.6f : 0f) * _n.Speed * dt, 1.2f, 30f);
            if (Strength <= 0f) { Running = false; Tension = 0.4f; Go(FishPhase.Landed, 0f); }
        }
    }
}
