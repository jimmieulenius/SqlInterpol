namespace SqlInterpol.Configuration;

/// <summary>
/// Enumerates optional SQL features that may or may not be supported by a given dialect.
/// </summary>
public enum SqlFeature
{
    /// <summary><c>FOR UPDATE</c> row-level locking. Supported by PostgreSQL, MySQL, Oracle.</summary>
    ForUpdate,

    /// <summary><c>FOR SHARE</c> shared row-level locking. Supported by PostgreSQL.</summary>
    ForShare,

    /// <summary><c>RETURNING</c> clause for retrieving values from DML statements. Supported by PostgreSQL, Firebird.</summary>
    Returning,

    /// <summary><c>RETURNING ... INTO</c> clause for binding DML output values into parameters. Supported by Oracle.</summary>
    ReturningInto,

    /// <summary><c>ON CONFLICT</c> upsert syntax. Supported by PostgreSQL, SQLite.</summary>
    OnConflict,

    /// <summary><c>SELECT INTO</c> for creating a new table from a query result. Supported by SQL Server, PostgreSQL.</summary>
    SelectInto,

    /// <summary><c>DELETE</c> statement with multiple tables (e.g. DELETE FROM ... FROM ...).</summary>
    MultiTableDelete,

    /// <summary><c>UPDATE</c> statement with multiple tables (e.g. UPDATE ... FROM ...).</summary>
    MultiTableUpdate,

    /// <summary><c>DELETE</c> statement with a target table alias. Supported natively by PostgreSQL, and transpiled by SQL Server/MySQL.</summary>
    DeleteAs,

    /// <summary><c>UPDATE</c> statement with a target table alias. Supported natively by PostgreSQL and MySQL.</summary>
    UpdateAs,

    /// <summary>
    /// Indicates the dialect natively supports updatable inline views (e.g., UPDATE (SELECT ...) SET ...).
    /// If unsupported, the rendering engine will automatically safely rewrite the inline view into a CTE.
    /// Supported natively by MySQL and Oracle.
    /// </summary>
    UpdatableInlineViews,

    /// <summary>
    /// <c>CREATE TABLE AS SELECT</c> syntax. 
    /// Used as a fallback for dialects that do not support <c>SELECT INTO</c>.
    /// </summary>
    CreateTableAsSelect,

    /// <summary>
    /// Schema-qualified table names (e.g. <c>schema.table</c>).
    /// Supported by PostgreSQL, SQL Server, MySQL, and Oracle; omitted by Firebird and SQLite.
    /// </summary>
    Schemas,

    /// <summary>
    /// Native ANSI <c>CALL procedure(args)</c> stored procedure invocation syntax.
    /// Supported natively by PostgreSQL, MySQL, SQLite, and Firebird.
    /// </summary>
    Call,

    /// <summary>
    /// Trailing statement-terminating semicolons (<c>;</c>) on single non-block SQL statements.
    /// Omitted by dialects such as Oracle (ODP.NET rejects trailing <c>;</c> outside PL/SQL blocks).
    /// </summary>
    TrailingStatementSemicolon,

    /// <summary>
    /// Untyped parameter placeholders in <c>SELECT</c> projection lists without an explicit <c>CAST</c>.
    /// Omitted by dialects such as Firebird (which requires explicit <c>CAST(@pN AS type)</c>).
    /// </summary>
    UntypedSelectParameters,

    /// <summary>
    /// Multi-row <c>INSERT ... VALUES (...), (...)</c> row-value constructor lists.
    /// Omitted by dialects such as Firebird 3.0 (which transpiles via <c>SELECT ... FROM RDB$DATABASE UNION ALL</c>).
    /// </summary>
    MultiRowInsertValues,

    /// <summary>
    /// Indicates the dialect supports updating a Common Table Expression target directly
    /// (e.g., <c>WITH cte AS (...) UPDATE cte SET ...</c>). Supported natively by SQL Server.
    /// </summary>
    UpdatableCtes,

    /// <summary><c>INTERSECT</c> set operator. Omitted by dialects such as Firebird 3.0.</summary>
    Intersect,

    /// <summary><c>EXCEPT</c> (or <c>MINUS</c>) set operator. Omitted by dialects such as Firebird 3.0.</summary>
    Except
}