using System.Data;

namespace SqlInterpol;

/// <summary>
/// A mutable single-execution handle for <see cref="ParameterDirection.Output"/>,
/// <see cref="ParameterDirection.InputOutput"/>, and <see cref="ParameterDirection.ReturnValue"/> parameters.
/// Create a fresh instance per execution; do not cache across executions or concurrent threads.
/// </summary>
/// <typeparam name="T">The expected CLR type of the returned value.</typeparam>
public sealed class SqlQueryOutputParameter<T> : ISqlQueryOutputTarget
{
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
