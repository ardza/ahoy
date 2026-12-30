using System;

namespace Ahoy.Net
{
    /// Opening: getting ready. Waiting: a host with nobody on the other end yet. Joined: someone is there. Closed: finished, see Why.
    public enum LinkState : byte { Opening, Waiting, Joined, Closed }

    /// <summary>Why something ended or never began. The screens turn each into one plain sentence.</summary>
    public enum Fault : byte { None, WrongCode, NoInternet, Full, Version, NotSetUp, ServiceTrouble, HostLeft, GuestLeft, LostTouch, NoAnswer, PortInUse, BadData, Cancelled, Unknown, /* the two are trying out different things: Trying */ Trying }

    /// <summary>
    /// A line to one other person. Two ways to send: reliable (all of it, in order) and latest (quick, may be lost, doubled or
    /// late). Knows nothing about the game. Nothing here may throw: trouble shows up as Closed and a reason.
    /// </summary>
    public interface ILink
    {
        bool IsHost { get; }
        LinkState State { get; }
        Fault Why { get; }
        /// What the friend types to get here. Empty until there is one.
        string Code { get; }
        /// Goes up each time someone new comes onto the line.
        int Peer { get; }
        /// Messages longer than this are not taken.
        int MaxMessage { get; }

        /// Once a frame, before reading.
        void Tick();
        /// False if the line can't take it. For reliable that means the line is no good any more.
        bool SendReliable(byte[] data, int length);
        bool SendLatest(byte[] data, int length);
        /// Copies the next message into the buffer and returns its length, or 0 when there are no more.
        int Receive(byte[] into);
        /// Sends what is queued on its way. Once a frame, after writing.
        void Flush();
        /// Host only: hangs up on whoever is there and waits for someone else.
        void DropPeer();
        /// Hangs up for good. Safe to call twice.
        void Close();
    }

    /// <summary>Makes links of one kind. Whoever can make them registers with <see cref="Together"/>.</summary>
    public interface ILinkMaker
    {
        /// False if this could not work on this copy of the game, so there is no point offering it.
        bool Ready { get; }
        ILink Host();
        ILink Join(string code);
    }
}
