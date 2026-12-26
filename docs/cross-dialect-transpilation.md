# Cross-Dialect Transpilation & Dialect Cheat-Sheet

`SqlInterpol` includes a built-in compilation pipeline that automatically rewrites standard SQL syntax into database-specific idioms. Write your queries once using unified, canonical syntax, and the engine seamlessly translates identifiers, parameters, clauses, and DML operations for your target database.

## How It Works

During query compilation, the engine passes parsed query segments through a pipeline of **Rewriters**. These rewriters inspect the query structure for dialect-specific incompatibilities and adjust the query segments before generating final SQL string outputs.

```
Interpolated String  ──>  Lexer & Preprocessor  ──>  Query Segments  ──>  Rewriter Pipeline  ──>  Dialect Renderer
```

Transpilation can be toggled globally or per-instance via the `CrossDialectSqlTranspilation` setting in `SqlInterpolOptions`.

---

## Identifiers & Parameters

`SqlInterpol` handles vendor-specific escaping and parameter marker formatting automatically during compilation.

### Identifier Quoting

| Dialect | Style | Example Output |
| :--- | :--- | :--- |
| **ANSI** | Double quotes | `"Products"` |
| **Firebird** | Double quotes | `"Products"` |
| **GenericBacktick** | Backticks | `` `Products` `` |
| **GenericBracket** | Square brackets | `[Products]` |
| **MySQL** | Backticks | `` `Products` `` |
| **Oracle** | Double quotes | `"Products"` |
| **PostgreSQL** | Double quotes | `"Products"` |
| **SQL Server** | Square brackets | `[Products]` |
| **SQLite** | Double quotes | `"Products"` |

> ℹ️ **Generic & Utility Dialects**  
> `AnsiDialect`, `GenericBacktickSqlDialect`, and `GenericBracketSqlDialect` are useful as base classes for custom dialects or as a fallback for unknown providers (e.g. BigQuery, Presto). Use `SqlBuilder.Dialect<GenericBacktickSqlDialect>()` to target them directly.

### Parameter Placeholders

| Dialect | Style | Example Output |
| :--- | :--- | :--- |
| **ANSI** | Named `@` | `@p0, @p1, @p2` |
| **Firebird** | Named `@p` | `@p0, @p1, @p2` |
| **GenericBacktick** | Named `@p` | `@p0, @p1, @p2` |
| **GenericBracket** | Named `@p` | `@p0, @p1, @p2` |
| **MySQL** | Named `@p` | `@p0, @p1, @p2` |
| **Oracle** | Named `:` | `:p0, :p1, :p2` |
| **PostgreSQL** | Named `@p` | `@p0, @p1, @p2` |
| **SQL Server** | Named `@p` | `@p0, @p1, @p2` |
| **SQLite** | Named `@p` (1-based) | `@p1, @p2, @p3` |

---

## Transpilation Features

### 1. Paging (`LIMIT` / `OFFSET`)

Write using PostgreSQL-style canonical syntax:

```csharp
db.Append($"""
    SELECT {p.Id}, {p.Name}
    FROM {p}
    ORDER BY {p.CreatedAt} DESC
    LIMIT {limit} OFFSET {offset}
    """);
```

#### Transpiled Outputs

*   **Firebird:**
    ```sql
    SELECT "p"."Id", "p"."Name"
    FROM "Products" "p"
    ORDER BY "p"."CreatedAt" DESC
    OFFSET @p1 ROWS FETCH NEXT @p0 ROWS ONLY
    ```

*   **MySQL:**
    ```sql
    SELECT p.`Id`, p.`Name`
    FROM `Products` p
    ORDER BY p.`CreatedAt` DESC
    LIMIT @p0 OFFSET @p1
    ```

*   **Oracle (12c+):**
    ```sql
    SELECT "p"."Id", "p"."Name"
    FROM "Products" "p"
    ORDER BY "p"."CreatedAt" DESC
    OFFSET :p1 ROWS FETCH NEXT :p0 ROWS ONLY
    ```

*   **PostgreSQL:**
    ```sql
    SELECT p."Id", p."Name"
    FROM "Products" p
    ORDER BY p."CreatedAt" DESC
    LIMIT @p0 OFFSET @p1
    ```

