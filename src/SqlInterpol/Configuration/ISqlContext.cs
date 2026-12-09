using SqlInterpol.Dialects;

namespace SqlInterpol.Configuration;

/// <summary>
/// Holds the runtime state for an active SQL build: the active dialect, configuration options,
/// and the accumulated typed parameter list.
/// </summary>
/// <seealso cref="SqlContext"/>
public interface ISqlContext
{
    /// <summary>Gets the active SQL dialect that controls identifier quoting, parameter formatting, and feature support.</summary>
    ISqlDialect Dialect { get; }

    /// <summary>Gets the configuration options for this builder context.</summary>
    SqlInterpolOptions Options { get; }

    /// <summary>Gets the number of parameters currently registered in this context.</summary>
    int ParameterCount { get; }

    /// <summary>
    /// Registers a typed input parameter and returns its generated placeholder name (e.g. <c>@p0</c>).
    /// The declared CLR type is preserved even when <paramref name="value"/> is <see langword="null"/>.
    /// </summary>
    /// <typeparam name="T">The declared CLR type of the parameter value.</typeparam>
    /// <param name="value">The value to register.</param>
    /// <returns>The generated parameter placeholder ready for embedding in the SQL string.</returns>
    string AddParameter<T>(T value);

    /// <summary>
    /// Registers a pre-boxed input parameter with an explicit CLR type declaration and returns its placeholder name.
    /// </summary>
    /// <param name="value">The value to register, or <see langword="null"/>.</param>
    /// <param name="clrType">The declared CLR type of the parameter.</param>
    /// <returns>The generated parameter placeholder ready for embedding in the SQL string.</returns>
    string AddParameter(object? value, Type clrType);

    /// <summary>
    /// Materializes the accumulated parameters as an immutable <see cref="SqlQueryParameterCollection"/>.
    /// </summary>
    SqlQueryParameterCollection GetParameters();

    /// <summary>
    /// Clears the accumulated parameters and resets internal state, preparing the context for the next query.
    /// </summary>
    void Reset();
}

/// <summary>
/// Internal extension of <see cref="ISqlContext"/> exposing metadata-aware parameter registration
/// without leaking <see cref="SqlQueryParameterMetadata"/> on public interfaces.
/// </summary>
internal interface ISqlContextInternal : ISqlContext
{
    string AddParameter<T>(T value, SqlQueryParameterMetadata? metadata);
    string AddParameter(object? value, Type clrType, SqlQueryParameterMetadata? metadata);
    bool TryGetParameter(string name, out SqlQueryParameter parameter);
}
