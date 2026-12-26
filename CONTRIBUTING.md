# Contributing to SqlInterpol

Contributions, bug reports, and dialect improvements are welcome. Please open an issue before submitting large architectural pull requests so design trade-offs can be discussed early.

## Prerequisites

- **.NET 10 SDK** (builds and tests multi-targeted `net8.0`, `net9.0`, and `net10.0` projects as well as `netstandard2.0` analyzers and source generators)
- **Docker** *(optional)* — only needed when running containerized E2E database suites (`PostgreSql`, `SqlServer`, `MySql`, `Oracle`, `Firebird`)

---

## Offline Build & Unit Tests

By default, live E2E database projects are disabled (`RUN_E2E != 'true'`), so building and testing the solution runs offline with no external database containers:

```bash
dotnet build SqlInterpol.slnx --configuration Release
dotnet test SqlInterpol.slnx --no-build --configuration Release
```

Key offline test projects:
- `tests/core/SqlInterpol.Tests.Jit` — Specification matrix executed through the runtime JIT pipeline (`<SqlInterpolDisableAot>true</SqlInterpolDisableAot>`)
- `tests/core/SqlInterpol.Tests.Aot` — Specification matrix compiled through Roslyn AOT Interceptors (`AOT_ENABLED`)
- `tests/core/SqlInterpol.Analyzers.Tests` — Diagnostics tests (`SQLIA01`–`SQLIA09`) and AOT generator/analyzer coexistence tests
- `tests/integrations/SqlInterpol.Dapper.Tests` & `SqlInterpol.EntityFrameworkCore.Tests` — Offline integration unit tests

---

## Running Live End-to-End (E2E) Suites (`RUN_E2E=true`)

The repository includes three live E2E test projects that execute queries, stored procedures, and output parameter bindings against real database engines:

- `tests/core/SqlInterpol.E2E.Tests`
- `tests/integrations/SqlInterpol.Dapper.E2E.Tests`
- `tests/integrations/SqlInterpol.EntityFrameworkCore.E2E.Tests`

Because these projects set `<IsTestProject>false</IsTestProject>` when `RUN_E2E` is unset, enable `RUN_E2E=true` before building and running them.

### 1. Local In-Process SQLite E2E (No Docker Required)

**PowerShell:**
```powershell
$env:RUN_E2E = 'true'
try {
    dotnet test tests/core/SqlInterpol.E2E.Tests -c Release --filter "Category=SqLite"
    dotnet test tests/integrations/SqlInterpol.Dapper.E2E.Tests -c Release --filter "Category=SqLite"
    dotnet test tests/integrations/SqlInterpol.EntityFrameworkCore.E2E.Tests -c Release --filter "Category=SqLite"
}
finally {
    Remove-Item Env:RUN_E2E -ErrorAction SilentlyContinue
    dotnet restore SqlInterpol.slnx -p:RUN_E2E=false
}
```

**Bash:**
```bash
RUN_E2E=true dotnet test tests/core/SqlInterpol.E2E.Tests -c Release --filter "Category=SqLite"
RUN_E2E=true dotnet test tests/integrations/SqlInterpol.Dapper.E2E.Tests -c Release --filter "Category=SqLite"
RUN_E2E=true dotnet test tests/integrations/SqlInterpol.EntityFrameworkCore.E2E.Tests -c Release --filter "Category=SqLite"
dotnet restore SqlInterpol.slnx -p:RUN_E2E=false
```

### 2. Containerized Dialect Suites

Filter by xUnit `Category` trait to target a specific database engine once its container or local service is reachable:

- `Category=PostgreSql` (default `localhost:5432`)
- `Category=SqlServer` (default `localhost:1433`)
- `Category=MySql` (default `localhost:3306`)
- `Category=Oracle` (default `localhost:1521/FREEPDB1`)
- `Category=Firebird` (default `localhost:3050`)

Override any fixture's default connection string via `ConnectionStrings__{Dialect}` environment variables (for example, `ConnectionStrings__PostgreSql` or `ConnectionStrings__SqlServer`).

> **Switching Back to Offline Mode:** After running with `RUN_E2E=true`, unset `RUN_E2E` and run `dotnet restore SqlInterpol.slnx -p:RUN_E2E=false` so MSBuild restores the non-test project graph for standard solution builds.

---

## Running Benchmarks

Always run BenchmarkDotNet in `Release` mode without a debugger attached:

```bash
dotnet run --project benchmarks/SqlInterpol.Benchmarks -c Release
```
