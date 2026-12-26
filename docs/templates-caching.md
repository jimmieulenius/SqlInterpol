# Query Templates & CRUD Caching

`ISqlTemplate` (`db.Template(...)`) pre-compiles a query through the dialect pipeline once so hot paths can bind arguments in O(1) time without re-lexing or re-rewriting segments.

## Static Compilation (`SQLIA07` & `SQLIA08`)

- **`SQLIA07` (Warning):** Ensures `db.Template(...)` is stored in a `static readonly` field rather than compiled inside an instance request path.
- **`SQLIA08` (Error):** Prevents capturing single-binding `db.ParameterOut<T>()` / `db.ParameterInOut()` handles inside a shared template.

```csharp
public static class OrderQueries
{
    public static readonly ISqlTemplate ActiveOrders = Compile();

    private static ISqlTemplate Compile()
    {
        var db = SqlBuilder.PostgreSql();
        db.Entity<OrderModel>(out var o);

        return db.Template($"""
            SELECT {o.Id}, {o.CustomerId}
            FROM {o} AS o1
            WHERE {o.CustomerId} = {Sql.Arg("CustId")}
            """);
    }
}

// Execute with db.Append or db.AppendLine (use the same alias "o1" as the template):
var db = conn.CreateSqlBuilder();
db.Entity<OrderModel>(out var o, alias: "o1");
var query = db.AppendLine(OrderQueries.ActiveOrders, new { CustId = customerId })
              .Append($"ORDER BY {o.Id} DESC")
              .Build();
```

> **Dialect Affinity:** An `ISqlTemplate` is compiled for the dialect of the builder that created it (identifier quoting, parameter prefix, and dialect rewrites are baked in). In multi-dialect applications, cache one template instance per `SqlDialectKind` rather than sharing a PostgreSQL-compiled template with a SQL Server or Oracle builder.

## Template Macros (`Sql.Arg` & `Sql.Expand<T>`)

- **`Sql.Arg("PropName")`:** Binds a named property from the runtime arguments object passed to `db.Append(template, args)`. Inline scalar values captured during `db.Template(...)` are also preserved and bound automatically.
- **`Sql.Expand<TDto>(params string[] excludedKeys)`:** Expands DTO properties into `(Col1, Col2) VALUES (...)` for `INSERT` or `Col1 = @p0, ...` for `UPDATE SET`.

## Globally Cached CRUD & Upsert Extensions

`AppendInsert`, `AppendUpdate`, `AppendUpsert`, and `AppendDelete` cache dialect-native templates automatically via `SqlCrudTemplateCache` and support single or composite key selectors (`p.Id`, `(p.TenantId, p.Id)`, or `new { p.TenantId, p.Id }`) as well as single or multi-row payloads:

```csharp
var db = SqlBuilder.PostgreSql();
db.Entity<Product>(out var p);

var upsert = db.AppendUpsert(
    p,
    (p.TenantId, p.Id),
    new ProductDto { TenantId = 1, Id = 42, Name = "Widget", Price = 9.99m }).Build();
```
