using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// How the systems find each other. Each owner assigns its slot when it wakes; readers must cope with null.
    /// </summary>
    public static class Links
    {
        public static IPlayer Player;
        public static IRaft Raft;
        public static Camera Camera;
        /// Tilts, shakes and rumbles together. amount 0..1.
        public static Action<float, Vector3> Shake = (amount, where) => { };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Player = null; Raft = null; Camera = null; Shake = (a, w) => { }; }
    }

    public interface IPlayer
    {
        Transform Transform { get; }
        Vector3 Velocity { get; }
        /// What is in the hands and pockets now.
        IReadOnlyList<ItemDef> Held { get; }
        /// Thing the prompt is pointing at, or null.
        IInteractable Focus { get; }
        bool Aiming { get; }
        /// Not aiming, but pressing throw now would land on the raft.
        bool ThrowReady { get; }
        bool InWater { get; }
        /// Knock the captain about. Drops what they hold unless braced.
        void Stumble(Vector3 impulse, float seconds);
        void ControlEnabled(bool on);
        void Teleport(Vector3 pos, float yaw);
        void DropAll();
    }

    public interface IRaft
    {
        Transform Transform { get; }
        IReadOnlyList<ItemDef> Cargo { get; }
        IReadOnlyList<string> Crew { get; }
        int Load { get; }
        /// True if a point is over the raft, for landing throws and the leap.
        bool Contains(Vector3 shipPoint, float margin);
        /// Takes ownership of the object and settles it on board.
        void Take(ItemObject item);
        void Board(string crewId, Transform who);
        event Action<ItemDef> Landed;
        event Action<ItemDef> Lost;
    }

    /// Anything the captain can use with Grab.
    public interface IInteractable
    {
        string Prompt { get; }
        Vector3 PromptPoint { get; }
        /// 0 = instant, otherwise hold time in seconds.
        float HoldSeconds { get; }
        bool CanUse(IPlayer p);
        void Use(IPlayer p);
    }

    /// Something that can be had from further off, or only from closer by, than the ordinary length of an arm.
    public interface IReachable { float Reach { get; } }

    /// A physical item. Items owns spawning; Player attaches and throws it; Raft keeps it.
    [RequireComponent(typeof(Rigidbody))]
    public sealed class ItemObject : MonoBehaviour
    {
        public ItemDef Def;
        public Rigidbody Body;
        public bool Held;
        public bool Aboard;
        /// Its place in ItemCatalog.All, which is what two PCs playing together call it.
        [System.NonSerialized] public int Number = -1;
        /// Time it hit the water, or -1.
        public float WetSince = -1f;
        /// For a lantern: burning. Stays as it was left.
        [System.NonSerialized] public bool Lit = true;
    }

    /// Sound and speech. Audio owns the implementations; anyone may call.
    public static class Sfx
    {
        public static Action<string, Vector3, float> PlayAt = (id, pos, vol) => { };
        public static Action<string, float> PlayUi = (id, vol) => { };
        /// speaker: wren, oda, pip, doc, biscuit. trigger: see docs/build-contract.md.
        public static Action<string, string> Bark = (speaker, trigger) => { };
        /// Raised when a line starts so UI can subtitle it: speaker, text, seconds.
        public static event Action<string, string, float> LineStarted;
        public static void RaiseLine(string speaker, string text, float seconds) => LineStarted?.Invoke(speaker, text, seconds);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { PlayAt = (a, b, c) => { }; PlayUi = (a, b) => { }; Bark = (a, b) => { }; LineStarted = null; }
    }
}
