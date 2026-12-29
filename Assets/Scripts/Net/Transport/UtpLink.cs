#if AHOY_TRANSPORT
using System;
using Unity.Collections;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Error;
using Unity.Networking.Transport.Relay;
using UnityEngine;
using UnityEngine.Scripting;

[assembly: AlwaysLinkAssembly]

namespace Ahoy.Net
{
    /// <summary>
    /// A line over Unity Transport, whichever way it got there: straight to an address, or through Unity's relay. Made first and
    /// opened later, since the relay takes a moment to arrange. One friend at a time; anyone else is told it's full.
    /// </summary>
    public sealed class UtpLink : ILink
    {
        const int Queue = 256, Leavers = 4;
        const float LeaveSeconds = 0.5f, RelaySeconds = 15f;

        NetworkDriver _driver; NetworkPipeline _reliable, _latest;
        NetworkConnection _there;
        bool _open, _relay; float _opening; string _code = "";
        // Waiting to go out, when the line has as much on its way as it will take.
        readonly byte[][] _out = new byte[Queue][]; readonly int[] _outLength = new int[Queue]; int _outFirst, _outCount;
        // People being shown out, who still have a last word to hear.
        readonly NetworkConnection[] _leaving = new NetworkConnection[Leavers]; readonly double[] _leaveAt = new double[Leavers];

        public UtpLink(bool host) { IsHost = host; }

        public bool IsHost { get; }
        public LinkState State { get; private set; } = LinkState.Opening;
        public Fault Why { get; private set; }
        public string Code => State == LinkState.Opening ? "" : _code;
        public int Peer { get; private set; }
        public int MaxMessage => Protocol.MaxMessage;

        static double Now => Time.realtimeSinceStartupAsDouble;

        // ------------------------------------------------------------------ opening

        public static NetworkSettings Settings()
        {
            var s = new NetworkSettings();
            // Unity's own patience is longer than ours, so it is always the session that decides someone has gone.
            s.WithNetworkConfigParameters(connectTimeoutMS: 500, maxConnectAttempts: 24, disconnectTimeoutMS: 12000, heartbeatTimeoutMS: 500, reconnectionTimeoutMS: 2000);
            return s;
        }

        /// at: the port to listen on, or any port when going through the relay.
        public void OpenHost(NetworkSettings settings, NetworkEndpoint at, string code, bool relay)
        {
            if (!Make(settings, relay)) return;
            _code = code ?? "";
            if (_driver.Bind(at) != 0) { Shut(relay ? Fault.NoInternet : Fault.PortInUse); return; }
            if (_driver.Listen() != 0) { Shut(Fault.Unknown); return; }
            if (!relay) State = LinkState.Waiting;
        }

        public void OpenGuest(NetworkSettings settings, NetworkEndpoint to, bool relay)
        {
            if (!Make(settings, relay)) return;
            if (_driver.Bind(NetworkEndpoint.AnyIpv4) != 0) { Shut(Fault.NoInternet); return; }
            _there = _driver.Connect(to);
            if (!_there.IsCreated) Shut(Fault.NoInternet);
        }

        bool Make(NetworkSettings settings, bool relay)
        {
            if (State != LinkState.Opening || _open) return false;
            _driver = NetworkDriver.Create(settings); _open = true; _relay = relay; _opening = 0f;
            // The order matters: both ends must make the same two, the same way round.
            _reliable = _driver.CreatePipeline(typeof(ReliableSequencedPipelineStage));
            _latest = _driver.CreatePipeline(typeof(NullPipelineStage));
            return true;
        }

        /// For whoever is opening it, when they can't.
        public void Fail(Fault why) => Shut(why);

        void Shut(Fault why)
        {
            if (State == LinkState.Closed) return;
            State = LinkState.Closed; Why = why; _outCount = 0;
            if (_open) { _open = false; _driver.Dispose(); }
        }

        // ------------------------------------------------------------------ every frame

        public void Tick()
        {
            if (!_open) return;
            _driver.ScheduleUpdate().Complete();
            if (_relay)
            {
                var relay = _driver.GetRelayConnectionStatus();
                if (relay == RelayConnectionStatus.AllocationInvalid) { Shut(State == LinkState.Opening ? Fault.NoInternet : Fault.LostTouch); return; }
                if (IsHost && State == LinkState.Opening)
                {
                    if (relay == RelayConnectionStatus.Established) State = LinkState.Waiting;
                    else if ((_opening += Mathf.Min(Time.unscaledDeltaTime, 0.25f)) > RelaySeconds) { Shut(Fault.NoInternet); return; }
                }
            }
            if (IsHost) { Greet(); ShowOut(); }
            else if (State == LinkState.Opening)
                switch (_driver.PopEventForConnection(_there, out var reader))
                {
                    case NetworkEvent.Type.Connect: State = LinkState.Joined; Peer++; break;
                    case NetworkEvent.Type.Disconnect: Shut(Reason(reader)); break;
                }
        }

