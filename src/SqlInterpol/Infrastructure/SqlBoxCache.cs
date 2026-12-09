using System.Runtime.CompilerServices;

namespace SqlInterpol.Infrastructure;

/// <summary>
/// Caches immutable boxed representations for <see cref="bool"/> and common small <see cref="int"/> parameter values
/// (<c>-1</c> through <c>256</c>) to avoid per-parameter heap allocations on hot query paths.
/// </summary>
internal static class SqlBoxCache
{
    private static readonly object s_true = true;
    private static readonly object s_false = false;
    private static readonly object[] s_smallInts = CreateSmallInts();

    private static object[] CreateSmallInts()
    {
        var arr = new object[258];
        for (int i = 0; i < arr.Length; i++)
            arr[i] = i - 1;
        return arr;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static object? Box<T>(T value)
    {
        if (typeof(T) == typeof(bool))
            return Unsafe.As<T, bool>(ref value) ? s_true : s_false;

        if (typeof(T) == typeof(int))
        {
            int v = Unsafe.As<T, int>(ref value);
            if ((uint)(v + 1) < (uint)s_smallInts.Length)
                return s_smallInts[v + 1];
            return v;
        }

        return value;
    }
}
