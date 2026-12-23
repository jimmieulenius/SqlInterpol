using SqlInterpol.Configuration;
using SqlInterpol.Testing.Specifications;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.Tests.Dialects.Oracle;

public abstract partial class OracleUpsertTestSuiteBase : IUpsertTestSuite
{
    public virtual SqlBuilder CreateBuilder(SqlInterpolOptions? options = null) => SqlBuilder.Oracle(options);

    public static TheoryData<SqlTestCase> UpsertData => [new SqlTestCase(
        expectedSql: [
            """
            MERGE INTO "dbo"."Products" target
            USING (SELECT :p0 AS "Id", :p1 AS "PROD_NAME", :p2 AS "CategoryId", :p3 AS "Price" FROM DUAL) source
            ON (target."Id" = source."Id")
            WHEN MATCHED THEN
              UPDATE SET target."PROD_NAME" = :p4, target."Price" = :p5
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
            MERGE INTO "dbo"."Products" target
            USING (SELECT :p0 AS "Id", :p1 AS "PROD_NAME", :p2 AS "Price" FROM DUAL) source
            ON (target."Id" = source."Id")
            WHEN MATCHED THEN
              UPDATE SET target."Price" = :p3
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
            MERGE INTO "Users" target
            USING (SELECT :p0 AS "Age", :p1 AS "Id", :p2 AS "Name" FROM DUAL) source
            ON (target."Id" = source."Id")
            WHEN MATCHED THEN
              UPDATE SET target."Age" = :p3, target."Name" = :p4
            WHEN NOT MATCHED THEN
              INSERT ("Age", "Id", "Name")
              VALUES (source."Age", source."Id", source."Name")
            """
        ],
        expectedParameters: [32, 1, "Charlie", 32, "Charlie"]
    )];
}