*   **SQL Server:**
    ```sql
    SELECT [p].[Id], [p].[Name]
    FROM [Products] [p]
    ORDER BY [p].[CreatedAt] DESC
    OFFSET @p1 ROWS FETCH NEXT @p0 ROWS ONLY
    ```

*   **SQLite:**
    ```sql
    SELECT p."Id", p."Name"
    FROM "Products" p
    ORDER BY p."CreatedAt" DESC
    LIMIT @p1 OFFSET @p2
    ```

> ⚠️ **SQL Server Order By Requirement**  
> SQL Server requires an explicit `ORDER BY` clause when using `OFFSET ... FETCH NEXT`. If no `ORDER BY` clause is present, `SqlInterpol` automatically injects `ORDER BY (SELECT NULL)` to prevent SQL Server runtime syntax errors.

---

### 2. Row Locking (`FOR UPDATE` / `FOR SHARE`)

Write using ANSI-style canonical syntax:

```csharp
db.Append($"""
    SELECT {p.Id}, {p.Price} 
    FROM {p}
    WHERE {p.Id} = {productId}
    FOR UPDATE
    """);
```

| Dialect | `FOR UPDATE` | `FOR SHARE` |
| :--- | :--- | :--- |
| **Firebird** | `WITH LOCK` *(appended to end)* | *(throws `SqlDialectException`)* |
| **MySQL** | `FOR UPDATE` *(appended to end)* | `FOR SHARE` *(appended to end)* |
| **Oracle** | `FOR UPDATE` *(appended to end)* | *(throws `SqlDialectException`)* |
| **PostgreSQL** | `FOR UPDATE` *(appended to end)* | `FOR SHARE` *(appended to end)* |
| **SQL Server** | `WITH (UPDLOCK)` *(inline table hint)* | `WITH (ROWLOCK, HOLDLOCK)` |
| **SQLite** | *(throws `SqlDialectException`)* | *(throws `SqlDialectException`)* |

> ℹ️ **SQL Server Placement & Dirty Reads**  
> SQL Server lock hints are placed inline directly on the `FROM` clause (`FROM [Products] [p] WITH (UPDLOCK)`), which the compiler handles automatically during rendering. Dirty-read / `NOLOCK` hints are SQL Server-specific and are not transpiled cross-dialect; configure transaction isolation levels on your connection when read-uncommitted semantics are needed.

---

### 3. `RETURNING` / `OUTPUT`

Write using PostgreSQL-style canonical syntax:

```csharp
db.Append($"""
    INSERT INTO {p} ({p.Name}, {p.Price})
    VALUES ({name}, {price})
    RETURNING {p.Id}
    """);
```

#### Transpiled Outputs

- **Firebird:**
  ```sql
  INSERT INTO "Products" ("Name", "Price")
  VALUES (@p0, @p1)
  RETURNING "Id"
  ```

- **MySQL:** *(not supported - triggers `SQLIA05` compile-time error and throws `SqlDialectException` at runtime)*

- **Oracle:**
  ```sql
  INSERT INTO "Products" ("Name", "Price")
  VALUES (:p0, :p1)
  RETURNING "Id" INTO :p2
  ```
  *(An `Output` parameter `:p2` is automatically appended to `SqlQueryResult.Parameters` so ADO.NET, Dapper, and EF Core bind and read back the returned column value.)*

- **PostgreSQL:**
  ```sql
  INSERT INTO "Products" ("Name", "Price")
  VALUES (@p0, @p1)
  RETURNING "Id"
  ```

- **SQL Server:**
  ```sql
  INSERT INTO [Products] ([Name], [Price])
  OUTPUT inserted.[Id]
  VALUES (@p0, @p1)
  ```

- **SQLite:**
  ```sql
  INSERT INTO "Products" ("Name", "Price")
  VALUES (@p1, @p2)
  RETURNING "Id"
  ```

---

### 4. Upsert (`ON CONFLICT`)

Write using PostgreSQL-style canonical syntax:

```csharp
db.Append($"""
    INSERT INTO {p} {newProduct}
    ON CONFLICT {p.Id}
    DO UPDATE SET {updateProduct}
    """);
```

#### Transpiled Outputs

