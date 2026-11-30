using System;
using System.Collections;
using System.Collections.Generic;

namespace Arena
{
    /// The players by id, kept in id order: what a SortedDictionary<int, Player> offered (the sim, the snapshots and every
    /// look walk them in that order), but its foreach allocates nothing. SortedDictionary's enumerator builds a stack each
    /// time (120 B under Mono), and Game.Players is walked over a thousand places, many per entity per frame.
    public sealed class PlayerMap : IEnumerable<KeyValuePair<int, Player>>
    {
        readonly List<int> keys = new List<int>(4);
        readonly List<Player> values = new List<Player>(4);
        int version;

        public int Count => keys.Count;
        public ValueCollection Values => new ValueCollection(this);
        public KeyCollection Keys => new KeyCollection(this);

        int Find(int id)
        {
            int lo = 0, hi = keys.Count - 1;
            while (lo <= hi)
            {
                int mid = (lo + hi) >> 1, k = keys[mid];
                if (k == id)
                    return mid;
                if (k < id)
                    lo = mid + 1;
                else
                    hi = mid - 1;
            }
            return ~lo;
        }

        public bool ContainsKey(int id) => Find(id) >= 0;

        public bool TryGetValue(int id, out Player p)
        {
            int i = Find(id);
            p = i >= 0 ? values[i] : null;
            return i >= 0;
        }

        public Player this[int id]
        {
            get
            {
                int i = Find(id);
                if (i < 0)
                    throw new KeyNotFoundException("no player " + id);
                return values[i];
            }
            set
            {
                int i = Find(id);
                if (i >= 0)
                    values[i] = value;
                else
                {
                    keys.Insert(~i, id);
                    values.Insert(~i, value);
                }
                version++;
            }
        }

        public void Add(int id, Player p)
        {
            int i = Find(id);
            if (i >= 0)
                throw new ArgumentException("player " + id + " is already in the map");
            keys.Insert(~i, id);
            values.Insert(~i, p);
            version++;
        }

        public bool Remove(int id)
        {
            int i = Find(id);
            if (i < 0)
                return false;
            keys.RemoveAt(i);
            values.RemoveAt(i);
            version++;
            return true;
        }

        public void Clear()
        {
            keys.Clear();
            values.Clear();
            version++;
        }

        public Enumerator GetEnumerator() => new Enumerator(this);
        IEnumerator<KeyValuePair<int, Player>> IEnumerable<KeyValuePair<int, Player>>.GetEnumerator() => GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        /// Walking it while it changes is a bug, as it was with the SortedDictionary: it throws.
        void Check(int v)
        {
            if (v != version)
                throw new InvalidOperationException("Game.Players changed while it was being walked");
        }

        public struct Enumerator : IEnumerator<KeyValuePair<int, Player>>
        {
            readonly PlayerMap m;
            readonly int v;
            int i;

            internal Enumerator(PlayerMap m) { this.m = m; v = m.version; i = -1; }
            public KeyValuePair<int, Player> Current => new KeyValuePair<int, Player>(m.keys[i], m.values[i]);
            object IEnumerator.Current => Current;
            public bool MoveNext() { m.Check(v); return ++i < m.keys.Count; }
            public void Reset() => i = -1;
            public void Dispose() { }
        }

        public struct ValueCollection : IEnumerable<Player>
        {
            readonly PlayerMap m;
            internal ValueCollection(PlayerMap m) { this.m = m; }
            public int Count => m.keys.Count;
            public ValueEnumerator GetEnumerator() => new ValueEnumerator(m);
            IEnumerator<Player> IEnumerable<Player>.GetEnumerator() => GetEnumerator();
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        public struct ValueEnumerator : IEnumerator<Player>
        {
            readonly PlayerMap m;
            readonly int v;
            int i;

            internal ValueEnumerator(PlayerMap m) { this.m = m; v = m == null ? 0 : m.version; i = -1; }
            public Player Current => m.values[i];
            object IEnumerator.Current => Current;
            public bool MoveNext() { m.Check(v); return ++i < m.values.Count; }
            public void Reset() => i = -1;
            public void Dispose() { }
        }

        public struct KeyCollection : IEnumerable<int>
        {
            readonly PlayerMap m;
            internal KeyCollection(PlayerMap m) { this.m = m; }
            public int Count => m.keys.Count;
            public KeyEnumerator GetEnumerator() => new KeyEnumerator(m);
            IEnumerator<int> IEnumerable<int>.GetEnumerator() => GetEnumerator();
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        public struct KeyEnumerator : IEnumerator<int>
        {
            readonly PlayerMap m;
            readonly int v;
            int i;

            internal KeyEnumerator(PlayerMap m) { this.m = m; v = m.version; i = -1; }
            public int Current => m.keys[i];
            object IEnumerator.Current => Current;
            public bool MoveNext() { m.Check(v); return ++i < m.keys.Count; }
            public void Reset() => i = -1;
            public void Dispose() { }
        }
    }
}
