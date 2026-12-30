using System;
using UnityEngine;

namespace Ahoy.Net
{
    /// <summary>
    /// Playing together, from the game's side: open a line, drop it, and find the session. While nobody has asked for it there is
    /// no object, no session and nothing running: just a few empty slots.
    /// </summary>
    public static class Together
    {
        /// Ways to get a line. Filled in as the game loads by whichever of them were built in; either may be null.
        public static ILinkMaker Online, Direct;
        /// The game's part: begin a run for both. Only the host calls it. While this is empty the game can't be played together yet,
        /// and the main menu doesn't offer it.
        public static Action Begin;
        /// The one going on now, or null when playing alone.
        public static Session Session { get; private set; }
        public static event Action<Session> Opened;
        /// It is over, and why. Session is already null.
        public static event Action<Fault> Closed;
        /// Why the last one ended, for a screen that opens afterwards.
        public static Fault Last { get; private set; }

        /// The host went in the middle of a run, and the player hasn't been told yet. The menu says it, then clears it.
        public static Fault Unsaid;

        public static bool Offered => Begin != null && Online != null && Online.Ready;

        /// Crew who can be saved: Pip, Oda and Doc, in that order.
        public static readonly string[] Mates = { "pip", "oda", "doc" };

        /// What this player wants to be called, for every session opened from now on. Cleaned on the way in.
        public static string MyName { get => _myName; set { _myName = Names.Clean(value); if (Session != null) Session.MyName = _myName; } }
        /// What the friend is called, or "" if that isn't known. Also after they have gone or the session is over, until the next one opens.
        public static string FriendName => Session != null ? Session.FriendName : _friendName;
        static string _myName = "", _friendName = "";

        static GameObject _runner;
        static bool _background;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Online = null; Direct = null; Begin = null; Session = null; Opened = null; Closed = null; Last = Unsaid = Fault.None; _myName = _friendName = ""; _runner = null; }

        public static Session Host(ILinkMaker by) => by == null ? Never() : Open(by.Host());
        public static Session Join(ILinkMaker by, string code) => by == null ? Never() : Open(by.Join(code));
        static Session Never() { Last = Fault.NotSetUp; return null; }

        static Session Open(ILink link)
        {
            Leave();
            Last = Fault.None;
            // Things are numbered by their place in the catalogue, so both copies must have the same one.
            int things = ItemCatalog.Numbers; var names = new string[things + Mates.Length];
            for (int i = 0; i < things; i++) names[i] = ItemCatalog.Numbered(i).Id;
            Mates.CopyTo(names, things);
            var s = Session = new Session(link, Protocol.Rules(Protocol.Rules(names), (ushort)Trying.Now), things, Mates.Length) { MyName = _myName };
            _friendName = "";
            s.Ended += why => { if (Session == s) Finish(why); };
            // The other PC mustn't stop hearing from this one because its player looked at another window.
            _background = Application.runInBackground; Application.runInBackground = true;
            _runner = new GameObject("Ahoy Together"); UnityEngine.Object.DontDestroyOnLoad(_runner);
            _runner.AddComponent<TogetherRunner>().Session = s;
            Opened?.Invoke(s);
            return Session;
        }

        /// Hangs up, if there is anything to hang up.
        public static void Leave() => Session?.Leave();

        static void Finish(Fault why)
        {
            _friendName = Session.FriendName; Session = null; Last = why;
            Application.runInBackground = _background;
            if (_runner != null) UnityEngine.Object.Destroy(_runner);
            _runner = null;
            if (why != Fault.Cancelled) Debug.Log("Ahoy: playing together ended: " + why);
            Closed?.Invoke(why);
        }
    }

    /// <summary>
    /// Ticks the session after everything has moved and before the screens are drawn. Only exists while there is one. What it hears
    /// is there for the game from the next frame on.
    /// </summary>
    [DefaultExecutionOrder(4000)]
    public sealed class TogetherRunner : MonoBehaviour
    {
        public Session Session;
        void LateUpdate() => Session?.Tick(Time.realtimeSinceStartupAsDouble, Time.unscaledDeltaTime);
        void OnApplicationQuit() => Session?.Leave();
        void OnDestroy() => Session?.Leave();
    }
}
