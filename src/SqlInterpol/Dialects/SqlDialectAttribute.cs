using System;
using SqlInterpol.Configuration;

namespace SqlInterpol.Dialects;

/// <summary>
/// Provides compile-time metadata for a SQL dialect, used by the AOT source generator and Roslyn analyzers.
/// Applying this attribute to an <see cref="ISqlDialect"/> implementation lets compile-time analyzers
/// inspect identifier quoting rules and supported <see cref="SqlFeature"/> sets without executing runtime code.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
public sealed class SqlDialectAttribute : Attribute
{
    /// <summary>
    /// Gets the opening identifier quote character used by this dialect.
    /// <para>Examples: <c>[</c> (SQL Server), <c>"</c> (PostgreSQL/SQLite), or <c>`</c> (MySQL).</para>
    /// </summary>
    public required string OpenQuote { get; init; }

    /// <summary>
    /// Gets the closing identifier quote character used by this dialect.
    /// <para>Examples: <c>]</c> (SQL Server), <c>"</c> (PostgreSQL/SQLite), or <c>`</c> (MySQL).</para>
    /// </summary>
    public required string CloseQuote { get; init; }

    /// <summary>
    /// Gets an optional compile-time list of <see cref="SqlFeature"/> values supported by this dialect.
    /// When specified, <c>SQLIA05</c> (<c>UnsupportedDialectFeatureAnalyzer</c>) automatically enforces
    /// feature compatibility at compile time for both built-in and custom dialects.
    /// </summary>
    public SqlFeature[]? SupportedFeatures { get; init; }

    /// <summary>
    /// Optional explicit dialect kind identifier (matching <see cref="ISqlDialect.Kind"/>) when it differs
    /// from the dialect type name without its <c>Dialect</c> / <c>SqlDialect</c> suffix.
    /// </summary>
    public string? Kind { get; init; }
}
