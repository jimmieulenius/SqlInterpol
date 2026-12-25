# Pure ADO.NET Integration

`SqlInterpol.AdoNet` (included in `SqlInterpol`) extends `DbConnection` and `DbCommand` to execute `SqlQueryResult` instances directly with native `DbParameter` binding and automatic output parameter readback.

## Query Execution

```csharp
using System.Data.Common;
using SqlInterpol;
using SqlInterpol.AdoNet;

public async Task<List<Product>> GetProductsAsync(
    DbConnection connection,
    decimal minPrice,
    CancellationToken ct = default)
{
    var db = connection.CreateSqlBuilder();
    db.Entity<Product>(out var p);

    var query = db.Append($"""
        SELECT {p.Id}, {p.Name}, {p.Price}
        FROM {p}
        WHERE {p.Price} >= {minPrice}
        """).Build();

    await using var reader = await connection.ExecuteReaderAsync(query, cancellationToken: ct);
    var products = new List<Product>();
    while (await reader.ReadAsync(ct))
    {
        products.Add(new Product
        {
            Id = reader.GetInt32(0),
            Name = reader.GetString(1),
            Price = reader.GetDecimal(2)
        });
    }
    return products;
}
```

**Supported Extensions (`DbConnection` & `DbCommand`):** `ExecuteNonQuery[Async]`, `ExecuteScalar[Async]`, `ExecuteReader[Async]`, and `command.BindParameters(query)`.

## Output & InputOutput Parameters

```csharp
var db = connection.CreateSqlBuilder();
var status = db.ParameterOut<string>(size: 50);
var total  = db.ParameterInOut(100.00m, precision: 18, scale: 2);

var query = db.Append($"CALL apply_order_discount({orderId}, {status}, {total})").Build();
await connection.ExecuteNonQueryAsync(query);

// For manual DbCommand lifecycles, call SqlParameterBinder.Bind(...) before execution
// and SqlParameterBinder.ReadOutputParameters(cmd, query.Parameters, startIndex) after execution.
```

## Dialect Auto-Detection & Wrapped Connections

`connection.CreateSqlBuilder()` walks the `IDbConnection` type hierarchy and automatically unwraps decorator wrappers (`InnerConnection`, `WrappedConnection`, `UnderlyingConnection`). Custom drivers can be registered via `SqlInterpolAdoNetExtensions.ConnectionResolvers.Add(...)`.