- **Firebird:**
  ```sql
  MERGE INTO "Products" AS "t"
  USING (SELECT CAST(@p0 AS INTEGER) AS "Id", CAST(@p1 AS VARCHAR(8191)) AS "Name" FROM RDB$DATABASE) AS "s"
  ON ("t"."Id" = "s"."Id")
  WHEN MATCHED THEN
      UPDATE SET "Name" = "s"."Name"
  WHEN NOT MATCHED THEN
      INSERT ("Id", "Name") VALUES ("s"."Id", "s"."Name")
  ```

- **MySQL:**
  ```sql
  INSERT INTO `Products` (`Id`, `Name`)
  VALUES (@p0, @p1)
  ON DUPLICATE KEY UPDATE `Name` = @p2
  ```

- **Oracle:**
  ```sql
  MERGE INTO "Products" "t"
  USING (SELECT :p0 AS "Id", :p1 AS "Name" FROM DUAL) "s"
  ON ("t"."Id" = "s"."Id")
  WHEN MATCHED THEN
      UPDATE SET "t"."Name" = "s"."Name"
  WHEN NOT MATCHED THEN
      INSERT ("Id", "Name") VALUES ("s"."Id", "s"."Name")
  ```

- **PostgreSQL:**
  ```sql
  INSERT INTO "Products" ("Id", "Name")
  VALUES (@p0, @p1)
  ON CONFLICT ("Id") DO UPDATE SET "Name" = EXCLUDED."Name"
  ```

- **SQL Server:**
  ```sql
  MERGE INTO [Products] [target]
  USING (VALUES (@p0, @p1)) [source] ([Id], [Name])
  ON [target].[Id] = [source].[Id]
  WHEN MATCHED THEN
      UPDATE SET [Name] = [source].[Name]
  WHEN NOT MATCHED THEN
      INSERT ([Id], [Name]) VALUES ([source].[Id], [source].[Name]);
  ```

- **SQLite:**
  ```sql
  INSERT INTO "Products" ("Id", "Name")
  VALUES (@p1, @p2)
  ON CONFLICT ("Id") DO UPDATE SET "Name" = EXCLUDED."Name"
  ```

---

### 5. `EXCEPT` / Set Operations

Write standard set operations across datasets:

```csharp
db.Append($"""
    SELECT {p.Id} FROM {p}
    EXCEPT
    SELECT {p.Id} FROM {p} WHERE {p.CategoryId} = {excludedId}
    """);
```

#### Transpiled Outputs

- **Firebird:** *(not supported - throws `SqlDialectException`; `INTERSECT` behaves the same)*

- **MySQL:**
  ```sql
  SELECT p.`Id` FROM `Products` p
  EXCEPT
  SELECT p.`Id` FROM `Products` p WHERE p.`CategoryId` = @p0
  ```

- **Oracle:**
  ```sql
  SELECT "p"."Id" FROM "Products" "p"
  MINUS
  SELECT "p"."Id" FROM "Products" "p" WHERE "p"."CategoryId" = :p0
  ```

- **PostgreSQL:**
  ```sql
  SELECT p."Id" FROM "Products" p
  EXCEPT
  SELECT p."Id" FROM "Products" p WHERE p."CategoryId" = @p0
  ```

- **SQL Server:**
  ```sql
  SELECT [p].[Id] FROM [Products] [p]
  EXCEPT
  SELECT [p].[Id] FROM [Products] [p] WHERE [p].[CategoryId] = @p0
  ```

- **SQLite:**
  ```sql
  SELECT p."Id" FROM "Products" p
  EXCEPT
  SELECT p."Id" FROM "Products" p WHERE p."CategoryId" = @p1
  ```

---

### 6. Multi-Table `DELETE`

Write using ANSI-style joins:

```csharp
db.Entity<Product>(out var p)
  .Entity<Category>(out var c);

db.Append($"""
    DELETE FROM {p}
    USING {c}
    WHERE {p.CategoryId} = {c.Id} AND {c.IsArchived} = {true}
    """);
```

#### Transpiled Outputs

- **Firebird:**
  ```sql
  DELETE FROM "Products" "p"
  WHERE EXISTS (
      SELECT 1 FROM "Categories" "c"
      WHERE "p"."CategoryId" = "c"."Id" AND "c"."IsArchived" = @p0
  )
  ```

- **MySQL:**
  ```sql
  DELETE `p`
  FROM `Products` `p`, `Categories` `c`
  WHERE `p`.`CategoryId` = `c`.`Id` AND `c`.`IsArchived` = @p0
  ```

