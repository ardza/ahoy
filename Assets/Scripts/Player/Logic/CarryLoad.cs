using System.Collections.Generic;

namespace Ahoy
{
    public enum CarrySlot { None, Pocket, RightHand, LeftHand, BothHands }

    /// <summary>
    /// What fits where: two hands and three coat pockets. Pure bookkeeping, no scene objects, so it can be tested
    /// outside Unity. When something doesn't fit, the thing carried longest makes way for it.
    /// </summary>
    public sealed class CarryLoad<T> where T : class
    {
        public const int Pockets = 3;

        struct Entry { public T Item; public ItemSize Size; public CarrySlot Slot; }
        /// Oldest first.
        readonly List<Entry> _entries = new List<Entry>(5);

        public int Count => _entries.Count;
        public T ItemAt(int i) => _entries[i].Item;
        public CarrySlot SlotAt(int i) => _entries[i].Slot;

        public T TwoHanded => Find(CarrySlot.BothHands);
        public T Right => Find(CarrySlot.RightHand);
        public T Left => Find(CarrySlot.LeftHand);
        public bool HandsFull => TwoHanded != null || (Right != null && Left != null);

        /// What Throw and Drop act on: the two-handed load, else the newest hand item, else the newest pocket item.
        public T Active
        {
            get
            {
                for (int i = _entries.Count - 1; i >= 0; i--) if (_entries[i].Slot != CarrySlot.Pocket) return _entries[i].Item;
                return _entries.Count > 0 ? _entries[_entries.Count - 1].Item : null;
            }
        }

        /// True if picking this size up would mean putting something else down.
        public bool WouldSwap(ItemSize size)
        {
            if (size == ItemSize.Pocket) return PocketCount >= Pockets;
            if (size == ItemSize.Small) return HandsFull;
            return TwoHanded != null || Right != null || Left != null;
        }

        /// Adds an item, listing in `evicted` whatever had to be put down first.
        public CarrySlot Add(T item, ItemSize size, List<T> evicted)
        {
            if (item == null || Contains(item)) return CarrySlot.None;
            CarrySlot slot;
            if (size == ItemSize.Pocket)
            {
                if (PocketCount >= Pockets) EvictOldest(CarrySlot.Pocket, CarrySlot.Pocket, evicted);
                slot = CarrySlot.Pocket;
            }
            else if (size == ItemSize.Small)
            {
                EvictAll(CarrySlot.BothHands, evicted);
                if (Right != null && Left != null) EvictOldest(CarrySlot.RightHand, CarrySlot.LeftHand, evicted);
                slot = Right == null ? CarrySlot.RightHand : CarrySlot.LeftHand;
            }
            else
            {
                EvictAll(CarrySlot.BothHands, evicted);
                EvictAll(CarrySlot.RightHand, evicted);
                EvictAll(CarrySlot.LeftHand, evicted);
                slot = CarrySlot.BothHands;
            }
            _entries.Add(new Entry { Item = item, Size = size, Slot = slot });
            return slot;
        }

        public bool Contains(T item)
        {
            foreach (var e in _entries) if (ReferenceEquals(e.Item, item)) return true;
            return false;
        }

        public bool Remove(T item)
        {
            for (int i = 0; i < _entries.Count; i++)
                if (ReferenceEquals(_entries[i].Item, item)) { _entries.RemoveAt(i); return true; }
            return false;
        }

        public void Clear() => _entries.Clear();

        int PocketCount { get { int n = 0; foreach (var e in _entries) if (e.Slot == CarrySlot.Pocket) n++; return n; } }

        T Find(CarrySlot s) { foreach (var e in _entries) if (e.Slot == s) return e.Item; return null; }

        void EvictOldest(CarrySlot a, CarrySlot b, List<T> evicted)
        {
            for (int i = 0; i < _entries.Count; i++)
                if (_entries[i].Slot == a || _entries[i].Slot == b) { evicted.Add(_entries[i].Item); _entries.RemoveAt(i); return; }
        }

        void EvictAll(CarrySlot s, List<T> evicted)
        {
            for (int i = _entries.Count - 1; i >= 0; i--)
                if (_entries[i].Slot == s) { evicted.Add(_entries[i].Item); _entries.RemoveAt(i); }
        }
    }
}
