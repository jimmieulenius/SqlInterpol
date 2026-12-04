using System.Collections;

namespace SqlInterpol.Infrastructure;

/// <summary>
/// Thread-safe copy-on-write <see cref="IList{T}"/> optimized for read-heavy static resolver registries.
/// Reads iterate an immutable array snapshot without locking or allocating; mutations synchronize under a lock.
/// </summary>
internal sealed class ThreadSafeResolverList<T> : IList<T>, IReadOnlyList<T>
{
    private readonly object _sync = new();
    private T[] _snapshot = [];

    /// <summary>Gets an immutable point-in-time array snapshot for lock-free, zero-allocation iteration.</summary>
    public T[] Snapshot => Volatile.Read(ref _snapshot);

    public int Count => Volatile.Read(ref _snapshot).Length;

    public bool IsReadOnly => false;

    public T this[int index]
    {
        get => Volatile.Read(ref _snapshot)[index];
        set
        {
            lock (_sync)
            {
                if ((uint)index >= (uint)_snapshot.Length)
                    throw new ArgumentOutOfRangeException(nameof(index));

                var next = (T[])_snapshot.Clone();
                next[index] = value;
                Volatile.Write(ref _snapshot, next);
            }
        }
    }

    public void Add(T item)
    {
        lock (_sync)
        {
            var cur = _snapshot;
            var next = new T[cur.Length + 1];
            Array.Copy(cur, next, cur.Length);
            next[cur.Length] = item;
            Volatile.Write(ref _snapshot, next);
        }
    }

    public void Clear()
    {
        lock (_sync)
        {
            if (_snapshot.Length > 0)
                Volatile.Write(ref _snapshot, []);
        }
    }

    public bool Contains(T item) => IndexOf(item) >= 0;

    public void CopyTo(T[] array, int arrayIndex) =>
        Volatile.Read(ref _snapshot).CopyTo(array, arrayIndex);

    public int IndexOf(T item) =>
        Array.IndexOf(Volatile.Read(ref _snapshot), item);

    public void Insert(int index, T item)
    {
        lock (_sync)
        {
            var cur = _snapshot;
            if ((uint)index > (uint)cur.Length)
                throw new ArgumentOutOfRangeException(nameof(index));

            var next = new T[cur.Length + 1];
            if (index > 0)
                Array.Copy(cur, 0, next, 0, index);
            next[index] = item;
            if (index < cur.Length)
                Array.Copy(cur, index, next, index + 1, cur.Length - index);
            Volatile.Write(ref _snapshot, next);
        }
    }

    public bool Remove(T item)
    {
        lock (_sync)
        {
            var cur = _snapshot;
            int idx = Array.IndexOf(cur, item);
            if (idx < 0)
                return false;

            RemoveAtCore(cur, idx);
            return true;
        }
    }

    public void RemoveAt(int index)
    {
        lock (_sync)
        {
            var cur = _snapshot;
            if ((uint)index >= (uint)cur.Length)
                throw new ArgumentOutOfRangeException(nameof(index));

            RemoveAtCore(cur, index);
        }
    }

    private void RemoveAtCore(T[] cur, int idx)
    {
        if (cur.Length == 1)
        {
            Volatile.Write(ref _snapshot, []);
            return;
        }

        var next = new T[cur.Length - 1];
        if (idx > 0)
            Array.Copy(cur, 0, next, 0, idx);
        if (idx < cur.Length - 1)
            Array.Copy(cur, idx + 1, next, idx, cur.Length - idx - 1);
        Volatile.Write(ref _snapshot, next);
    }

    public IEnumerator<T> GetEnumerator() =>
        ((IEnumerable<T>)Volatile.Read(ref _snapshot)).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() =>
        Volatile.Read(ref _snapshot).GetEnumerator();
}
