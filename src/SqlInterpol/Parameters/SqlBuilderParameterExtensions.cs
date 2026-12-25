using System.Data;

namespace SqlInterpol;

/// <summary>
/// Convenience factory methods on <see cref="SqlBuilder"/> for authoring typed input overrides
/// and output parameter handles inline within interpolated SQL queries.
/// </summary>
public static class SqlBuilderParameterExtensions
{
    /// <summary>
    /// Wraps an input value in a stack-only <see cref="SqlQueryInputParameter{T}"/> with optional
    /// <see cref="DbType"/>, <see cref="SqlQueryInputParameter{T}.Size"/>,
    /// <see cref="SqlQueryInputParameter{T}.Precision"/>, or <see cref="SqlQueryInputParameter{T}.Scale"/> overrides.
    /// </summary>
    public static SqlQueryInputParameter<T> Parameter<T>(
        this SqlBuilder _,
        T? value,
        DbType? dbType = null,
        int? size = null,
        byte? precision = null,
        byte? scale = null) =>
        new(value, dbType, size, precision, scale);

    /// <summary>
    /// Creates a single-binding <see cref="ParameterDirection.Output"/> parameter handle for stored procedures
    /// or <c>RETURNING INTO</c> clauses. Create a fresh instance per query; do not share across multiple holes or queries.
    /// </summary>
    public static SqlQueryOutputParameter<T> ParameterOut<T>(
        this SqlBuilder _,
        DbType? dbType = null,
        int? size = null,
        byte? precision = null,
        byte? scale = null) =>
        new(ParameterDirection.Output, dbType, size, precision, scale);

    /// <summary>
    /// Creates a single-binding <see cref="ParameterDirection.InputOutput"/> parameter handle with an optional initial value.
    /// Create a fresh instance per query; do not share across multiple holes or queries.
    /// </summary>
    public static SqlQueryOutputParameter<T> ParameterInOut<T>(
        this SqlBuilder _,
        T? initialValue = default,
        DbType? dbType = null,
        int? size = null,
        byte? precision = null,
        byte? scale = null) =>
        new(ParameterDirection.InputOutput, dbType, size, precision, scale, initialValue);
}
