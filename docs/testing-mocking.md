# Testing & Mocking

Because `SqlInterpol` separates query building from database execution, you can unit test your dynamic SQL generation entirely offline without requiring a live database or complex `IDbConnection` mocks.

You can write fast offline unit tests, share multi-dialect test contracts with the specification-driven generator, and execute those same `SqlTestCase` definitions end-to-end against live database connections.

---

## Unit Testing

The core testing package (`SqlInterpol.Testing.Xunit`) provides the primitives necessary to validate query structure, parameters, and performance constraints.

### Installation

```bash
dotnet add package SqlInterpol.Testing.Xunit
```

---

### `SqlTestCase` — Snapshot Testing

`SqlTestCase` orchestrates a strict Act → Assert lifecycle. Construct it with the expected outputs, call `Act()` to run the builder, then call `Assert()` to compare.

`SqlTestCase` has two constructors:

```csharp
// Happy-path: expected SQL, optional parameters, and optional E2E result expectations
new SqlTestCase(
    string[] expectedSql,
    object?[]? expectedParameters = null,
    SqlTestDbData? expectedData = null,
    string? id = null)

// Exception-path: expected throw
new SqlTestCase(Type expectedExceptionType, string? expectedExceptionMessage = null, string? id = null)
```

**Basic SQL assertion:**

```csharp
using SqlInterpol;
using SqlInterpol.Testing.Xunit;
using Xunit;

public class OrderQueryTests
{
    [Fact]
    public void Select_ById_GeneratesCorrectSql()
    {
        var testCase = new SqlTestCase(
            expectedSql: [
                """
                SELECT "Orders"."Id"
                FROM "Orders"
                WHERE "Orders"."order_status" = @p0
                """
            ],
            expectedParameters: ["Active"]
        );

        var db = SqlBuilder.PostgreSql();

        testCase.Act(() =>
        {
            db.Entity<OrderModel>(out var o);
            return db.Append($"""
                SELECT {o.Id}
                FROM {o}
                WHERE {o.Status} = {"Active"}
                """).Build();
        });

        testCase.Assert();
        db.AssertAotIntercepted();
    }
}
```

**Asserting exceptions** (e.g. unsupported dialect feature):

```csharp
[Fact]
public void Returning_OnMySql_ThrowsWhenUnsupported()
{
    var testCase = new SqlTestCase(
        expectedExceptionType: typeof(SqlDialectException)
    );

    var db = SqlBuilder.MySql();

    testCase.Act(() =>
    {
        db.Entity<OrderModel>(out var o);
#pragma warning disable SQLIA05 // Suppress compile-time check to verify runtime SqlDialectException
        return db.Append($"INSERT INTO {o} ({o.Status}) VALUES ({"Active"}) RETURNING {o.Id}").Build();
#pragma warning restore SQLIA05
    });

    testCase.Assert();
}
```

**Asserting batch queries** (when a single `Act` produces multiple `SqlQueryResult` values):

```csharp
testCase.Act(() =>
{
    // Returns IEnumerable<SqlQueryResult>
    var payloads = new[] { new ProductDto { Id = 1 }, new ProductDto { Id = 2 } };
    return db.AppendInsert(p, payloads).BuildBatch();
});
```

---

### `SqlAssert` — Standalone Assertion Helpers

`SqlAssert` provides the normalized comparison methods used internally by `SqlTestCase`. Use them directly in custom tests that don't follow the Act/Assert lifecycle.

```csharp
// Normalises \r\n → \n before comparing (safe for cross-platform CI)
SqlAssert.MatchesSql(expectedSql, result.Sql);

// Asserts equal length and sequence; treats null and DBNull as identical
SqlAssert.MatchesParameters(expectedParams, result.Parameters.Select(p => p.Value).ToArray());
```

---

### `AssertAotIntercepted()` — Pipeline Verification

`db.AssertAotIntercepted()` verifies that the query was routed through the correct compilation pipeline. Its behaviour depends on whether the calling test assembly declares `[SqlInterpolAotEnabledAttribute]`:

| Assembly attribute present? | Assertion |
| :--- | :--- |
| Yes (`AOT_ENABLED` defined) | Fails if the query fell back to the JIT path |
| No (standard JIT project) | Fails if the query was AOT-intercepted unexpectedly |

The attribute is injected automatically by the package's MSBuild targets when you add `AOT_ENABLED` to your project's `DefineConstants`:

```xml
<!-- In your test .csproj -->
<PropertyGroup>
  <DefineConstants>$(DefineConstants);AOT_ENABLED</DefineConstants>
</PropertyGroup>
```

---

### `InspectSegments()` / `InspectScopedVariables()` — Internal State Access