- **Oracle:**
  ```sql
  DELETE FROM "Products" "p"
  WHERE EXISTS (
      SELECT 1 FROM "Categories" "c"
      WHERE "p"."CategoryId" = "c"."Id" AND "c"."IsArchived" = :p0
  )
  ```

- **PostgreSQL:**
  ```sql
  DELETE FROM "Products" p
  USING "Categories" c
  WHERE p."CategoryId" = c."Id" AND c."IsArchived" = @p0
  ```

- **SQL Server:**
  ```sql
  DELETE [p]
  FROM [Products] [p]
  INNER JOIN [Categories] [c] ON [p].[CategoryId] = [c].[Id]
  WHERE [c].[IsArchived] = @p0
  ```

- **SQLite:**
  ```sql
  DELETE FROM "Products"
  WHERE EXISTS (
      SELECT 1
      FROM "Categories" AS "c1"
      WHERE "Products"."CategoryId" = "c1"."Id" AND "c1"."IsArchived" = @p1
  )
  ```

---

### 7. Multi-Table `UPDATE`

Write using PostgreSQL-style canonical syntax:

```csharp
db.Entity<Product>(out var p)
  .Entity<Category>(out var c);

db.Append($"""
    UPDATE {p}
    SET {p.Price} = {newPrice}
    FROM {c}
    WHERE {p.CategoryId} = {c.Id} AND {c.IsArchived} = {false}
    """);
```

#### Transpiled Outputs

- **Firebird:** *(not supported - throws `SqlDialectException`)*

- **MySQL:**
  ```sql
  UPDATE `Products` `p`, `Categories` `c`
  SET `p`.`Price` = @p0
  WHERE `p`.`CategoryId` = `c`.`Id` AND `c`.`IsArchived` = @p1
  ```

- **Oracle:**
  ```sql
  MERGE INTO "Products" "p"
  USING "Categories" "c"
  ON ("p"."CategoryId" = "c"."Id")
  WHEN MATCHED THEN
      UPDATE SET "p"."Price" = :p0
      WHERE "c"."IsArchived" = :p1
  ```

- **PostgreSQL:**
  ```sql
  UPDATE "Products" p
  SET "Price" = @p0
  FROM "Categories" c
  WHERE p."CategoryId" = c."Id" AND c."IsArchived" = @p1
  ```

- **SQL Server:**
  ```sql
  UPDATE [p]
  SET [p].[Price] = @p0
  FROM [Products] [p]
  INNER JOIN [Categories] [c] ON [p].[CategoryId] = [c].[Id]
  WHERE [c].[IsArchived] = @p1
  ```

- **SQLite:**
  ```sql
  UPDATE "Products"
  SET "Price" = @p1
  FROM "Categories" AS "c1"
  WHERE "Products"."CategoryId" = "c1"."Id" AND "c1"."IsArchived" = @p2
  ```

---

### 8. `SELECT INTO` - Rapid Table Creation

Write using SQL Server / PostgreSQL-style canonical syntax:

```csharp
db.Entity<Product>(out var p);

db.Append($"""
    SELECT {p.Id}, {p.Name}
    INTO TempProducts
    FROM {p}
    WHERE {p.CategoryId} = {catId}
    """);
```

- **PostgreSQL:**
  ```sql
  SELECT "Products"."Id", "Products"."Name"
  INTO TempProducts
  FROM "Products"
  WHERE "Products"."CategoryId" = @p0
  ```

- **SQL Server:**
  ```sql
  SELECT [Products].[Id], [Products].[Name]
  INTO TempProducts
  FROM [Products]
  WHERE [Products].[CategoryId] = @p0
  ```

- **MySQL:**
  ```sql
  CREATE TABLE `TempProducts` AS
  SELECT `Products`.`Id`, `Products`.`Name`
  FROM `Products`
  WHERE `Products`.`CategoryId` = @p0
  ```

- **Oracle:**
  ```sql
  CREATE TABLE "TempProducts" AS
  SELECT "Products"."Id", "Products"."Name"
  FROM "Products"
  WHERE "Products"."CategoryId" = :p0
  ```

- **SQLite:**
  ```sql
  CREATE TABLE "TempProducts" AS
  SELECT "Products"."Id", "Products"."Name"
  FROM "Products"
  WHERE "Products"."CategoryId" = @p1
  ```

