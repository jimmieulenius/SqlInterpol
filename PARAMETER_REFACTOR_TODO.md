# SqlInterpol — Parameter Architecture Redesign TODO

Track progress across all phases of the `SqlQueryParameter` redesign. Update `[ ]` → `[x]` as each step and acceptance gate passes.

---

## Phase 0 — Foundation Types (`src/SqlInterpol/Parameters/`)
*Strictly additive — no existing files modified.*

- [x] `ISqlQueryOutputTarget.cs` — internal output sink interface
- [x] `SqlQueryParameterMetadata.cs` — internal cold-path sidecar (`Direction`, `DbType`, `Size`, `Precision`, `Scale`, `SourceColumn`, `OutputTarget`)
- [x] `SqlOutputConverter.cs` — AOT-safe converter (`null`/`DBNull` check first, `Guid` `byte[]`, `InvariantCulture`, string & underlying-numeric enum parsing)
- [x] `SqlQueryInputParameter.cs` — stack-only `readonly struct` authoring wrapper (read-only properties)
- [x] `SqlQueryOutputParameter.cs` — single-execution output handle (guards against `ParameterDirection.Input`)
- [x] `SqlQueryParameter.cs` — 32-byte `readonly struct` descriptor (`null` stored as `null`, never `DBNull.Value`)
- [x] `SqlQueryParameterCollection.cs` — `default`-safe struct collection (`Empty`, `AsSpan()`, `ref readonly` indexer & enumerator, no `System.Linq`)
- [x] `SqlTypeMap.cs` — `SqlTypeMap<T>` + `SqlDbTypeMap` (`FrozenDictionary`, excluding `DateOnly`/`TimeOnly`/`object`/enums)
- [x] **Gate:** `dotnet build src/SqlInterpol` compiles with 0 warnings; `default(SqlQueryParameterCollection)` is safe on `Count`, `AsSpan()`, `GetEnumerator()`, and throws `IndexOutOfRangeException` on indexers

---

## Phase 0.10 — Extend `SqlSegment`
- [x] Add `public Type? ClrType { get; init; }` and `internal SqlQueryParameterMetadata? Metadata { get; init; }` to `SqlSegment.cs`
- [x] **Gate:** Existing solution still compiles cleanly with 0 warnings

---

## Phase 1 — `ISqlContext`, `SqlContext` & Dialect Name Cache
- [x] Update `ISqlContext.cs` — keep all non-parameter members (`Builder`, `Dialect`, `Renderer`, `Options`), replace `Parameters`/`AddParameter(object?)` with `ParameterCount`, `AddParameter<T>(T?)`, `AddParameter(object?, Type)`, `GetParameters()`, `Reset()`
- [x] Add `internal interface ISqlContextInternal : ISqlContext` with metadata-accepting overloads (avoids `CS0051`)
- [x] Update `SqlContext.cs` — `List<SqlQueryParameter>` backing store, `GetParameters()` returning `Empty` when 0 params, `Reset()` calling `_params.Clear()`
- [x] Implement `ResolveEnumValue<T>` + boxed `Enum` fallback in non-generic `CoreAddParameter` (honors `SqlEnumFormat`, handles `Nullable<TEnum>`, `[Flags]`, and all underlying integer widths)
- [x] Pre-cache parameter names `0..127` in `SqlDialectBase.GetParameterName(int)` with `(uint)` bounds check; bypass cache in `SqlContext` when `Options.ParameterPrefixOverride` is set
- [x] **Gate:** `SqlContext` unit tests pass; null inputs store `null` (not `DBNull.Value`); string & int enums store resolved `ClrType`

---

## Phase 2 — `PendingHole`, Handler Overloads & `SqlSegmentRenderer`
- [x] Extend `PendingHole` in `SqlQueryInterpolatedStringHandler.cs` with `ClrType` and `Metadata`
- [x] Clear used slice (`_holes.AsSpan(0, _count).Clear()`) before `ArrayPool<PendingHole>.Shared.Return(_holes)` in `GrowBuffer` and `TransferSegments`
- [x] Update `AppendFormatted<T>(T, ...)` to always capture `typeof(T)`
- [x] Add `AppendFormatted<T>(SqlQueryInputParameter<T>, ...)` (extracts metadata without boxing wrapper)
- [x] Add `AppendFormatted<T>(SqlQueryOutputParameter<T>, ...)`
- [x] Short-circuit `if (hole.Metadata is not null)` at top of `EvaluateHole`
- [x] Add `SqlBuilder.ProcessValue(object?, Type, SqlQueryParameterMetadata?)` (preserves `SqlSegment or ISqlFragment or ISqlEntityBase` guard)
- [x] Update `SqlSegmentRenderer` to register deferred `Unresolved`/`Parameter` scalars at render time via safe `context is ISqlContextInternal` check
- [x] **Gate:** `byte[]? = null` preserves `ClrType`; `INSERT INTO {{p}} {{entity}}`, bulk `VALUES {{items}}`, and `db.Template(...)` remain intact

---

## Phase 3 — `SqlBuilder.Build()` & `SqlQueryResult`
- [x] Update `SqlBuilder.BuildSegments(...)` to construct `new SqlQueryResult(vsb.ToString(), Context.GetParameters())`
- [x] Replace `record SqlQueryResult` in `src/SqlInterpol/Execution/SqlQueryResult.cs` with `sealed class SqlQueryResult`
- [x] **Gate:** Zero-parameter queries return `SqlQueryParameterCollection.Empty`; N-parameter queries allocate a single `SqlQueryParameter[]`

