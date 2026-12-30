using System;
using UnityEngine;

namespace Ahoy.Net
{
    /// <summary>
    /// A few numbers about the line in the corner, for whoever is testing. Only in development builds, or with -netinfo on the command line;
    /// otherwise it isn't even made. Also written to the log every ten seconds, so that both PCs' logs can be compared afterwards.
    /// </summary>
    public sealed class NetInfo : MonoBehaviour
    {
        const float Every = 0.5f, LogEvery = 10f;
        float _next, _nextLog; string _text = ""; GUIStyle _style;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (!Debug.isDebugBuild && Array.IndexOf(Environment.GetCommandLineArgs(), "-netinfo") < 0) return;
            var go = new GameObject("Ahoy net info"); DontDestroyOnLoad(go); go.AddComponent<NetInfo>();
        }

        void Update()
        {
            var s = Together.Session;
            if (s == null || !s.FriendHere) { _text = ""; _nextLog = 0f; return; }
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + Every; _text = LineMeter.Say(s);
            if (Time.unscaledTime < _nextLog) return;
            _nextLog = Time.unscaledTime + LogEvery; Debug.Log("Ahoy line, " + (s.IsHost ? "host" : "guest") + ": " + _text);
        }

        void OnGUI()
        {
            if (_text.Length == 0 || Event.current.type != EventType.Repaint) return;
            _style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerRight, wordWrap = false };
            _style.fontSize = Mathf.Max(12, Screen.height / 60);
            var r = new Rect(0f, Screen.height - _style.fontSize * 2f, Screen.width - 8f, _style.fontSize * 1.8f);
            _style.normal.textColor = Color.black; GUI.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), _text, _style);
            _style.normal.textColor = Color.white; GUI.Label(r, _text, _style);
        }
    }
}
