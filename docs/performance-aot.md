# Performance & AOT

`SqlInterpol` combines `[InterpolatedStringHandler]`, pooled `PendingHole` arrays, a 32-byte `SqlQueryParameter` descriptor, and Roslyn Interceptors to shift SQL parsing and identifier quoting from runtime to compile time.

## Ahead-Of-Time (AOT) Interceptors & Pre-Compiled Templates

- **Direct-Render Fast Path:** Queries without cross-dialect rewrite triggers bypass the runtime lexer and rewriters, emitting pre-quoted SQL chunks and registering typed parameters directly into `SqlContext`.
- **Zero-Boxing Input Overrides:** `db.Parameter(...)` returns a stack-only `SqlQueryInputParameter<T>` `readonly struct` captured without struct boxing, while `SqlBoxCache` avoids boxing `bool` and small `int` values.
- **Interception Verification:** Check `db.LastBuildWasAotIntercepted` after `Build()` (or `db.AssertAotIntercepted()` in `SqlInterpol.Testing.Xunit`).
- **Pre-Compiled Templates & Cached CRUD:** `db.Template(...)` and `AppendInsert` / `AppendUpdate` / `AppendUpsert` / `AppendDelete` run the dialect pipeline once and render in O(1) time.

---

## Verified Benchmark Results

Measured with BenchmarkDotNet v0.14.0 on Windows 11 (.NET 8.0.34, X64 RyuJIT AVX2, `Release`):

```bash
dotnet run --project benchmarks/SqlInterpol.Benchmarks -c Release
```

### 1. Query Building — JIT vs. AOT vs. Template (`QueryBuildBenchmarks`)

| Query Shape | JIT Pipeline | AOT Interceptor | Template | AOT vs. JIT |
| :--- | ---: | ---: | ---: | ---: |
| **`SimpleSelect`** | 4,981 ns / 6.84 KB | **587 ns / 1.79 KB** | **492 ns / 1.80 KB** | **8.5x faster** |
| **`FilteredSelect`** | 8,662 ns / 9.44 KB | **791 ns / 2.59 KB** | **616 ns / 2.25 KB** | **11.0x faster** |
| **`JoinQuery`** | 8,989 ns / 11.23 KB | **872 ns / 2.25 KB** | **493 ns / 1.93 KB** | **10.3x faster** |

### 2. Parameter Path & Reused-Builder Allocations (`ParameterAllocationBenchmarks`)

| Benchmark | Mean | Allocated | Notes |
| :--- | ---: | ---: | :--- |
| **`ZeroParam_ContextOnly`** | 0.86 ns | **0 B** | `SqlQueryParameterCollection.Empty` |
| **`ZeroParam_AotBuild_ReusedBuilder`** | 78.5 ns | **32 B** | `SqlQueryResult` object only |
| **`InputWrapper_NoOverrides_AotBuild`** | 175.6 ns | **176 B** | Zero `db.Parameter(...)` boxing |
| **`InputWrapper_WithDbTypeAndSize_AotBuild`** | 189.0 ns | **232 B** | +56 B metadata sidecar |
| **`FiveParam_AotBuild_ReusedBuilder`** | 309.6 ns | **360 B** | `SqlQueryParameter[5]` + SQL |
| **`ClearAndRebuild_FiveParams_AotBuild`** | 299.7 ns | **360 B** | **0 B** list reallocation |

### 3. Comparison vs. SqlKata & Raw Strings (`ComparisonBenchmarks`)

| Workload | Raw String | `SqlKata` | `SqlInterpol` AOT | `SqlInterpol` Template |
| :--- | ---: | ---: | ---: | ---: |
| **Filtered `SELECT`** | ~0.01 ns / 0 B | 4,797 ns / 17.9 KB | **882 ns / 2.64 KB** | **590 ns / 2.34 KB** |
| **Dynamic `IN` (10)** | 79 ns / 792 B | 6,364 ns / 21.9 KB | **842 ns / 2.73 KB** | - |
| **Aliased `JOIN`** | ~0.00 ns / 0 B | 6,273 ns / 26.8 KB | **1,241 ns / 2.94 KB** | **483 ns / 2.02 KB** |

*`Raw String` represents compile-time constant string literals (~0.00 ns) and manual `string.Join` concatenation (`Dynamic IN`), rather than dynamic `StringBuilder` + `DynamicParameters` construction.*

### 4. Dynamic `IN (...)`, Metadata & Multi-Dialect Pipeline

- **`CollectionBenchmarks` (`IN` clause):** `~650 ns / 1.97 KB` (5 items), `~1.02 µs / 3.67 KB` (25 items), `~2.63 µs / 10.12 KB` (100 items) across PostgreSQL, SQL Server, and MySQL.
- **`EntityMetadataBenchmarks`:** `12.2 ns` generic lookup, `10.7 ns` runtime lookup, `491 ns` (`1.70 KB`) `AddEntityAndBuild`.
- **`MultiDialectBenchmarks` (full runtime rewriter pipeline):** `12.8–17.7 µs` (`5.33-5.38 KB`) across SQL Server, Oracle, SQLite, PostgreSQL, and MySQL.