These extension methods expose the builder's internal state under `[InternalsVisibleTo]`, enabling white-box testing of custom preprocessor rules and rewriters without making internals globally public.

```csharp
var db = SqlBuilder.PostgreSql();
db.Entity<Product>(out var p);
db.Append($"SELECT {p.Id} FROM {p} WHERE {p.Price} > {50m}");

// Inspect the raw token stream before Build()
db.InspectSegments(segments =>
{
    Assert.Contains(segments, s => s.HasTag(SqlSegmentTag.SelectKeyword));
    Assert.Contains(segments, s => s.HasTag(SqlSegmentTag.FromKeyword));
});

// Inspect registered entity variable bindings
db.InspectScopedVariables(vars =>
{
    Assert.True(vars.ContainsKey("p"));
});
```

---

### `MockDialect` — Dialect-Agnostic Structural Tests

`MockDialect` (in `SqlInterpol.Testing.Xunit.Dialects`) is a fully-featured test dialect that supports **all** `SqlFeature` values and uses standard double-quote identifiers with `@p` parameters. Use it when you want to test query structure without asserting dialect-specific quoting or transpilation:

```csharp
using SqlInterpol;
using SqlInterpol.Testing.Xunit.Dialects;

var db = new SqlBuilder(new MockDialect());
db.Entity<Product>(out var p);

var result = db.Append($"""
    INSERT INTO {p} ({p.Id}, {p.Name}) VALUES ({1}, {"New"})
    ON CONFLICT {p.Id} DO UPDATE SET {p.Name} = {"Updated"}
    """).Build();

// MockDialect never throws SqlDialectException — safe to assert structure only
Assert.Contains("ON CONFLICT", result.Sql);
```

---

## Specification-Driven Testing

For codebases that support multiple database engines, the `SqlInterpol.Testing.Specifications` package offers a source-generator-backed framework. Instead of rewriting tests for every database, you define a single suite. The Roslyn generator combines your test methods with dialect-specific data to emit fully realized xUnit `[Theory]` classes for each configured dialect.

The package includes a comprehensive set of **pre-built specifications** (like `ISelectTestSuite`, `IWhereTestSuite`, `IUpsertTestSuite`) covering all standard SQL operations. Consume them directly to validate your own custom dialect implementations, or define your own custom specifications for domain-specific queries.

### Installation

```bash
dotnet add package SqlInterpol.Testing.Specifications
```

---

### Key Attributes

| Attribute | Target | Purpose |
| :--- | :--- | :--- |
| `[SqlTestSuite(typeof(IMySpec))]` | Abstract partial class | Links the suite template to its specification interface |
| `[SqlTest("DataPropertyName")]` | Method | Marks the method as the implementation target; generator replaces it with `[Theory][MemberData]` |
| `[SqlGeneratorIgnore]` | Any member | Excludes the member from generator output (required on abstract `CreateBuilder`) |

---

### 1. Defining the Contract (Specification)

Create an interface inheriting from `ISqlTestSuiteBase`. Define `static abstract TheoryData<SqlTestCase>` properties for each test scenario.

```csharp
using SqlInterpol.Testing.Specifications;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace MyApp.Tests.Specifications;

public interface ISelectAsTestSuite : ISqlTestSuiteBase
{
    static abstract TheoryData<SqlTestCase> ProjectionAsLiteralData { get; }
    static abstract TheoryData<SqlTestCase> RawColumnAsProjectionData { get; }
}
```

---

### 2. Implementing the Test Logic

Decorate an abstract partial class with `[SqlTestSuite]` and write tests with `[SqlTest]`. The source generator wires up `[Theory]` and `[MemberData]` in the emitted partial.

```csharp
using SqlInterpol;
using SqlInterpol.Configuration;
using SqlInterpol.Testing.Specifications;
using SqlInterpol.Testing.Xunit;

namespace MyApp.Tests.Specifications;

[SqlTestSuite(typeof(ISelectAsTestSuite))]
public abstract partial class SelectAsTestSuite
{
    [SqlGeneratorIgnore]
    public abstract SqlBuilder CreateBuilder(SqlInterpolOptions? options = null);

    [SqlTest(nameof(ISelectAsTestSuite.ProjectionAsLiteralData))]
    public void SelectAs_LiteralProjection(SqlTestCase testCase)
    {
        var db = CreateBuilder();

        testCase.Act(() =>
        {
            db.Entity<Product>(out var p);
            return db.Append($$"""
                SELECT
                    {{p.Id}} AS ProductId
                FROM {{p}}
                """).Build();
        });

        testCase.Assert();
    }
}
```

---

### 3. Providing the Expected Test Data

Implement the interface for each dialect as a `partial` class. Supply the exact expected SQL and parameters for that dialect. The source generator merges the generated execution code directly into this partial class.

