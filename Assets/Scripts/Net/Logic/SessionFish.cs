using UnityEngine;
using Ahoy.AtSea;

namespace Ahoy.Net
{
    // Fishing for two. Every ask and every answer goes once, by the line that loses nothing and keeps the order. A cast is counted from one
    // on by whoever makes it, so that a late word can't be taken for another cast's.
    public sealed partial class Session
    {
        const int MostFishAsks = 16;
        readonly FishAsk[] _fishAsks = new FishAsk[MostFishAsks]; int _fishAsked; FishWord _fishWord;

        /// Guest: the float is out, the line is in, or the fish is.
        public void AskFish(in FishAsk a)
        {
            if (IsHost || !FriendHere || _shown.Stage != Stage.Sea || a.Do == FishDo.None) return;
            if (a.Do == FishDo.Out) _fishWord = default;
            _w.Begin(Msg.Fish); _w.Byte(_shown.Run); _w.Byte((byte)a.Do); _w.Byte(a.Cast); if (a.Do == FishDo.Out) { _w.Real(a.At.x); _w.Real(a.At.y); } SendReliable();
        }

        /// Host: the next of the friend's that nobody has dealt with.
        public bool FriendFish(out FishAsk a)
        {
            a = default; if (_fishAsked == 0) return false;
            a = _fishAsks[0]; _fishAsked--; for (int i = 0; i < _fishAsked; i++) _fishAsks[i] = _fishAsks[i + 1]; return true;
        }

        /// Host: what will bite on that cast.
        public void TellFish(in FishWord f)
        {
            if (!IsHost || !FriendHere || _truth.Stage != Stage.Sea) return;
            _w.Begin(Msg.Fish); _w.Byte(_truth.Run); _w.Byte(f.Cast); _w.Byte((byte)f.Kind); _w.UInt(f.Seed); SendReliable();
        }

        /// Guest: the host's answer to this cast, once it is here.
        public bool FishTold(byte cast, out FishWord f) { f = _fishWord; return !IsHost && f.Any && f.Cast == cast; }

        bool ReadFishAsk()
        {
            byte run = _r.Byte(); var a = new FishAsk { Do = (FishDo)_r.Byte((int)FishDo.Landed), Cast = _r.Byte() }; if (a.Do == FishDo.Out) a.At = new Vector2(_r.Real(20000f), _r.Real(20000f));
            if (!_r.Done || a.Do == FishDo.None) return false;
            if (run == _shown.Run && _shown.Stage == Stage.Sea && _truth.Fates[1] == Fate.Playing && _fishAsked < MostFishAsks) _fishAsks[_fishAsked++] = a;
            return true;
        }

        bool ReadFishWord()
        {
            byte run = _r.Byte(); var f = new FishWord { Any = true, Cast = _r.Byte(), Kind = (FishKind)_r.Byte((int)FishKind.Tunny), Seed = _r.UInt() }; if (!_r.Done) return false;
            if (run == _shown.Run && _shown.Stage == Stage.Sea) _fishWord = f; return true;
        }
    }
}
