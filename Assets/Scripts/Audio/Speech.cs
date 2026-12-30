using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.Audio
{
    /// <summary>
    /// Who says what, when. The words come from Resources/Audio/Voice/lines.txt (made from docs/story.md by tools/audio/voice_lines.py);
    /// a recording with the same name plays if there is one, otherwise only the subtitle shows.
    /// </summary>
    sealed class Speech
    {
        /// From this score up the haul counts as a good one.
        public const int GoodHaul = 8;

        sealed class Line { public string Speaker, Words; public AudioClip Clip; public bool Looked; public string Path; }
        sealed class Part { public string Speaker; public readonly List<Line> Lines = new List<Line>(); public int Last = -1; public float Ready; }
        sealed class Topic { public readonly List<Part> Parts = new List<Part>(); public int Rank; public float Rest, Ready; public bool Alone; }
        struct Waiting { public Line Line; public int Rank; public float At, Until; }

        readonly Dictionary<string, Topic> _topics = new Dictionary<string, Topic>(); readonly List<Waiting> _queue = new List<Waiting>(); readonly AudioSource _src;
        float _left, _gap, _talk, _clock; int _rank; Line _now; IRaft _raft; float _threwAt = -99f; bool _said30, _said10;

        /// 0 .. 1, for turning everything else down.
        public float Talking => _talk;

        public Speech(AudioRoot root)
        {
            _src = root.Child("Speech").gameObject.AddComponent<AudioSource>(); _src.playOnAwake = false; _src.priority = 0; _src.dopplerLevel = 0f; _src.minDistance = 14f; _src.maxDistance = 120f;
            var file = Resources.Load<TextAsset>("Audio/Voice/lines");
            if (file == null) { Debug.LogWarning("Ahoy audio: no Resources/Audio/Voice/lines.txt. Run tools/audio/voice_lines.py."); return; }
            foreach (var raw in file.text.Split('\n'))
            {
                var row = raw.Trim(); int bar = row.IndexOf('|'), slash = row.IndexOf('/');
                if (row.Length == 0 || row[0] == '#' || bar < 0 || slash < 0 || slash > bar) continue;
                string path = row.Substring(0, bar).Trim(), speaker = path.Substring(0, slash), trigger = path.Substring(slash + 1, path.LastIndexOf('_') - slash - 1);
                if (!_topics.TryGetValue(trigger, out var t)) _topics[trigger] = t = new Topic { Rank = RankOf(trigger), Rest = RestOf(trigger), Alone = Alone(trigger) };
                var p = t.Parts.Find(x => x.Speaker == speaker);
                if (p == null) t.Parts.Add(p = new Part { Speaker = speaker });
                p.Lines.Add(new Line { Speaker = speaker, Words = row.Substring(bar + 1).Trim(), Path = "Audio/Voice/" + path });
            }
        }

        /// Higher may cut in on lower.
        static int RankOf(string t)
        {
            switch (t)
            {
                case "mast_warning": case "countdown_10": case "aboard": return 5;
                case "pip_leap": case "pip_catch": case "oda_go": case "doc_go": case "haul_good": case "haul_poor": case "oda_back": return 4;
                case "countdown_60": case "countdown_30": case "rescued": case "full": case "oda_found": case "doc_found": case "restart": case "grab_bell": return 3;
                case "wave": case "stumble": case "oda_ashore": case "oda_lift": return 2;
                default: return 1;
            }
        }

        /// Seconds before the same subject may come up again.
        static float RestOf(string t)
        {
            switch (t)
            {
                case "throw_good": return 9f;
                case "throw_miss": return 8f;
                case "stumble": return 7f;
                case "wave": return 9f;
                case "junk": case "grab_bell": return 25f;
                case "oda_lift": return 90f;
                case "oda_ashore": return 900f;
                case "oda_back": return 8f;
                default: return 3f;
            }
        }

        /// Said by the person it happens to and nobody else, so two people can each say theirs in the same breath.
        static bool Alone(string t) => t == "rescued" || t == "full";

        // ------------------------------------------------------------------ being asked to speak

        public void Bark(string speaker, string trigger)
        {
            if (trigger == null || !_topics.TryGetValue(trigger, out var t) || _clock < t.Ready) return;
            if (speaker != null && !t.Parts.Exists(p => p.Speaker == speaker)) return;
            if (t.Alone)
            {
                var own = t.Parts.Find(p => p.Speaker == speaker);
                if (own == null || _clock < own.Ready) return;
                own.Ready = _clock + t.Rest;
                Say(Choose(own), t.Rank, 0f);
                return;
            }
            t.Ready = _clock + t.Rest;
            // The table is written in speaking order. The one who was asked always talks; one other may answer.
            int said = 0; float at = 0f;
            foreach (var p in t.Parts)
            {
                if (said == 2) break;
                bool must = p.Speaker == speaker || speaker == null && said == 0;
                if (!must && (!Here(p.Speaker) || Random.value > 0.55f)) continue;
                var line = Choose(p);
                if (Say(line, t.Rank, at)) { at += Length(line) + 0.12f; said++; }
            }
        }

        /// Only people who could be there.
        static bool Here(string who)
        {
            if (who == "wren" || who == "biscuit") return true;
            if (Run.State == RunState.Haul) { foreach (var c in HaulResult.Crew) if (c == who) return true; return false; }
            var crew = Links.Raft?.Crew;
            if (crew != null) for (int i = 0; i < crew.Count; i++) if (crew[i] == who) return true;
            return false;
        }

        static Line Choose(Part p)
        {
            int n = p.Lines.Count, i = Random.Range(0, n);
            if (n > 1 && i == p.Last) i = (i + 1 + Random.Range(0, n - 1)) % n;
            p.Last = i; var l = p.Lines[i];
            if (!l.Looked) { l.Looked = true; l.Clip = Resources.Load<AudioClip>(l.Path); }
            return l;
        }

        /// Without a recording: about as long as it takes to say.
        static float Length(Line l) => l.Clip != null ? l.Clip.length : Mathf.Clamp(0.55f + l.Words.Length * 0.058f, 1.1f, 5f);

        bool Say(Line l, int rank, float after)
        {
            if (l.Clip == null && l.Words.Length == 0) return false; // a grunt nobody has recorded
            if (after <= 0f && _left > 0f)
            {
                if (rank > _rank + 1) { _queue.Clear(); _left = 0f; _gap = 0f; }
                else if (rank < 3) return false; // chatter never queues behind chatter: by the time it plays it is out of date
            }
            else if (after <= 0f && _queue.Count > 0 && rank < 3) return false;
            _queue.Add(new Waiting { Line = l, Rank = rank, At = _clock + after, Until = _clock + after + 3.5f });
            return true;
        }

        public void Clear() { _queue.Clear(); _left = 0f; _gap = 0f; _src.Stop(); _now = null; foreach (var t in _topics.Values) { t.Ready = 0f; foreach (var p in t.Parts) p.Ready = 0f; } }
        public void Dispose() => Listen(null);

        // ------------------------------------------------------------------ watching the run

        public void OnState(RunState s)
        {
            switch (s)
            {
                case RunState.Prelude: _said30 = _said10 = false; if (Run.Attempt > 1 && !Practice.Active && Random.value < 0.6f) Bark("wren", "restart"); break;
                case RunState.Scramble: Bark("wren", "countdown_60"); break;
                case RunState.Aboard: Bark("wren", "aboard"); break;
                case RunState.Drowned: Clear(); break; // no line on purpose
                case RunState.Haul: if (HaulResult.Survived) Bark("wren", HaulResult.Score >= GoodHaul ? "haul_good" : "haul_poor"); break;
            }
        }

        public void OnHazard(Hazard h)
        {
            if (Run.State != RunState.Scramble) return;
            if (h == Hazard.MastWarning) Bark(CrewRig.Current == null || CrewRig.Current.PipHere ? "pip" : "wren", "mast_warning"); else if (h == Hazard.BigRoll) Bark("wren", "wave");
        }

        /// The game already announces throws and splashes as sounds, so listen for those.
        public void Heard(string id, Vector3 at)
        {
            if (Run.State != RunState.Scramble) return;
            if (id == "throw") _threwAt = _clock;
            else if ((id == "splash_small" || id == "splash_big") && _clock - _threwAt < 2.6f && _clock - _threwAt > 0.25f)
            {
                var p = Links.Player?.Transform;
                if (p == null || (p.position - at).sqrMagnitude < 6f) return; // that was the captain, not the cargo
                if (CrewRig.Current != null && CrewRig.Current.Swimmer(at)) return; // nor one of the crew going in
                _threwAt = -99f;
                if (Random.value < 0.6f) Bark("wren", "throw_miss");
            }
        }

        void OnLanded(ItemDef d)
        {
            if (Run.State != RunState.Scramble || _clock - _threwAt > 3f) return;
            _threwAt = -99f;
            if (Random.value < 0.5f) Bark("wren", "throw_good");
        }

        void Listen(IRaft r)
        {
            if (ReferenceEquals(r, _raft)) return;
            if (_raft != null) _raft.Landed -= OnLanded;
            _raft = r;
            if (_raft != null) _raft.Landed += OnLanded;
        }

        public void Tick(float dt)
        {
            _clock += dt;
            Listen(Links.Raft);
            if (Run.State == RunState.Scramble)
            {
                if (!_said30 && Run.Elapsed >= 30f) { _said30 = true; Bark("wren", "countdown_30"); }
                if (!_said10 && Run.Elapsed >= 50f) { _said10 = true; Bark("wren", "countdown_10"); }
            }

            if (_left > 0f && (_left -= dt) <= 0f) { _gap = 0.12f; _now = null; }
            else if (_left <= 0f && _gap > 0f) _gap -= dt;
            if (_left <= 0f && _gap <= 0f) Next();

            bool heard = _now != null && _now.Clip != null;
            _talk = Mathf.MoveTowards(_talk, heard ? 1f : 0f, dt * (heard ? 9f : 2.6f));
            if (_src.isPlaying) _src.volume = GameSettings.Gain(GameSettings.Voice) * GameSettings.Gain(GameSettings.Master);
        }

        void Next()
        {
            int best = -1;
            for (int i = _queue.Count - 1; i >= 0; i--)
            {
                if (_clock > _queue[i].Until) { _queue.RemoveAt(i); if (best > i) best--; continue; }
                if (_clock < _queue[i].At) continue;
                if (best < 0 || _queue[i].Rank > _queue[best].Rank || _queue[i].Rank == _queue[best].Rank && _queue[i].At <= _queue[best].At) best = i;
            }
            if (best < 0) return;
            var w = _queue[best]; _queue.RemoveAt(best);
            _now = w.Line; _rank = w.Rank; _left = Length(_now);
            _src.Stop();
            if (_now.Clip != null)
            {
                // Someone on the raft sounds as if they are on the raft.
                bool far = _now.Speaker != "wren" && _now.Speaker != "biscuit" && Run.State == RunState.Scramble && Here(_now.Speaker) && _raft?.Transform != null;
                _src.transform.position = far ? _raft.Transform.position + Vector3.up : Vector3.zero; _src.spatialBlend = far ? 0.75f : 0f;
                _src.clip = _now.Clip; _src.volume = GameSettings.Gain(GameSettings.Voice) * GameSettings.Gain(GameSettings.Master); _src.Play();
            }
            if (_now.Words.Length > 0) Sfx.RaiseLine(_now.Speaker, _now.Words, _left);
        }
    }
}
