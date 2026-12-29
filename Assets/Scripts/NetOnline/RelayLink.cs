#if AHOY_ONLINE && AHOY_TRANSPORT
using System;
using System.Threading.Tasks;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using UnityEngine.Scripting;

[assembly: AlwaysLinkAssembly]

namespace Ahoy.Net
{
    /// <summary>
    /// A line through Unity's relay, found with a short code. The only code in the game that touches Unity's online services, and it
    /// does nothing at all until someone hosts or joins. Signing in makes a nameless player; nobody types anything.
    /// </summary>
    public sealed class RelayLink : ILinkMaker
    {
        /// Unity's codes use only these, in either case: no vowels, and nothing that looks like something else.
        const string Letters = "6789BCDFGHJKLMNPQRTW";
        /// One friend, and a place at the door for someone else to be told it's full, or for the friend to come back by.
        const int Guests = 2;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Together.Online = new RelayLink();

        /// The project has been joined to Unity's website. Known without asking anyone.
        public bool Ready { get; } = !string.IsNullOrEmpty(Application.cloudProjectId);

        public ILink Host() { var link = new UtpLink(true); _ = Host(link); return link; }
        public ILink Join(string code) { var link = new UtpLink(false); _ = Join(link, code); return link; }

        Task _signing;

        static bool Gone(ILink link) => link.State == LinkState.Closed || !Application.isPlaying;

        async Task Host(UtpLink link)
        {
            try
            {
                if (!await SignIn(link)) return;
                var place = await RelayService.Instance.CreateAllocationAsync(Guests);
                if (Gone(link)) return;
                string code = await RelayService.Instance.GetJoinCodeAsync(place.AllocationId);
                if (Gone(link)) return;
                var server = place.ToRelayServerData("dtls");
                var settings = UtpLink.Settings(); settings.WithRelayParameters(ref server);
                link.OpenHost(settings, NetworkEndpoint.AnyIpv4, code, true);
            }
            catch (Exception e) { Trouble(link, e); }
        }

        async Task Join(UtpLink link, string code)
        {
            try
            {
                code = Tidy(code);
                if (code.Length < 6 || code.Length > 12) { link.Fail(Fault.WrongCode); return; }
                if (!await SignIn(link)) return;
                var place = await RelayService.Instance.JoinAllocationAsync(code);
                if (Gone(link)) return;
                var server = place.ToRelayServerData("dtls");
                var settings = UtpLink.Settings(); settings.WithRelayParameters(ref server);
                link.OpenGuest(settings, server.Endpoint, true);
            }
            catch (Exception e) { Trouble(link, e); }
        }

        async Task<bool> SignIn(UtpLink link)
        {
            // Let whoever asked finish what they were doing, so that a quick failure isn't reported before the line is even returned.
            await Task.Yield();
            if (Gone(link)) return false;
            if (!Ready) { link.Fail(Fault.NotSetUp); return false; }
            if (Application.internetReachability == NetworkReachability.NotReachable) { link.Fail(Fault.NoInternet); return false; }
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                var options = new InitializationOptions();
#if UNITY_EDITOR
                // Two copies on one PC share the same memory of who they are. This keeps the editor apart from a built game.
                options.SetProfile("editor");
#endif
                await UnityServices.InitializeAsync(options);
                if (Gone(link)) return false;
            }
            if (!AuthenticationService.Instance.IsSignedIn)
            {
                // Backing out and trying again at once finds the first try still going, and asking twice is an error.
                if (_signing == null || _signing.IsCompleted) _signing = AuthenticationService.Instance.SignInAnonymouslyAsync();
                await _signing;
            }
            return !Gone(link);
        }

        static string Tidy(string code)
        {
            var kept = new System.Text.StringBuilder(12);
            foreach (char c in (code ?? "").ToUpperInvariant()) if (Letters.IndexOf(c) >= 0) kept.Append(c); else if (!char.IsWhiteSpace(c) && c != '-') return "";
            return kept.ToString();
        }

        static void Trouble(ILink link, Exception e)
        {
            if (Gone(link)) return;
            var why = Read(e);
            // The player gets a plain sentence. The rest is for whoever looks at the log.
            Debug.LogWarning("Ahoy: couldn't get online (" + why + "): " + e.GetType().Name + ": " + e.Message);
            ((UtpLink)link).Fail(why);
        }

        static Fault Read(Exception e)
        {
            if (e is RelayServiceException r)
                switch (r.Reason)
                {
                    case RelayExceptionReason.JoinCodeNotFound: case RelayExceptionReason.InvalidRequest: case RelayExceptionReason.InvalidArgument:
                    case RelayExceptionReason.AllocationNotFound: case RelayExceptionReason.EntityNotFound: return Fault.WrongCode;
                    case RelayExceptionReason.NetworkError: case RelayExceptionReason.RequestTimeOut: return Fault.NoInternet;
                    case RelayExceptionReason.InactiveProject: case RelayExceptionReason.Forbidden: case RelayExceptionReason.PaymentRequired: case RelayExceptionReason.Unauthorized: return Fault.NotSetUp;
                    default: return Fault.ServiceTrouble;
                }
            if (e is ServicesInitializationException) return Fault.NotSetUp;
            if (e is RequestFailedException f)
                return f.ErrorCode == CommonErrorCodes.TransportError || f.ErrorCode == CommonErrorCodes.Timeout ? Fault.NoInternet : f.ErrorCode == CommonErrorCodes.Forbidden ? Fault.NotSetUp : Fault.ServiceTrouble;
            return Fault.ServiceTrouble;
        }
    }
}
#endif
