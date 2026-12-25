# Entity Framework Core Integration

`SqlInterpol.EntityFrameworkCore` (`SqlInterpol.EFCore`) resolves the active SQL dialect from `DbContext.Database.ProviderName` and materializes provider-native `DbParameter` arrays.

## Query Execution (`FromSql`, `SqlQuery`, `ExecuteSqlAsync`)

```csharp
using Microsoft.EntityFrameworkCore;
using SqlInterpol;
using SqlInterpol.EFCore;

// 1. Mapped Entities (composable IQueryable<TEntity>)
var db = context.CreateSqlBuilder();
db.Entity<Product>(out var p);
var entityQuery = db.Append($"SELECT {p} FROM {p} WHERE {p.IsActive} = {true}").Build();
List<Product> products = await context.FromSql<Product>(entityQuery).ToListAsync(ct);

// 2. Unmapped DTOs or Scalars (IQueryable<TResult>)
var countIds = db.Append($"SELECT {p.Id} FROM {p} WHERE {p.CategoryId} = {categoryId}").Build();
List<int> ids = await context.SqlQuery<int>(countIds).ToListAsync(ct);

// 3. Stored Procedures & Output Parameters (enlists in active DbContext transactions)
var runningTotal = db.ParameterInOut(100.00m, precision: 18, scale: 2);
var statusOut    = db.ParameterOut<string>(size: 50);
var procQuery    = db.Append($"CALL apply_discount({orderId}, {runningTotal}, {statusOut})").Build();
await context.ExecuteSqlAsync(procQuery, cancellationToken: ct);
```

## Shared Schema Mappings & Custom Providers

- **`modelBuilder.MapSqlEntity<T>()`:** Applies `[SqlTable]`, `[SqlColumn]`, and `[SqlEnumFormat]` attributes inside `OnModelCreating` (reflection-based; use standard EF Core fluent mappings for trimmed Native AOT deployments).
- **`SqlInterpolEFCoreExtensions.ProviderResolvers`:** Register custom EF Core provider-name mappings globally.
