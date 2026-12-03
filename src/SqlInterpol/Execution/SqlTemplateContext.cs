using SqlInterpol.Configuration;
using SqlInterpol.Dialects;

namespace SqlInterpol.Execution;

/// <summary>
/// A lightweight <see cref="ISqlContext"/> that intercepts <see cref="AddParameter{T}"/> calls
/// to emit positional format-string placeholders (<c>{0}</c>, <c>{1}</c>, …) instead of
/// dialect-specific parameter names.
/// </summary>
internal sealed class SqlTemplateContext : ISqlContext
{
    private int _index;

    /// <inheritdoc />
    public ISqlDialect Dialect { get; }

    /// <inheritdoc />
    public SqlInterpolOptions Options { get; }

    /// <inheritdoc />
    public int ParameterCount => _index;

    /// <summary>
    /// Initializes a new <see cref="SqlTemplateContext"/> for the given dialect and options.
    /// </summary>
    /// <param name="dialect">The active SQL dialect used for identifier quoting and rendering.</param>
    /// <param name="options">The configuration options (rewriters, renderer, etc.) for the pipeline run.</param>
    public SqlTemplateContext(ISqlDialect dialect, SqlInterpolOptions options)
    {
        Dialect = dialect;
        Options = options;
    }

    /// <inheritdoc />
    public string AddParameter<T>(T value) => $"{{{_index++}}}";

    /// <inheritdoc />
    public string AddParameter(object? value, Type clrType) => $"{{{_index++}}}";

    /// <inheritdoc />
    public SqlQueryParameterCollection GetParameters() => SqlQueryParameterCollection.Empty;

    /// <inheritdoc />
    public void Reset() => _index = 0;
}
