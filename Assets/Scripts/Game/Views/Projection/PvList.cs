using System.Collections.Generic;

namespace Arena
{
    /// A list whose items are read and changed in place (`list[i].To = 3`, no copy): what a camera view collects each frame is a hundred thousand
    /// corners and a thousand big runs, and List's copies were a good part of a crowd's frame. `Items` past `Count` is left over from before.
    sealed class PvList<T>
    {
        public T[] Items;
        public int Count;

        public PvList(int room) { Items = new T[room]; }

        public ref T this[int i] => ref Items[i];

        public void Add(in T item)
        {
            if (Count == Items.Length)
                System.Array.Resize(ref Items, Count * 2);
            Items[Count++] = item;
        }

        /// The last `n` go.
        public void Drop(int n) => Count -= n;

        public void Clear() => Count = 0;

        public void Sort(IComparer<T> by) => System.Array.Sort(Items, 0, Count, by);

        public Walk GetEnumerator() => new Walk { of = this, at = -1 };

        public struct Walk
        {
            internal PvList<T> of;
            internal int at;
            public bool MoveNext() => ++at < of.Count;
            public ref T Current => ref of.Items[at];
        }
    }
}