```csharp
using SqlInterpol;
using SqlInterpol.Configuration;
using SqlInterpol.Testing.Specifications;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace MyApp.Tests.Dialects.PostgreSql;

public partial class PostgreSqlSelectAsTestSuite : ISelectAsTestSuite
{
    public SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
        => SqlBuilder.PostgreSql(options);

    public static TheoryData<SqlTestCase> ProjectionAsLiteralData => [
        new SqlTestCase(
            expectedSql: [
                """
                SELECT
                    "Products"."Id" AS "ProductId"
                FROM "Products"
                """
            ]
        )
    ];

    public static TheoryData<SqlTestCase> RawColumnAsProjectionData => [
        new SqlTestCase(
            expectedSql: [
                """
                SELECT
                    "Products"."Id" AS "ProductId"
                FROM "Products"
                """
            ]
        )
    ];
}
```

---

### 4. The Generated Execution Class (Behind the Scenes)

The source generator emits the other half of the `partial` class, wiring the abstract test methods to the `[Theory]` data and providing the standard `Product` fixture model. Clickable source links in the generated output navigate back to the original test data file.

```csharp
// <auto-generated/>
namespace MyApp.Tests.Dialects.PostgreSql;

public partial class PostgreSqlSelectAsTestSuite
{
    protected virtual void ConfigureE2E(SqlTestCase testCase, string testName) { }

    [SqlTable("Products")]
    public class Product
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
    }

    // Ctrl+Click → MyApp.Tests.Dialects.PostgreSql.PostgreSqlSelectAsTestSuite.cs:12
    [Theory]
    [MemberData(nameof(ProjectionAsLiteralData))]
    public void SelectAs_LiteralProjection(SqlTestCase testCase)
    {
        ConfigureE2E(testCase, nameof(SelectAs_LiteralProjection));
        var db = CreateBuilder();

        testCase.Act(() =>
        {
            db.Entity<Product>(out var p);
            return db.Append($$"""
                SELECT
                    {{p.Id}} AS ProductId
                FROM {{p}}
                """).Build();
        });

        testCase.Assert();
    }
}
```

---

## End-to-End (E2E) Database Testing

`SqlTestCase` includes a built-in live execution bridge so the same test case can validate both offline SQL generation and live database execution (column names, row counts, returned or mutated rows, and `OUTPUT` parameters).

### How the E2E Execution Bridge Works

When `SqlTestCase.CurrentConnection.Value` (`AsyncLocal<IDbConnection?>`) is `null`, `testCase.Act(...)` and `testCase.Assert()` run strictly in memory. When an open `IDbConnection` is assigned before `Act(...)`:

1. **Command Binding & Execution:** `Act(...)` builds the `SqlQueryResult`, binds all `SqlQueryParameter` descriptors onto a `DbCommand` (preserving `DbType`, `Direction`, `Size`, `Precision`, and `Scale`), and executes the statement against the active connection.
2. **Post-Mutation Verification (`VerifySql`):** If `SqlTestCase.CurrentVerifySql.Value` or `testCase.ExpectedData?.VerifySql` is provided, `Act(...)` executes the DML statement via `ExecuteNonQuery()`, captures `Output` / `InputOutput` parameter values, and runs the `VerifySql` query to inspect the resulting database rows.
3. **Result-Set Validation (`testCase.Assert.Data()`):** The `testCase.Assert()` extension method (`SqlTestCaseExtensions.Assert`) delegates to `testCase.Assert.Sql()`, `testCase.Assert.Parameters()`, and `testCase.Assert.Data()` on the `SqlTestCase.Assert` property (`SqlTestCaseAssert`). When `ExpectedData` is populated alongside an active connection, `testCase.Assert.Data()` validates the live database response.

### `SqlTestDbData` Properties

| Property | Type | Purpose |
| :--- | :--- | :--- |
| `Columns` | `string[]?` | Expected column names in order (compared case-insensitively across database providers) |
| `RowCount` | `int?` | Expected number of rows returned by a query or affected/verified during execution |
| `Data` | `IEnumerable<object>?` | Expected rows; serialized to JSON honoring `[SqlColumn]` and `[SqlIgnore]` attributes and normalized across dialect boolean (`0`/`1` vs. `true`/`false`) and temporal representations |
| `VerifySql` | `string?` | Optional SQL query executed after an `INSERT`, `UPDATE`, or `DELETE` to fetch and verify mutated rows |
| `OutputParameters` | `object?[]?` | Expected post-execution values for non-input (`Output`, `InputOutput`, `ReturnValue`) parameters in declaration order |

---

### Standalone E2E Test (In-Memory SQLite)