---

## Phase 4 — Bridges (ADO.NET, Dapper, EF Core) & Test Harness
- [x] Add `src/SqlInterpol/AdoNet/IParameterBinderStrategy.cs` (zero provider assembly dependencies in core)
- [x] Add `src/SqlInterpol/AdoNet/SqlParameterBinder.cs`:
  - [x] `Bind(...)` using `AsSpan()`, converting `null` → `DBNull.Value`
  - [x] Gate `DbType` inference strictly to `p.IsOutput || p.Value is null` when `p.DbType` is null
  - [x] SQL Server `ValidateOutputParameter` guard for unsized `decimal`, `string`, and `byte[]` outputs
  - [x] Positional `ReadOutputParameters(command, collection, bindStartIndex)`
  - [x] Reader-lifecycle output readback (`OutputAwareDbDataReader` or callback) after reader disposal
- [x] Update `SqlInterpolAdoNetExtensions` to delegate to `SqlParameterBinder`
- [x] Implement `OracleParameterBinderStrategy` (`BindByName = true`, `TrimStart(':')`) in Oracle bridge / E2E infrastructure (outside core)
- [x] Update `SqlInterpol.Dapper` (`ToDynamicParameters` with gated `DbType` + `ReadOutputParameters`)
- [x] Update `SqlInterpol.EntityFrameworkCore` (`ToDbParameters` over `AsSpan()`, preserving `Direction`/`Size`/`Precision`/`Scale`)
- [x] Update `SqlInterpol.Testing.Xunit` (`SqlTestCase.Act` & `SqlTestCaseAssert`) for `SqlQueryParameterCollection`
- [x] **Gate:** All 6 dialect E2E suites pass; Npgsql `DateTime.UtcNow` passes; SQL Server output validation & post-reader readback pass; zero `OracleCommand` references in core

---

## Phase 5 — Oracle `RETURNING ... INTO` Rewriter
- [x] Ensure `SqlColumnReference` carries column CLR `Type` from entity metadata
- [x] Add `IsEligibleForReturningInto` guard in `OracleSyntaxRewriter` (allow single-row `INSERT ... VALUES` only; throw `SqlDialectException` on `UPDATE`, `DELETE`, `INSERT ... SELECT`, and multi-row `VALUES`)
- [x] Emit deferred `SqlSegment` output nodes (`SqlSegmentType.Parameter`, `Value = null`, `Direction = Output`, `SourceColumn`, `Size = 4000` for `string`) so renderer assigns sequential indices after `VALUES`
- [x] Synthesize single-row result when `reader.FieldCount == 0` and `SourceColumn` output parameters exist (bridge + `SqlTestCase.Act`)
- [x] Update `OracleInsertTestSuiteBase` (`ReturningSingleData` / `ReturningMultipleData`) and un-skip both tests in `OracleInsertTestSuite.cs`
- [x] **Gate:** Oracle `ReturningSingle` & `ReturningMultiple` pass E2E; `UPDATE`/`DELETE`/multi-row `INSERT` `RETURNING` throw `SqlDialectException`

---

## Phase 6 — AOT Source Generator (`SqlInterpol.Generators`)
- [x] Inspect `SqlAotInterceptorGenerator.Emitter.cs` for `GetSegment`/`GetRawObject` and `ITypeSymbol` extraction
- [x] Emit typed `AddParameter<ExactType>(...)` using Roslyn `ITypeSymbol`
- [x] Support `SqlQueryInputParameter<T>` and `SqlQueryOutputParameter<T>` holes in AOT interceptors
- [x] Update generator snapshot tests in `SqlInterpol.Generators.Tests`
- [x] **Gate:** All `IsAotIntercepted == true` tests pass; chained `Append(...)` calls sequence parameter names cleanly with 0 string allocations

---

## Phase 7 — Convenience API
- [x] Add `SqlBuilderParameterExtensions` (`db.Parameter(...)`, `db.ParameterOut<T>(...)`, `db.InOut<T>(...)`)
- [x] Add unit tests covering `In`, `Out`, and `InOut` overloads

---

## Phase 8 — Cleanup, Test Migration & Benchmarks
- [x] Remove legacy untyped `Dictionary` parameter members and dead helpers
- [x] Migrate remaining unit/E2E parameter assertions across test projects
- [x] Verify allocation targets in `benchmarks/`:
  - [x] 0-parameter query: 0 B in parameter path (0 B in `ZeroParam_ContextOnly`; 32 B `SqlQueryResult` only in `ZeroParam_AotBuild_ReusedBuilder`)
  - [x] 5-parameter input query: 1 × `SqlQueryParameter[5]` + SQL string only (240 B context / 360 B full build, down from 288 B / 408 B)
  - [x] `SqlQueryInputParameter<T>`: zero wrapper struct boxing (176 B no overrides / 232 B with metadata, down from 200 B / 256 B)
  - [x] `SqlBuilder.Clear()` + rebuild: 0 B list reallocation (360 B == reused builder)
- [x] **Gate:** Full `dotnet test` (unit + generator + 6-dialect E2E) green
