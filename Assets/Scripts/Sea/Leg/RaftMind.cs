using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>
    /// What wears the raft out, by whoever leads. She works loose slowly for as long as she is afloat and somebody sails her; the shark and the rocks do the rest.
    /// Each thing left alone makes the next: a parted lashing lets the logs beside it crack, a broken log lets water in, a leak grows, and she fills. On the sand
    /// nothing gets worse and the water runs out of her. Nothing here is ever sudden: from the first leak to the end there are minutes. Without Unity, so it can be tried a thousand times.
    /// </summary>
    public sealed class RaftMind
    {
        /// Seconds afloat from one thing going to the next, while she is sound and light. / Before that nothing goes at all.
        public const float Every = 56f, Grace = 70f;
        /// Seconds: until a running leak alone has filled her, and until all that is in her has run out again, once nothing comes in.
        public const float Fills = 240f, Drains = 200f, Beached = 60f;
        /// A leak that only weeps never gets her further down than this.
        public const float WeepsTo = 0.35f;
        /// How long she lies awash before she breaks up, and how long a pillow stays where it was put, both in seconds afloat.
        public const float Awash = 90f, PillowHolds = 210f;
        /// Metres a second onto a rock: a scrape, a crack, a piece out of her.
        public const float Scrapes = 0.7f, Cracks = 1.25f, Breaks = 2.3f; const float Between = 5f;

        /// Seconds afloat after which everything on her goes twice as often as when she was new. No raft lasts for ever, however well she is looked after.
        public const float Ages = 1700f;

        public RaftState State; public RaftWear Wear;
        /// The pillow has come out by itself since last asked. / The sea has just had her: whoever steps this sees to the rest, and sets it back.
        public bool PillowOut, PillowLost, Broken;
        /// What is left in a thing that mends: by its number, how often it still does.
        readonly System.Collections.Generic.Dictionary<int, int> left = new System.Collections.Generic.Dictionary<int, int>();
        public static int Uses(string id) => id == "rope" ? 4 : id == "tar" ? 5 : id == "sailcloth" ? 3 : 0;
        /// One more use of it. True: that was the last.
        public bool Used(int number, string id) { int most = Uses(id); if (most == 0) return false; if (!left.TryGetValue(number, out int n)) n = most; left[number] = --n; if (n > 0) return false; left.Remove(number); return true; }
        /// Another raft: sound, and with none of the old one's troubles. What rope and tar are left stays as it was.
        public void Afresh() { State = new RaftState { Wrecks = State.Wrecks, Knocks = State.Knocks, Mends = State.Mends }; Wear = default; awash = pillow = age = 0f; Broken = PillowOut = false; due = Grace; knocked = -99f; }

        Rng rng; float due = Grace + Every * 0.4f, awash, pillow, knocked = -99f, clock, age;

        public RaftMind(uint seed) { State.Wrecks = 1; rng = new Rng(Hash.Mix(seed, 0x2AF7u)); }

        /// Water over the side again: so much of all she holds.
        public void Bail(float much) => State.Water = Mathf.Max(0f, State.Water - much);

        /// frame: what she is made of. over: how much too heavy she is, RaftFrame.Over.
        /// afloat: not on the sand. manned: somebody is aboard; with nobody there she lies quiet. ride: LegState.Ride. storm: 0 .. 1, once there are any.
        public void Step(float dt, bool afloat, bool manned, float ride = 0f, float storm = 0f, float frail = 1f, float over = 0f)
        {
            clock += dt; ref var s = ref State; if (!afloat) { s.Water = Mathf.Max(0f, s.Water - dt / Beached); awash = 0f; return; }
            if (!manned) return; age += dt;
            int runs = 0, weeps = 0; for (int i = 0; i < RaftState.Leaks; i++) { var o = s.Open(i); if (o == LeakStage.Runs) runs++; else if (o == LeakStage.Weeps) weeps++; }
            if (runs > 0 || over > 0f) s.Water = Mathf.Min(1f, s.Water + dt * ((runs > 0 ? 0.6f + 0.4f * runs : 0f) + 2f * Mathf.Min(over, 1f)) / Fills); else if (weeps > 0) s.Water = Mathf.MoveTowards(s.Water, Mathf.Min(WeepsTo, 0.2f * weeps), dt / Fills); else s.Water = Mathf.Max(0f, s.Water - dt / Drains);
            awash = s.Water >= 1f ? awash + dt : 0f; if (awash >= Awash) { BreakUp(); return; }
            if (s.Pillow >= 0) { if ((pillow += dt) > PillowHolds) { s.SetIn(s.Pillow, Plug.None); PillowOut = true; pillow = 0f; } } else pillow = 0f;
            due -= dt * frail * (1f + age / Ages) * (1f + 0.1f * Mathf.Min(ride, 3f) + 2f * storm + 0.6f * s.Bad(Wear)); if (due > 0f) return;
            due += Every * rng.Range(0.7f, 1.3f); Go();
        }

        /// The next thing goes: one picked from all that could, the worse for being next to something broken.
        void Go()
        {
            float all = 0f; for (int pass = 0; pass < 2; pass++)
            {
                float left = pass == 0 ? 0f : rng.Value * all; ref var s = ref State;
                bool One(float weight) { if (weight <= 0f) return false; if (pass == 0) { all += weight; return false; } left -= weight; return left <= 0f; }
                for (int i = 0; i < RaftState.Lashes; i++) { if (!RaftState.HasLash(i)) continue; var l = s.Lashing(i); if (l != LashStage.Parted && One((l == LashStage.Frayed ? 0.9f : 1f) * (s.Knot(i) == Patched.Well ? 0.2f : 1f))) { s.SetLashing(i, l + 1); return; } }
                for (int i = 0; i < RaftWear.Places; i++)
                {
                    bool loose = s.Lashing(RaftState.LashBy(i)) == LashStage.Parted; var w = s.Weak(Wear, i); var b = s.Board(i);
                    if (b != Patched.No) { if (One((b == Patched.Well ? 0.02f : 0.12f) * (loose ? 3f : 1f))) { s.SetBoard(i, Patched.No); return; } continue; }
                    if (loose && w < WearStage.Cracked && One(0.25f)) { Wear[i] = WearStage.Cracked; return; }
                    if (w == WearStage.Cracked && One(loose ? 0.35f : 0.15f)) { Wear[i] = WearStage.Missing; return; }
                    int k = RaftState.LeakBy(i); if (w >= WearStage.Cracked && s.Leaking(k) == LeakStage.Dry && One(w == WearStage.Missing ? 0.9f : 0.4f)) { s.SetLeak(k, LeakStage.Weeps); return; }
                }
                for (int i = 0; i < RaftState.Leaks; i++)
                {
                    if (s.Open(i) == LeakStage.Weeps && One(1.1f)) { s.SetLeak(i, LeakStage.Runs); return; }
                    var p = s.In(i); if (p >= Plug.Rough && One(p == Plug.Well ? 0.03f : 0.25f)) { s.SetIn(i, Plug.None); s.SetLeak(i, LeakStage.Weeps); return; }
                }
            }
        }

        /// The shark has had a bite that held; a new board over the place goes with it. What the bite leaves on the log itself, the shark has said already.
        public void Bitten(int place)
        {
            State.SetBoard(place, Patched.No); if (Wear[place] != WearStage.Missing) return;
            int k = RaftState.LeakBy(place); if (rng.Chance(0.5f)) Open(k);
        }
        void Open(int k) { if (State.In(k) != Plug.None) { State.SetIn(k, Plug.None); return; } State.SetLeak(k, State.Leaking(k) == LeakStage.Dry ? LeakStage.Weeps : LeakStage.Runs); }

        /// She has run on a rock there, this fast. Sand never hurts her.
        public void Rock(int place, float speed)
        {
            if (speed < Scrapes || clock - knocked < Between) return; knocked = clock; State.Knocks++; State.KnockAt = (byte)place;
            if (speed < Cracks) { Wear.Graze(place); return; }
            bool held = State.Board(place) != Patched.No; State.SetBoard(place, Patched.No); if (held && speed < Breaks) return; // the board took it
            Wear.Bite(place, speed >= Breaks); int l = RaftState.LashBy(place); if (rng.Chance(0.5f) && State.Lashing(l) != LashStage.Parted) State.SetLashing(l, State.Lashing(l) + 1);
            if (Wear[place] == WearStage.Missing && rng.Chance(0.6f)) Open(RaftState.LeakBy(place));
        }

        /// Done, at that place. False: there is nothing there that it would mend. pillow: there was one in it, and it is free again.
        public bool Mend(MendWith with, HurtKind kind, int at, bool better, out bool freed)
        {
            freed = false; if (kind == HurtKind.None || at < 0 || !State.Helps(with, kind, at, Wear)) return false;
            freed = kind == HurtKind.Leak && State.In(at) == Plug.Pillow; if (with == MendWith.Pillow) pillow = 0f;
            State.Mend(with, kind, at, better); return true;
        }

        /// The sea has had her, all of her, and whatever lay on her.
        void BreakUp() { bool had = State.Pillow >= 0; byte wrecks = (byte)(State.Wrecks + 1 > 255 ? 1 : State.Wrecks + 1); Afresh(); State.Wrecks = wrecks; Broken = true; PillowLost = had; }
    }
}
