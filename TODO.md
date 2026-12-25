- [x] Fix SqlTemplate after new simplified syntax
- [x] Add AppendUpsert
- [x] Make sure we have unit tests for templates and Append... methods
- [x] EntityAutoAliasing = true by default — rejected (violates WYSIWYG; remains `false` by default)
- [x] Honor CrossDialectSqlTranspilation in AOT and JIT (including UPSERT and native operators)


e2e
---
1. Expand E2E SQL Suites

    - [x] Pick next SQL test suite to roll out (45 executable specification suites rolled out across all 6 dialects; `ConfigureE2E` hook active).

    - [x] Create shared ExpectedData definitions so all 6 dialects assert against the same expected result sets.

    - [x] Add per-dialect seed scripts under Dialects/<Dialect>/<Suite>/Db/Scripts for PostgreSQL, SqlServer, SqLite, MySql, Oracle, and Firebird.

    - [x] Implement *TestSuite classes overriding CreateBuilder and ConfigureE2E, with [Trait("Category", "<Dialect>")], [Trait("Category", "E2E")], and [Collection(...)].

2. Dapper & EF Core E2E Tests

    - [x] Add Dapper E2E tests against live dialect fixtures covering CreateSqlBuilder() auto-detection, MapSqlEntity<T>(), empty-parameter queries, and CancellationToken overloads.

    - [x] Add EF Core E2E tests against live dialect fixtures covering CreateSqlBuilder(), FromSql<TEntity>(), SqlQuery<TResult>() for unmapped DTOs/scalars, ExecuteSqlAsync(), and MapSqlEntity<T>().

    - [x] Verify SqlDialectFactory custom resolver overrides (ProviderResolvers and ConnectionResolvers) across wrapped connections.

3. CI Workflow Automation

    - [x] Nightly schedule trigger (`on.schedule`) — skipped (avoids burning CI minutes when no code changes; manual pre-merge gatekeeper covers active PRs).

    - [x] Require manual `workflow_dispatch` E2E gatekeeper runs for PRs (intentional policy instead of automatic PR triggers).

    - [x] Publish TRX test results and job summaries in CI, uploading `e2e-<dialect>-trx` artifacts on failure for debugging.
