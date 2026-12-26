# SqlInterpol Documentation

Reference guides for `SqlInterpol`, organized by workflow.

## Core Usage

- **[Getting Started](getting-started.md)** — Package installation, dependency injection, and quick-start examples.
- **[Core Query Building](core-query-building.md)** — `SqlBuilder` factories, `Parameter` / `ParameterOut` / `ParameterInOut`, render modifiers, `AS` projection aliasing, window functions, and CTEs.
- **[Schema & Entity Mapping](schema-mapping.md)** — Clean POCOs, Fluent Metadata API, `[SqlTable]` / `[SqlColumn]` attributes, aliasing modes, and `[SqlQuery]` helpers.
- **[Dynamic Queries](dynamic-queries.md)** — Conditional `WHERE` filters, dynamic `IN` collections, allowlisted dynamic columns, and composable subqueries.
- **[Query Templates & CRUD Caching](templates-caching.md)** — Pre-compiled `ISqlTemplate` instances (`Sql.Arg`, `Sql.Expand<T>`) and cached `AppendInsert` / `AppendUpdate` / `AppendUpsert` / `AppendDelete` helpers.
- **[Configuration & Options](configuration-options.md)** — `SqlInterpolOptions`, enum formatting, collection layout, parameter limits, and `OnQueryBuilt` telemetry.

## Integrations

- **[Dapper Integration](integration-dapper.md)** — Direct `IDbConnection` extensions, output parameters, wrapped connections, and `MapSqlEntity<T>()`.
- **[Entity Framework Core Integration](integration-entityframeworkcore.md)** — `FromSql`, `SqlQuery`, `ExecuteSqlAsync`, transaction enlistment, and shared model mappings.
- **[Pure ADO.NET Integration](integration-adonet.md)** — `DbConnection` / `DbCommand` execution extensions and `SqlParameterBinder`.

## Transpilation & Extensibility

- **[Cross-Dialect Transpilation](cross-dialect-transpilation.md)** — Identifier quoting, parameter markers, paging, row locks, `RETURNING`, `ON CONFLICT` upserts, set operations, multi-table DML, `CALL`, and the 6-dialect support matrix.
- **[Extensibility & Dialects](extensibility-dialects.md)** — Custom `ISqlDialect` implementations, `SqlFeature` capabilities, `ISqlExtension`, and `SqlExtensionRegistry`.
- **[Compiler Pipeline, Rewriters & Rendering](pipeline-rewriters.md)** — Custom `ISqlFragment` types, `ISqlPreprocessorRule` macros, `ISqlSegmentRewriter` passes, and custom renderers.

## Diagnostics, AOT & Testing

- **[Roslyn Analyzers](analyzers.md)** — Compile-time rules (`SQLIA01`–`SQLIA09`), source-generator diagnostics (`SQLIG01`–`SQLIG03`, `SQLIG10`), and `.editorconfig` severity tuning.
- **[Performance & AOT](performance-aot.md)** — Roslyn AOT interceptors, zero-boxing parameter paths, and BenchmarkDotNet results.
- **[Testing & Mocking](testing-mocking.md)** — Offline `SqlTestCase` snapshots, `MockDialect`, source-generated multi-dialect specification suites, and live E2E database validation.