        void Greet()
        {
            for (int i = 0; i < 8; i++)
            {
                var c = _driver.Accept();
                if (!c.IsCreated) return;
                if (State == LinkState.Waiting) { _there = c; State = LinkState.Joined; Peer++; _outCount = 0; continue; }
                Send(_reliable, c, Protocol.Full, Protocol.Full.Length);
                LetGo(c);
            }
        }

        /// Gives a last word half a second to get there, then hangs up.
        void LetGo(NetworkConnection c)
        {
            int slot = 0;
            for (int i = 0; i < Leavers; i++) { if (!_leaving[i].IsCreated) { slot = i; break; } if (_leaveAt[i] < _leaveAt[slot]) slot = i; }
            if (_leaving[slot].IsCreated) _driver.Disconnect(_leaving[slot]);
            _leaving[slot] = c; _leaveAt[slot] = Now + LeaveSeconds;
        }

        void ShowOut()
        {
            for (int i = 0; i < Leavers; i++)
            {
                if (!_leaving[i].IsCreated) continue;
                NetworkEvent.Type e;
                while ((e = _driver.PopEventForConnection(_leaving[i], out _)) != NetworkEvent.Type.Empty && e != NetworkEvent.Type.Disconnect) { }
                if (e == NetworkEvent.Type.Disconnect) _leaving[i] = default;
                else if (Now >= _leaveAt[i]) { _driver.Disconnect(_leaving[i]); _leaving[i] = default; }
            }
        }

        public int Receive(byte[] into)
        {
            while (_open && State == LinkState.Joined)
                switch (_driver.PopEventForConnection(_there, out var reader))
                {
                    case NetworkEvent.Type.Empty: return 0;
                    case NetworkEvent.Type.Data:
                        int n = reader.Length;
                        if (n <= 0 || n > into.Length) continue;
                        reader.ReadBytes(new Span<byte>(into, 0, n));
                        return n;
                    case NetworkEvent.Type.Disconnect:
                        _there = default; _outCount = 0;
                        if (IsHost) State = LinkState.Waiting; else Shut(Reason(reader));
                        return 0;
                }
            return 0;
        }

        Fault Reason(DataStreamReader reader)
        {
            bool joined = State == LinkState.Joined;
            switch (reader.IsCreated && reader.Length > 0 ? (DisconnectReason)reader.ReadByte() : DisconnectReason.Default)
            {
                case DisconnectReason.ClosedByRemote: return joined ? Fault.HostLeft : Fault.NoAnswer;
                case DisconnectReason.MaxConnectionAttempts: return Fault.NoAnswer;
                default: return joined ? Fault.LostTouch : Fault.NoAnswer;
            }
        }

        // ------------------------------------------------------------------ sending

        int Send(NetworkPipeline pipe, NetworkConnection to, byte[] data, int length)
        {
            int e = _driver.BeginSend(pipe, to, out var w, length);
            if (e != 0) return e;
            if (!w.WriteBytes(new Span<byte>(data, 0, length))) { _driver.AbortSend(w); return (int)StatusCode.NetworkPacketOverflow; }
            e = _driver.EndSend(w);
            return e < 0 ? e : 0;
        }

        public bool SendReliable(byte[] data, int length)
        {
            if (!_open || State != LinkState.Joined || length <= 0 || length > MaxMessage || _outCount == Queue) return false;
            int at = (_outFirst + _outCount) % Queue;
            var room = _out[at] ??= new byte[MaxMessage];
            Buffer.BlockCopy(data, 0, room, 0, length); _outLength[at] = length; _outCount++;
            Push();
            return true;
        }

        void Push()
        {
            // Refused only means full for now: it is tried again next frame, still in order.
            while (_outCount > 0 && Send(_reliable, _there, _out[_outFirst], _outLength[_outFirst]) == 0) { _outFirst = (_outFirst + 1) % Queue; _outCount--; }
        }

        public bool SendLatest(byte[] data, int length)
        {
            if (!_open || State != LinkState.Joined || length <= 0 || length > MaxMessage) return false;
            return Send(_latest, _there, data, length) == 0;
        }

        public void Flush()
        {
            if (!_open) return;
            if (State == LinkState.Joined) Push();
            _driver.ScheduleFlushSend().Complete();
        }

        // ------------------------------------------------------------------ hanging up

        public void DropPeer()
        {
            if (!_open || !IsHost || State != LinkState.Joined) return;
            Push(); LetGo(_there);
            _there = default; _outCount = 0; State = LinkState.Waiting;
        }

        public void Close()
        {
            if (_open)
            {
                if (_there.IsCreated && _driver.GetConnectionState(_there) != NetworkConnection.State.Disconnected) { if (State == LinkState.Joined) Push(); _driver.Disconnect(_there); }
                for (int i = 0; i < Leavers; i++) if (_leaving[i].IsCreated) _driver.Disconnect(_leaving[i]);
                // Without one more turn the goodbye would never leave this PC.
                _driver.ScheduleUpdate().Complete();
            }
            Shut(Fault.Cancelled);
        }
    }
}
#endif
