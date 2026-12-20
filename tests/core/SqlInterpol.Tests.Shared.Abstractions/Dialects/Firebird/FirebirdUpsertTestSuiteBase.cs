using SqlInterpol.Configuration;
using SqlInterpol.Testing.Specifications;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.Tests.Dialects.Firebird;

public abstract partial class FirebirdUpsertTestSuiteBase : IUpsertTestSuite
{
    public virtual SqlBuilder CreateBuilder(SqlInterpolOptions? options = null) => SqlBuilder.Firebird(options);

    public static TheoryData<SqlTestCase> UpsertData => [new SqlTestCase(
        expectedSql: [
            """
            MERGE INTO "Products" AS target
            USING (SELECT CAST(@p0 AS INTEGER) AS "Id", CAST(@p1 AS VARCHAR(4000)) AS "PROD_NAME", CAST(@p2 AS INTEGER) AS "CategoryId", CAST(@p3 AS DECIMAL(18, 4)) AS "Price" FROM RDB$DATABASE) AS source
            ON (target."Id" = source."Id")
            WHEN MATCHED THEN
              UPDATE SET "PROD_NAME" = @p4, "Price" = @p5
            WHEN NOT MATCHED THEN
              INSERT ("Id", "PROD_NAME", "CategoryId", "Price")
              VALUES (source."Id", source."PROD_NAME", source."CategoryId", source."Price")
            """
        ],
        expectedParameters: [42, "Apple", 1, 10m, "Apple", 10m]
    )];

    public static TheoryData<SqlTestCase> ExplicitUpsertData => [new SqlTestCase(
        expectedSql: [
            """
            MERGE INTO "Products" AS target
            USING (SELECT CAST(@p0 AS INTEGER) AS "Id", CAST(@p1 AS VARCHAR(4000)) AS "PROD_NAME", CAST(@p2 AS DECIMAL(18, 4)) AS "Price" FROM RDB$DATABASE) AS source
            ON (target."Id" = source."Id")
            WHEN MATCHED THEN
              UPDATE SET "Price" = @p3
            WHEN NOT MATCHED THEN
              INSERT ("Id", "PROD_NAME", "Price")
              VALUES (source."Id", source."PROD_NAME", source."Price")
            """
        ],
        expectedParameters: [1, "Apple", 99.99m, 99.99m]
    )];

    public static TheoryData<SqlTestCase> OnConflictData => [new SqlTestCase(expectedExceptionType: typeof(SqlDialectException))];

    public static TheoryData<SqlTestCase> UpsertTemplateData => [new SqlTestCase(
        expectedSql: [
            """
            MERGE INTO "Users" AS target
            USING (SELECT CAST(@p0 AS INTEGER) AS "Age", CAST(@p1 AS INTEGER) AS "Id", CAST(@p2 AS VARCHAR(4000)) AS "Name" FROM RDB$DATABASE) AS source
            ON (target."Id" = source."Id")
            WHEN MATCHED THEN
              UPDATE SET "Age" = @p3, "Name" = @p4
            WHEN NOT MATCHED THEN
              INSERT ("Age", "Id", "Name")
              VALUES (source."Age", source."Id", source."Name")
            """
        ],
        expectedParameters: [32, 1, "Charlie", 32, "Charlie"]
    )];
}
