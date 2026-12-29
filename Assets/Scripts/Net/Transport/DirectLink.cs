#if AHOY_TRANSPORT
using System;
using System.Net;
using System.Net.Sockets;
using Unity.Networking.Transport;
using UnityEngine;

namespace Ahoy.Net
{
    /// <summary>
    /// Straight to an address, with no service in between: for two copies on one PC, or on one home network. Not offered in the
    /// menus. Start the game with "-host" or "-join 192.168.1.20", with ":port" after either if 7777 is taken, or use Ahoy, Play
    /// together in the editor.
    /// </summary>
    public sealed class DirectLink : ILinkMaker
    {
        public const ushort Port = 7777;
        ushort _port = Port;

        public bool Ready => true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Together.Direct = new DirectLink();

        /// Later than Register, so that everything that wants to hear of a session is already listening.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Called()
        {
            if (!(Together.Direct is DirectLink d)) return;
            var args = Environment.GetCommandLineArgs();
            for (int i = 1; i < args.Length; i++)
            {
                string next = i + 1 < args.Length && !args[i + 1].StartsWith("-") ? args[i + 1] : "";
                if (args[i] == "-host") { if (ushort.TryParse(next.TrimStart(':'), out ushort p) && p > 0) d._port = p; Together.Host(d); return; }
                if (args[i] == "-join") { Together.Join(d, next); return; }
            }
        }

        public ILink Host()
        {
            var link = new UtpLink(true);
            link.OpenHost(UtpLink.Settings(), NetworkEndpoint.AnyIpv4.WithPort(_port), Here() + (_port == Port ? "" : ":" + _port), false);
            return link;
        }

        public ILink Join(string address)
        {
            var link = new UtpLink(false);
            if (Read(address, out var to)) link.OpenGuest(UtpLink.Settings(), to, false); else link.Fail(Fault.WrongCode);
            return link;
        }

        static bool Read(string address, out NetworkEndpoint to)
        {
            address = (address ?? "").Trim(); ushort port = Port; int colon = address.IndexOf(':');
            if (colon >= 0) { if (!ushort.TryParse(address.Substring(colon + 1), out port) || port == 0) { to = default; return false; } address = address.Substring(0, colon); }
            if (address.Length == 0 || address == "localhost") address = "127.0.0.1";
            return NetworkEndpoint.TryParse(address, port, out to, NetworkFamily.Ipv4);
        }

        /// This PC's address on the home network. Asks Windows which way it would send something; nothing is sent.
        static string Here()
        {
            try
            {
                using (var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp)) { s.Connect("192.168.0.1", 9); return ((IPEndPoint)s.LocalEndPoint).Address.ToString(); }
            }
            catch (Exception) { return "127.0.0.1"; }
        }

#if UNITY_EDITOR
        const string Menu = "Ahoy/Play together/";
        [UnityEditor.MenuItem(Menu + "Host on this PC")] static void HostHere() => Together.Host(Together.Direct);
        [UnityEditor.MenuItem(Menu + "Join on this PC")] static void JoinHere() => Together.Join(Together.Direct, "127.0.0.1");
        [UnityEditor.MenuItem(Menu + "Join the address on the clipboard")] static void JoinCopied() => Together.Join(Together.Direct, GUIUtility.systemCopyBuffer);
        [UnityEditor.MenuItem(Menu + "Host online")] static void HostOnline() => Together.Host(Together.Online);
        [UnityEditor.MenuItem(Menu + "Join online with the code on the clipboard")] static void JoinOnline() => Together.Join(Together.Online, GUIUtility.systemCopyBuffer);
        [UnityEditor.MenuItem(Menu + "Leave")] static void Hangup() => Together.Leave();
        [UnityEditor.MenuItem(Menu + "Host on this PC", true), UnityEditor.MenuItem(Menu + "Join on this PC", true), UnityEditor.MenuItem(Menu + "Join the address on the clipboard", true)]
        static bool CanDirect() => Application.isPlaying && Together.Session == null;
        [UnityEditor.MenuItem(Menu + "Host online", true), UnityEditor.MenuItem(Menu + "Join online with the code on the clipboard", true)]
        static bool CanOnline() => Application.isPlaying && Together.Session == null && Together.Online != null && Together.Online.Ready;
        [UnityEditor.MenuItem(Menu + "Leave", true)] static bool CanLeave() => Together.Session != null;
#endif
    }
}
#endif
