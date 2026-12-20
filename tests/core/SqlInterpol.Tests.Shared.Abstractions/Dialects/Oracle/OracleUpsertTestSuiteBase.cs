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
            USING (SELECT :0 AS "Id", :1 AS "PROD_NAME", :2 AS "CategoryId", :3 AS "Price" FROM DUAL) source
            ON (target."Id" = source."Id")
            WHEN MATCHED THEN
              UPDATE SET target."PROD_NAME" = :4, target."Price" = :5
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
            USING (SELECT :0 AS "Id", :1 AS "PROD_NAME", :2 AS "Price" FROM DUAL) source
            ON (target."Id" = source."Id")
            WHEN MATCHED THEN
              UPDATE SET target."Price" = :3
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
            USING (SELECT :0 AS "Age", :1 AS "Id", :2 AS "Name" FROM DUAL) source
            ON (target."Id" = source."Id")
            WHEN MATCHED THEN
              UPDATE SET target."Age" = :3, target."Name" = :4
            WHEN NOT MATCHED THEN
              INSERT ("Age", "Id", "Name")
              VALUES (source."Age", source."Id", source."Name")
            """
        ],
        expectedParameters: [32, 1, "Charlie", 32, "Charlie"]
    )];
}
