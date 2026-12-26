# Roslyn Analyzers

`SqlInterpol` ships a Roslyn Analyzer package (`SqlInterpol.Analyzers`) that provides real-time diagnostics in Visual Studio, Rider, VS Code, and `dotnet build`. The analyzers are bundled automatically when you install the core `SqlInterpol` package.

Severities can be customized per-project via `.editorconfig`:
```ini
[*.cs]
dotnet_diagnostic.SQLIA01.severity = error
dotnet_diagnostic.SQLIA07.severity = none
```

---

## Summary Table

| ID | Default Severity | Category | Summary |
| :--- | :--- | :--- | :--- |
| **`SQLIA01`** | Warning | Security | Raw string or variable passed to `Append` instead of an interpolated string |
| **`SQLIA02`** | Error | Correctness | DTO property passed to `Sql.BuildAssignments` does not exist on entity |
| **`SQLIA03`** | Warning | Correctness | Hardcoded column name in `.Column(...)` / `.OrderBy(...)` does not exist on entity |
| **`SQLIA04`** | Error | Usage | Unintentional `.ToString()` / `.GetHashCode()` / `.GetType()` call on a SQL object inside a query hole |
| **`SQLIA05`** | Error | Usage | SQL feature (`RETURNING`, `FOR UPDATE`, `FOR SHARE`, etc.) unsupported by dialect |
| **`SQLIA06`** | Error | Validation | Concrete `ISqlDialect` class is missing `[SqlDialect]` attribute |
| **`SQLIA07`** | Warning | Performance | `db.Template(...)` initialized on a non-static execution path |
| **`SQLIA08`** | Error | Correctness | `SqlQueryOutputParameter<T>` bound to multiple holes, reused across queries/loops, or captured in `db.Template(...)` |
| **`SQLIA09`** | Error | Correctness | Detached column/proxy local or unregistered cross-method entity member interpolated without `p.Column(...)` |

---

## Diagnostics Reference

### SQLIA01 — Require Interpolated String
**Severity:** Warning | **Category:** Security

Passing a raw `string` variable, literal, or `+` concatenation directly to `Append()` or `AppendLine()` bypasses parameterization. Use an interpolated string (`$"..."`), and wrap validated SQL keywords in `Sql.Raw(...)` when needed.

### SQLIA02 — Build Assignments Mismatch
**Severity:** Error | **Category:** Correctness

Raised when a DTO passed to `Sql.BuildAssignments(entity, dto, db.Context)` contains a public non-`[SqlIgnore]` property that does not exist on the target entity.

### SQLIA03 — String Column Mismatch
**Severity:** Warning | **Category:** Correctness

Raised when a string literal passed to `p.Column("...")`, `p.OrderBy("...")`, or `p.OrderByDescending("...")` does not match any property or `[SqlColumn]` name on the entity.

### SQLIA04 — Unintentional System Method Call
**Severity:** Error | **Category:** Usage

Raised when `.ToString()`, `.GetType()`, `.GetHashCode()`, or `.Equals()` is called on an entity proxy, `ISqlFragment`, `ISqlQuery`, or parameter wrapper inside a `SqlQueryInterpolatedStringHandler` hole.

### SQLIA05 — Unsupported Dialect Feature
**Severity:** Error | **Category:** Usage

Raised when a SQL feature used in an interpolated query is not supported by the statically known `SqlBuilder` dialect (for example, `RETURNING` on MySQL or `FOR UPDATE` on SQLite).

### SQLIA06 — Missing `[SqlDialect]` Attribute
**Severity:** Error | **Category:** Validation

Raised when a concrete class implementing `ISqlDialect` omits `[SqlDialect(OpenQuote = "...", CloseQuote = "...")]`, which is required by the AOT source generator.

### SQLIA07 — Template Initialized on Execution Path
**Severity:** Warning | **Category:** Performance

Raised when `db.Template(...)` is called inside a non-static method rather than cached in a `static readonly` field (or `[GlobalSetup]` benchmark method).

### SQLIA08 — Invalid Reuse of Output Parameter Handle
**Severity:** Error | **Category:** Correctness

Raised when a `SqlQueryOutputParameter<T>` handle created via `db.ParameterOut<T>(...)` or `db.ParameterInOut(...)` is bound to more than one hole on the same execution path, declared outside a loop and bound inside it, or captured inside `db.Template(...)`.

```csharp
var db = SqlBuilder.PostgreSql();

// Allowed: fresh output handle per call; pass stepOneStatus.Value as input to subsequent queries
var stepOneStatus = db.ParameterOut<string>(size: 50);
var q1 = db.Append($"CALL step_one({orderId}, {stepOneStatus})").Build();
await connection.ExecuteAsync(q1);

var stepTwoStatus = db.ParameterOut<string>(size: 50);
var q2 = db.Append($"CALL step_two({orderId}, {stepOneStatus.Value}, {stepTwoStatus})").Build();
await connection.ExecuteAsync(q2);
```

Mutually exclusive `if` / `else` branches, `switch` arms, early-return guards, reassigning a fresh `db.ParameterOut<T>()` per loop iteration, and reusing input-only `db.Parameter(...)` structs are all allowed.

### SQLIA09 — Unregistered Entity or Detached Column Reference
**Severity:** Error | **Category:** Correctness

Raised when an entity proxy property is detached into a local variable (such as a switch expression assigned to `object sortRef`) or when a member of an entity parameter passed across a method boundary is interpolated directly inside a SQL string without `p.Column(p.Property)`. Because `[CallerArgumentExpression]` only sees the local identifier name, those holes would otherwise silently parameterize a default CLR value (`0` or `null`).

```csharp
// Avoid (triggers SQLIA09 - captures "sortRef", parameterizes 0m):
// object sortRef = byPrice ? p.Price : p.CreatedAt;
// db.Append($"ORDER BY {sortRef}");

// Fix: wrap in p.Column(...) so column metadata is preserved
ISqlFragment sortCol = byPrice ? p.Column(p.Price) : p.Column(p.CreatedAt);
db.Append($"ORDER BY {sortCol} DESC");
```

---

## Source Generator Diagnostics

The bundled AOT and `[SqlQuery]` source generators emit the following build diagnostics:

| ID | Default Severity | Category | Summary |
| :--- | :--- | :--- | :--- |
| **`SQLIG01`** | Error | Usage | Class containing a `[SqlQuery]` method must be declared `static` (C# `CS0260` also requires `partial` so the generated wrapper can merge) |
| **`SQLIG02`** | Error | Usage | `[SqlQuery]` method must not declare `this` on its `SqlBuilder` parameter (the generator emits the extension wrapper) |
| **`SQLIG03`** | Warning | Configuration | AOT interceptor generation disabled via `<SqlInterpolDisableAot>`; falling back to runtime JIT compilation |
| **`SQLIG10`** | Warning | Performance | `Append` / `AppendLine` call contains a dynamic construct that cannot be AOT-intercepted and falls back to the runtime JIT pipeline |