Assign `SqlTestCase.CurrentConnection.Value` inside a `try` / `finally` block (or xUnit fixture lifecycle) so the `AsyncLocal` connection does not leak into offline unit tests:

```csharp
using Microsoft.Data.Sqlite;
using SqlInterpol;
using SqlInterpol.Schema;
using SqlInterpol.Testing.Xunit;
using Xunit;

public class ProductSqliteE2ETests
{
    [SqlTable("Products")]
    public class Product
    {
        public int Id { get; set; }

        [SqlColumn("PROD_NAME")]
        public string Name { get; set; } = "";

        public decimal Price { get; set; }
    }

    [Fact]
    public void Select_FilteredProducts_ExecutesAgainstInMemorySqlite()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();

        using (var seed = connection.CreateCommand())
        {
            seed.CommandText = """
                CREATE TABLE "Products" ("Id" INTEGER PRIMARY KEY, "PROD_NAME" TEXT NOT NULL, "Price" NUMERIC NOT NULL);
                INSERT INTO "Products" ("Id", "PROD_NAME", "Price") VALUES (1, 'Keyboard', 120.00), (2, 'Cable', 15.00);
                """;
            seed.ExecuteNonQuery();
        }

        var testCase = new SqlTestCase(
            expectedSql: [
                """
                SELECT "Products"."Id", "Products"."PROD_NAME", "Products"."Price"
                FROM "Products"
                WHERE "Products"."Price" >= @p1
                """
            ],
            expectedParameters: [50.00m],
            expectedData: new SqlTestDbData
            {
                Columns = ["Id", "PROD_NAME", "Price"],
                RowCount = 1,
                Data = [new Product { Id = 1, Name = "Keyboard", Price = 120.00m }]
            }
        );

        SqlTestCase.CurrentConnection.Value = connection;
        try
        {
            var db = SqlBuilder.SqLite();

            testCase.Act(() =>
            {
                db.Entity<Product>(out var p);
                return db.Append($"""
                    SELECT {p.Id}, {p.Name}, {p.Price}
                    FROM {p}
                    WHERE {p.Price} >= {50.00m}
                    """).Build();
            });

            // Validates SQL snapshot, parameter values, column names, row count, and live row data
            testCase.Assert();
        }
        finally
        {
            SqlTestCase.CurrentConnection.Value = null;
        }
    }
}
```

---

### Reusing Specification Suites for Live E2E (`ConfigureE2E`)

Every class generated by `SqlInterpol.Testing.Generators` emits a `protected virtual void ConfigureE2E(SqlTestCase testCase, string testName)` hook and invokes it at the start of each generated `[Theory]` method.

By declaring your dialect suite as an `abstract partial` base class, you can share one specification implementation across offline unit-test projects and live E2E database projects:

```csharp
using SqlInterpol;
using SqlInterpol.Configuration;
using SqlInterpol.Testing.Xunit;
using Xunit;

// 1. Shared base class: defines expected SQL & parameters once
public abstract partial class PostgreSqlSelectAsTestSuiteBase : ISelectAsTestSuite
{
    public virtual SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
        => SqlBuilder.PostgreSql(options);

    public static TheoryData<SqlTestCase> ProjectionAsLiteralData => [
        new SqlTestCase([
            """
            SELECT
                "Products"."Id" AS "ProductId"
            FROM "Products"
            """
        ])
    ];

    public static TheoryData<SqlTestCase> RawColumnAsProjectionData => [
        new SqlTestCase([
            """
            SELECT
                "Products"."Id" AS "ProductId"
            FROM "Products"
            """
        ])
    ];
}

// 2. Offline Unit/AOT Test Project: runs in-memory with zero database dependencies
public sealed class PostgreSqlSelectAsUnitTests : PostgreSqlSelectAsTestSuiteBase;

// 3. Live E2E Test Project: seeds the database and attaches ExpectedData per test
[Collection("PostgreSql E2E")]
public sealed class PostgreSqlSelectAsE2ETests(MyPostgresFixture fixture)
    : PostgreSqlSelectAsTestSuiteBase, IDisposable
{
    protected override void ConfigureE2E(SqlTestCase testCase, string testName)
    {
        fixture.ResetAndSeedProducts();
        SqlTestCase.CurrentConnection.Value = fixture.Connection;

        testCase.ExpectedData = testName switch
        {
            nameof(SelectAs_LiteralProjection) => new SqlTestDbData
            {
                Columns = ["ProductId"],
                RowCount = 2,
                Data = [new { ProductId = 1 }, new { ProductId = 2 }]
            },
            _ => null
        };
    }

    public void Dispose()
    {
        SqlTestCase.CurrentConnection.Value = null;
        SqlTestCase.CurrentVerifySql.Value = null;
    }
}
```