- **Firebird:** *(not supported - throws `SqlDialectException`)*

> **Permanent vs. Session-Temporary Tables:** `SELECT INTO` transpiles to standard `CREATE TABLE ... AS SELECT` on MySQL, Oracle, and SQLite. Because temporary-table syntax varies significantly across engines (SQL Server `#Temp` vs. `CREATE TEMPORARY TABLE` vs. Oracle `GLOBAL TEMPORARY TABLE`), use dialect-specific DDL when session-scoped temporary tables are required.

---

### 9. Native Operators & Boolean Literals

The lexical preprocessor automatically normalizes ANSI SQL boolean keywords (`TRUE` / `FALSE`) and string-concatenation operators (`||`) so you can write portable SQL literals and the engine adapts them per dialect:

```csharp
db.Entity<User>(out var u);
db.Append($"""
    SELECT {u.FirstName} || ' ' || {u.LastName} AS FullName
    FROM {u}
    WHERE {u.IsActive} = TRUE AND {u.IsDeleted} = FALSE
    """);
```

- **PostgreSQL / Firebird / SQLite:** `TRUE` / `FALSE` passed through unchanged; `||` preserved.
- **Oracle / SQL Server:** `TRUE` -> `1`, `FALSE` -> `0`; SQL Server renders `+` instead of `||` for string concatenation.

> **SQL Literals vs. C# Boolean Parameters:** Only raw SQL `TRUE` / `FALSE` keywords are rewritten by the lexical preprocessor. Interpolating C# boolean values (e.g., `= {true}` or `= {isActive}`) binds them as normal typed query parameters (`@p0` / `:p0`).

---

### 10. Stored Procedure `CALL` (Including `ParameterOut` & `ParameterInOut`)

Write using ANSI-standard `CALL` syntax with standard inputs, `db.Parameter(...)`, `db.ParameterOut<T>(...)`, or `db.ParameterInOut(...)`:

```csharp
int orderId = 1;
var outStatus = db.ParameterOut<string>(size: 50);

var query = db.Append($"CALL process_order({orderId}, {outStatus})").Build();
```

#### Transpiled Outputs

- **PostgreSQL / MySQL:** `CALL process_order(@p0, @p1)`
- **SQL Server:** `EXEC process_order @p0, @p1 OUTPUT`
- **Oracle:** `BEGIN process_order(:p0, :p1); END;`
- **Firebird:** `EXECUTE PROCEDURE process_order(@p0)` *(Firebird omits output placeholders from the SQL argument list; `db.ParameterOut<T>()` parameters are still registered in `SqlQueryResult.Parameters` with `ParameterDirection.Output` and read back automatically after execution. `db.ParameterInOut(...)` throws `SqlDialectException` on Firebird.)*
- **SQLite:** *(not supported - throws `SqlDialectException`)*

---

## Feature Support Matrix

| Feature | Firebird | MySQL | Oracle | PostgreSQL | SQL Server | SQLite |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: |
| **`LIMIT / OFFSET` Transpilation** | Yes | Yes | Yes | Yes | Yes | Yes |
| **`SELECT INTO`** | No | Yes | Yes | Yes | Yes | Yes |
| **`EXCEPT` / `INTERSECT`** | No | Yes | Yes | Yes | Yes | Yes |
| **Multi-Table `DELETE`** | Yes | Yes | Yes | Yes | Yes | Yes |
| **Multi-Table `UPDATE`** | No | Yes | Yes | Yes | Yes | Yes |
| **`FOR UPDATE`** | Yes | Yes | Yes | Yes | Yes | No |
| **`FOR SHARE`** | No | Yes | No | Yes | Yes | No |
| **`RETURNING` / `OUTPUT`** | Yes | No | Yes | Yes | Yes | Yes |
| **`ON CONFLICT` (Upsert)** | Yes | Yes | Yes | Yes | Yes | Yes |
| **`CALL` (Stored Procedure)** | Yes | Yes | Yes | Yes | Yes | No |

---

## Disabling Transpilation

If you prefer to bypass compiler rewriters and pass raw, unmodified vendor SQL directly to your driver:

```csharp
var options = new SqlInterpolOptions
{
    CrossDialectSqlTranspilation = false
};

var db = connection.CreateSqlBuilder(options);
```