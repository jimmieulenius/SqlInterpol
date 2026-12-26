# Getting Started

`SqlInterpol` translates type-safe C# interpolated strings into dialect-specific SQL and strongly-typed database parameters.

## 1. Installation

- **Core Engine & Pure ADO.NET:** `dotnet add package SqlInterpol`
- **Dapper Integration:** `dotnet add package SqlInterpol.Dapper`
- **EF Core Integration:** `dotnet add package SqlInterpol.EntityFrameworkCore`

The core package bundles the Roslyn Analyzers (`SQLIA01`-`SQLIA09`) and AOT Interceptor source generator automatically.

## 2. Global Configuration (Optional)

```csharp
services.AddSqlInterpol(options =>
{
    options.CollectionLayout = SqlCollectionLayout.Vertical;
    options.EnumFormat = SqlEnumFormat.String;
});
```

## 3. Quick Start Examples

### Dapper

```csharp
using System.Data;
using SqlInterpol;
using SqlInterpol.Dapper;

public async Task<Product> GetProductAsync(IDbConnection connection, int id)
{
    var db = connection.CreateSqlBuilder();
    db.Entity<Product>(out var p);

    var query = db.Append($"SELECT {p} FROM {p} WHERE {p.Id} = {id}").Build();
    return await connection.QuerySingleAsync<Product>(query);
}
```
Read the **[Dapper Integration Guide](integration-dapper.md)**.

### Entity Framework Core

```csharp
using Microsoft.EntityFrameworkCore;
using SqlInterpol;
using SqlInterpol.EFCore;

public async Task<List<Product>> GetActiveProductsAsync(AppDbContext context)
{
    var db = context.CreateSqlBuilder();
    db.Entity<Product>(out var p);

    var query = db.Append($"SELECT {p} FROM {p} WHERE {p.IsActive} = {true}").Build();
    return await context.FromSql<Product>(query).ToListAsync();
}
```
Read the **[EF Core Integration Guide](integration-entityframeworkcore.md)**.

### Pure ADO.NET

```csharp
using System.Data.Common;
using SqlInterpol;
using SqlInterpol.AdoNet;

public async Task UpdatePriceAsync(DbConnection connection, int id, decimal newPrice)
{
    var db = connection.CreateSqlBuilder();
    db.Entity<Product>(out var p);

    var query = db.Append($"UPDATE {p} SET {p.Price:col} = {newPrice} WHERE {p.Id} = {id}").Build();
    await connection.ExecuteNonQueryAsync(query);
}
```
Read the **[ADO.NET Integration Guide](integration-adonet.md)**.
