using System;
using UnityEngine;

namespace Ahoy.UI
{
    /// <summary>One kind of thing on the raft: where it lies on the fan, and what belongs to it.</summary>
    public sealed class CargoKind
    {
        /// What the fan says. / Its sign is kind_ and this.
        public string Name, Id;
        /// Degrees clockwise from the top. Never moves, so that the hands learn it.
        public float Angle;
        /// Item ids, going round clockwise.
        public string[] Things;
    }

    public static class CargoTable
    {
        /// Everything that can lie on the raft. A new item takes one word here, in the kind it belongs to.
        public static readonly CargoKind[] Kinds =
        {
            new CargoKind { Name = "Tools", Id = "tools", Angle = -36f, Things = new[] { "hammer", "saw", "shovel", "oar", "lantern", "spyglass", "pot", "docbag", "pole", "hooks", "torch" } },
            new CargoKind { Name = "Weapons", Id = "weapons", Angle = 36f, Things = new[] { "cutlass", "harpoon", "spear", "keg" } },
            new CargoKind { Name = "Keepsakes", Id = "keepsakes", Angle = 108f, Things = new[] { "pillow", "portrait", "bell", "concertina", "candlestick", "hats", "spoon", "map" } },
            new CargoKind { Name = "Food", Id = "food", Angle = 180f, Things = new[] { "water", "hardtack", "limes", "rum", "fish_silver", "fish_snapper", "fish_tunny", "oysters", "mussels", "crab" } },
            new CargoKind { Name = "Building", Id = "building", Angle = 252f, Things = new[] { "driftwood", "rope", "sailcloth", "tar", "barrel", "blanket", "branch", "vine", "bark", "charcoal" } },
        };

        const int Unsorted = 2;

        /// Which kind, and how far along in it. Something nobody has sorted yet comes last among the keepsakes, rather than not at all.
        public static int KindOf(string id, out int place)
        {
            for (int k = 0; k < Kinds.Length; k++) { place = Array.IndexOf(Kinds[k].Things, id); if (place >= 0) return k; }
            place = Kinds[Unsorted].Things.Length; return Unsorted;
        }
    }

    /// <summary>
    /// Which thing on the raft is pointed at: first a kind, then one of its things, in one movement.
    /// The open kind's things lie to both sides of its own direction, which stays free: letting go there takes nothing. An open kind
    /// stays open until the pointer has rested in the middle, so nobody slips into the one next door.
    /// A stick has only a direction, and rolls round to the thing. A mouse has a place, and can go straight to it.
    /// </summary>
    public sealed class CargoPick
    {
        /// Out from the middle, on the canvas: the kinds, and the things of the open one. / The most things there is room for.
        public const float Inner = 168f, Outer = 318f; public const int Most = 11;
        /// Degrees from the kind's direction to its first thing on either side, and from each to the next.
        const float First = 36f, Step = 29f;
        /// A stick has to go this far out to mean something, and is in the middle inside this.
        const float StickOut = 0.55f, StickIn = 0.35f;
        /// The thumb has to turn this far after opening a kind before it means one of its things, so a crooked push takes nothing.
        const float Turn = 14f;
        /// Past the line between two before it changes over, so that a trembling thumb doesn't flicker.
        const float Cling = 3.5f;
        /// Seconds in the middle before the kinds come back. Until then the last choice stands: a stick springs home before a finger lets go.
        const float Rest = 0.25f;
        /// The mouse, on the canvas: how far one of its pixels goes, how far out it may, where a kind begins, and where the middle ends.
        const float MouseGain = 1.15f, MouseMost = 430f, MouseOut = 84f, MouseIn = 58f, Near = 26f, KindSize = 59f, OtherKind = 0.18f;

        /// The kind pointed at, or -1. / The thing of it pointed at, or -1. / The last to move was a mouse, and where it is.
        public int Kind { get; private set; } = -1;
        public int Thing { get; private set; } = -1;
        public bool Mouse { get; private set; }
        public Vector2 At { get; private set; }
        /// Its things are out.
        public bool Open { get; private set; }

        float _opened, _middle, _other; int _otherKind = -1; bool _turned;

        public void Clear() { Kind = Thing = _otherKind = -1; Mouse = Open = _turned = false; At = Vector2.zero; _middle = _other = 0f; }

        /// Degrees clockwise from the top, for one of this many things.
        public static float AngleOf(int kind, int i, int count)
        {
            int left = Mathf.Min(count, Most) / 2, k = i - left;
            return CargoTable.Kinds[kind].Angle + (k >= 0 ? First + k * Step : -First + (k + 1) * Step);
        }

