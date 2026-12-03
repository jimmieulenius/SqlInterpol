using System.Collections;

namespace SqlInterpol;

/// <summary>
/// A zero-allocation, duck-typed immutable collection of compiled <see cref="SqlQueryParameter"/> descriptors.
/// Safe to use as <see langword="default"/>.
/// </summary>
public readonly struct SqlQueryParameterCollection : IReadOnlyList<SqlQueryParameter>
{
    private static readonly SqlQueryParameter[] _emptyArray = Array.Empty<SqlQueryParameter>();

    /// <summary>An empty parameter collection backed by a shared zero-length array.</summary>
    public static readonly SqlQueryParameterCollection Empty = new(_emptyArray);

    private readonly SqlQueryParameter[]? _items;

    /// <summary>
    /// Initializes a new <see cref="SqlQueryParameterCollection"/> wrapping the given backing array.
    /// </summary>
    /// <param name="items">The backing parameter array, or <see langword="null"/> for an empty collection.</param>
    public SqlQueryParameterCollection(SqlQueryParameter[]? items) => _items = items ?? _emptyArray;

    /// <summary>Gets the number of parameters in the collection.</summary>
    public int Count => _items?.Length ?? 0;

    /// <summary>
    /// Returns a <see langword="ref readonly"/> reference to the parameter at <paramref name="index"/>
    /// without copying the 32-byte struct.
    /// </summary>
    /// <param name="index">The zero-based parameter index.</param>
    public ref readonly SqlQueryParameter this[int index] => ref (_items ?? _emptyArray)[index];

    SqlQueryParameter IReadOnlyList<SqlQueryParameter>.this[int index] => (_items ?? _emptyArray)[index];

    /// <summary>
    /// Returns a <see cref="ReadOnlySpan{T}"/> over the backing parameters for bounds-check-eliminated iteration.
    /// </summary>
    public ReadOnlySpan<SqlQueryParameter> AsSpan() => _items.AsSpan();

    /// <summary>Returns a zero-allocation struct enumerator.</summary>
    public Enumerator GetEnumerator() => new(_items);

    IEnumerator<SqlQueryParameter> IEnumerable<SqlQueryParameter>.GetEnumerator() =>
        ((IEnumerable<SqlQueryParameter>)(_items ?? _emptyArray)).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() =>
        (_items ?? _emptyArray).GetEnumerator();

    /// <summary>
    /// Zero-allocation struct enumerator returning <see langword="ref readonly"/> references to avoid struct copies.
    /// </summary>
    public struct Enumerator(SqlQueryParameter[]? items)
    {
        private readonly SqlQueryParameter[]? _items = items;
        private int _index = -1;

        /// <summary>Advances the enumerator to the next parameter.</summary>
        public bool MoveNext() => _items is not null && ++_index < _items.Length;

        /// <summary>Gets a <see langword="ref readonly"/> reference to the current parameter.</summary>
        public ref readonly SqlQueryParameter Current => ref _items![_index];
    }
}
