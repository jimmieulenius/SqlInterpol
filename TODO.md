* Fix SqlTemplate after new simplified syntax
* Add AppendUpsert
* Make sure we have unit tests for templates and Append... methods
* EntityAutoAliasing = true by default - Nope, violates WYSIWYG
* Honor CrossDialectSqlTranspilation in AOT (for example for UPSERT)


e2e
---
1. Expand E2E SQL Suites

    [ ] Pick next SQL test suite to roll out (e.g., Where, Select, or Join) — verify generated *TestSuiteBase exposes the ConfigureE2E hook.

    [ ] Create shared ExpectedData definitions for the new suite so all 6 dialects assert against the same expected result sets.

    [ ] Add per-dialect seed scripts under Dialects/<Dialect>/<Suite>/Db/Scripts for PostgreSQL, SqlServer, SqLite, MySql, Oracle, and Firebird.

    [ ] Implement *TestSuite classes overriding CreateBuilder and ConfigureE2E, with [Trait("Category", "<Dialect>")], [Trait("Category", "E2E")], and [Collection(...)].

2. Dapper & EF Core E2E Tests

    [ ] Add Dapper E2E tests against live dialect fixtures covering CreateSqlBuilder() auto-detection, MapSqlEntity<T>(), empty-parameter queries, and CancellationToken overloads.

    [ ] Add EF Core E2E tests against live dialect fixtures covering CreateSqlBuilder(), FromSql<TEntity>(), SqlQuery<TResult>() for unmapped DTOs/scalars, ExecuteSqlAsync(), and MapSqlEntity<T>().

    [ ] Verify SqlDialectFactory custom resolver overrides (ProviderResolvers and ConnectionResolvers) across wrapped connections.

3. CI Workflow Automation

    [ ] Add a nightly schedule trigger (on.schedule) to Live Database E2E Tests to run all 6 dialects automatically.

    [ ] Add an opt-in PR trigger (e.g., via a run-e2e label or path filters on src/SqlInterpol/Dialects/** and tests/e2e/**).

    [ ] Publish TRX test results and job summaries in CI, uploading e2e-<dialect>.trx artifacts on failure for debugging.