        public static Vector2 Place(float angle, float far) => new Vector2(Mathf.Sin(angle * Mathf.Deg2Rad), Mathf.Cos(angle * Mathf.Deg2Rad)) * far;

        /// mouse: pixels moved this frame. stick: as it is now. counts: how many things each kind has; for the open one, that must not change.
        public void Tick(int[] counts, Vector2 mouse, Vector2 stick, float dt)
        {
            float push = stick.magnitude;
            if (push >= StickOut) { if (Mouse) { Mouse = false; At = Vector2.zero; } }
            else if (mouse != Vector2.zero && push < StickIn)
            {
                if (!Mouse) { Mouse = true; At = Kind >= 0 ? Thing >= 0 ? Place(AngleOf(Kind, Thing, counts[Kind]), Outer) : Place(CargoTable.Kinds[Kind].Angle, Inner) : Vector2.zero; }
                At = Vector2.ClampMagnitude(At + mouse * MouseGain, MouseMost);
            }
            if (Mouse) WithMouse(counts, dt); else WithStick(counts, stick, push, dt);
        }

        static float Bearing(Vector2 v) => Mathf.Atan2(v.x, v.y) * Mathf.Rad2Deg;
        static float Off(float a, float b) => Mathf.Abs(Mathf.DeltaAngle(a, b));

        void Choose(int kind, int[] counts, float bearing)
        {
            Kind = kind; Thing = -1; Open = counts[kind] > 0; _opened = bearing; _turned = false; _middle = _other = 0f; _otherKind = -1;
        }

        void Home() { Kind = Thing = _otherKind = -1; Open = false; _middle = 0f; }

        int Toward(float bearing)
        {
            int best = 0;
            for (int k = 1; k < CargoTable.Kinds.Length; k++) if (Off(bearing, CargoTable.Kinds[k].Angle) < Off(bearing, CargoTable.Kinds[best].Angle)) best = k;
            if (Kind >= 0 && best != Kind && Off(bearing, CargoTable.Kinds[Kind].Angle) - Off(bearing, CargoTable.Kinds[best].Angle) < Cling * 2f) return Kind;
            return best;
        }

        void WithStick(int[] counts, Vector2 stick, float push, float dt)
        {
            if (push < StickIn) { _middle += dt; if (Kind >= 0 && _middle >= Rest) Home(); return; }
            _middle = 0f;
            if (push < StickOut) return; // on its way in or out
            float a = Bearing(stick);
            if (!Open) { int k = Toward(a); if (k != Kind || counts[k] > 0) Choose(k, counts, a); return; }
            if (!_turned && Off(a, _opened) < Turn) return;
            _turned = true;
            // Its own direction counts as one of them, and is nothing.
            int n = Mathf.Min(counts[Kind], Most), best = -1; float near = Off(a, CargoTable.Kinds[Kind].Angle);
            for (int i = 0; i < n; i++) { float d = Off(a, AngleOf(Kind, i, n)); if (d < near) { near = d; best = i; } }
            float now = Off(a, Thing < 0 ? CargoTable.Kinds[Kind].Angle : AngleOf(Kind, Thing, n));
            if (best != Thing && now - near >= Cling * 2f) Thing = best;
        }

        void WithMouse(int[] counts, float dt)
        {
            float far = At.magnitude, a = Bearing(At);
            if (!Open)
            {
                if (far < MouseIn) { if (Kind >= 0) Home(); }
                else if (far >= MouseOut) { int k = Toward(a); if (k != Kind || counts[k] > 0) Choose(k, counts, a); }
                return;
            }
            // The one it is on, or as good as; far out, the one that way.
            int n = Mathf.Min(counts[Kind], Most), best = -1; float near = KindSize + Near;
            for (int i = 0; i < n; i++) { float d = Vector2.Distance(At, Place(AngleOf(Kind, i, n), Outer)) - (i == Thing ? 8f : 0f); if (d < near) { near = d; best = i; } }
            if (best < 0 && far > Outer) for (int i = 0; i < n; i++) if (Off(a, AngleOf(Kind, i, n)) < Step * 0.5f) best = i;
            Thing = best;
            // Lingering on another kind opens that one; only crossing it doesn't.
            int other = -1;
            if (best < 0) for (int k = 0; k < CargoTable.Kinds.Length; k++) if (k != Kind && Vector2.Distance(At, Place(CargoTable.Kinds[k].Angle, Inner)) < KindSize) other = k;
            _other = other >= 0 && other == _otherKind ? _other + dt : 0f; _otherKind = other;
            if (other >= 0 && _other >= OtherKind) { Choose(other, counts, a); return; }
            _middle = far < MouseIn ? _middle + dt : 0f;
            if (_middle >= Rest) Home();
        }
    }
}
