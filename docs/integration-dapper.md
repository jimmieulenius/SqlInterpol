# Dapper Integration

`SqlInterpol.Dapper` extends `IDbConnection` to execute `SqlQueryResult` objects directly with full `DbType`, sizing, and `ParameterOut` / `ParameterInOut` support.

## Query Execution & Output Parameters

```csharp
using System.Data;
using SqlInterpol;
using SqlInterpol.Dapper;

public async Task<(string? Status, decimal Total)> ProcessOrderAsync(
    IDbConnection connection,
    string sku,
    CancellationToken ct = default)
{
    var db = connection.CreateSqlBuilder();

    var skuParam  = db.Parameter(sku, DbType.AnsiString, size: 32);
    var outStatus = db.ParameterOut<string>(size: 50);
    var inOutAmt  = db.ParameterInOut(100.00m, precision: 18, scale: 2);

    var query = db.Append($"CALL process_order({skuParam}, {outStatus}, {inOutAmt})").Build();
    await connection.ExecuteAsync(query, cancellationToken: ct);

    return (outStatus.Value, inOutAmt.Value);
}
```

**Supported Direct Extensions:**
- `QueryAsync<T>` / `Query<T>`
- `QueryFirstOrDefaultAsync<T>` / `QueryFirstOrDefault<T>`
- `QuerySingleAsync<T>` / `QuerySingle<T>`
- `QuerySingleOrDefaultAsync<T>` / `QuerySingleOrDefault<T>`
- `QueryMultipleAsync` / `QueryMultiple`
- `ExecuteAsync` / `Execute`
- `ExecuteScalarAsync<T>` / `ExecuteScalar<T>`

## Entity Column Mapping & Wrapped Connections

- **`SqlInterpolDapperExtensions.MapSqlEntity<T>()`:** Registers `[SqlColumn]` mappings with Dapper at startup (uses reflection; in trimmed Native AOT apps, alias columns explicitly via `SELECT {p.Name} AS {p.Name}` - the `AS` preprocessor automatically switches the right-hand side to `AliasOnly` mode, emitting `"Products"."PROD_NAME" AS "Name"` - or project to a registered DTO via `AS {dto.ProductName}`).
- **Wrapped Connections:** `connection.CreateSqlBuilder()` automatically unwraps decorator `DbConnection` wrappers (`InnerConnection`, `WrappedConnection`, `UnderlyingConnection`), or uses custom `SqlInterpolDapperExtensions.ConnectionResolvers`.
