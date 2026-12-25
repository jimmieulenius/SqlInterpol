using System.Data;
using System.Threading;

namespace SqlInterpol;

internal interface ISqlClaimableOutputParameter : ISqlQueryOutputTarget
{
    ParameterDirection Direction { get; }
    DbType? DbType { get; }
    int? Size { get; }
    byte? Precision { get; }
    byte? Scale { get; }
    Type ValueClrType { get; }
    object? InitialInputValue { get; }
    void ClaimForQueryHole();
}

/// <summary>
/// A mutable single-binding handle for <see cref="ParameterDirection.Output"/>,
/// <see cref="ParameterDirection.InputOutput"/>, and <see cref="ParameterDirection.ReturnValue"/> parameters.
/// Create a fresh instance per query hole; once bound into a built <see cref="SqlQueryResult"/>, that result
/// remains safe to re-execute on transient database retries.
/// </summary>
/// <typeparam name="T">The expected CLR type of the returned value.</typeparam>
public sealed class SqlQueryOutputParameter<T> : ISqlClaimableOutputParameter
{
    private int _isBoundToHole;

    /// <summary>Gets the current or database-returned value.</summary>
    public T? Value { get; private set; }

    /// <summary>Gets the ADO.NET parameter direction.</summary>
    public ParameterDirection Direction { get; }

    /// <summary>Gets the optional explicit <see cref="System.Data.DbType"/> override.</summary>
    public DbType? DbType { get; }

    /// <summary>Gets the optional explicit parameter buffer size.</summary>
    public int? Size { get; }

    /// <summary>Gets the optional explicit numeric precision.</summary>
    public byte? Precision { get; }

    /// <summary>Gets the optional explicit numeric scale.</summary>
    public byte? Scale { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="SqlQueryOutputParameter{T}"/> class.
    /// </summary>
    /// <param name="direction">The parameter direction (must not be <see cref="ParameterDirection.Input"/>).</param>
    /// <param name="dbType">Optional explicit <see cref="System.Data.DbType"/> override.</param>
    /// <param name="size">Optional explicit parameter buffer size.</param>
    /// <param name="precision">Optional explicit numeric precision.</param>
    /// <param name="scale">Optional explicit numeric scale.</param>
    /// <param name="initialValue">Optional initial value for <see cref="ParameterDirection.InputOutput"/> parameters.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="direction"/> is <see cref="ParameterDirection.Input"/>.</exception>
    public SqlQueryOutputParameter(
        ParameterDirection direction = ParameterDirection.Output,
        DbType? dbType = null,
        int? size = null,
        byte? precision = null,
        byte? scale = null,
        T? initialValue = default)
    {
        if (direction == ParameterDirection.Input)
        {
            throw new ArgumentException(
                "Use SqlQueryInputParameter<T> for input-only parameters. " +
                "SqlQueryOutputParameter<T> is for Output, InputOutput, and ReturnValue.",
                nameof(direction));
        }

        Direction = direction;
        DbType = dbType;
        Size = size;
        Precision = precision;
        Scale = scale;
        Value = initialValue;
    }

    internal void ClaimForQueryHole()
    {
        if (Interlocked.Exchange(ref _isBoundToHole, 1) != 0)
        {
            throw new InvalidOperationException(
                $"This SqlQueryOutputParameter<{typeof(T).Name}> ({Direction}) instance has already been bound to a query hole. " +
                "Create a fresh handle via db.ParameterOut<T>() or db.ParameterInOut<T>() for each parameter hole or query.");
        }
    }

    Type ISqlClaimableOutputParameter.ValueClrType => typeof(T);
    object? ISqlClaimableOutputParameter.InitialInputValue => Direction == ParameterDirection.InputOutput ? Value : null;
    void ISqlClaimableOutputParameter.ClaimForQueryHole() => ClaimForQueryHole();

    void ISqlQueryOutputTarget.SetDatabaseValue(object? raw)
    {
        if (raw is null or DBNull)
        {
            Value = default;
            return;
        }

        Value = SqlOutputConverter.ConvertFromDb<T>(raw);
    }

    object? ISqlQueryOutputTarget.GetDatabaseValue() => Value;
}
