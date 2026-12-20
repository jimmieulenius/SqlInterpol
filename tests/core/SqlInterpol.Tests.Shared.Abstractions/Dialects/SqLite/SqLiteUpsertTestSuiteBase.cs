using SqlInterpol.Configuration;
using SqlInterpol.Testing.Specifications;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.Tests.Dialects.SqLite;

public abstract partial class SqLiteUpsertTestSuiteBase : IUpsertTestSuite
{
    public virtual SqlBuilder CreateBuilder(SqlInterpolOptions? options = null) => SqlBuilder.SqLite(options);

    public static TheoryData<SqlTestCase> UpsertData => [new SqlTestCase(
        expectedSql: [
            """
            INSERT INTO "Products" ("Id", "PROD_NAME", "CategoryId", "Price")
            VALUES (@p1, @p2, @p3, @p4)
            ON CONFLICT ("Id")
            DO UPDATE SET "PROD_NAME" = @p5, "Price" = @p6
            """
        ],
        expectedParameters: [42, "Apple", 1, 10m, "Apple", 10m]
    )];

    public static TheoryData<SqlTestCase> ExplicitUpsertData => [new SqlTestCase(
        expectedSql: [
            """
            INSERT INTO "Products" ("Id", "PROD_NAME", "Price")
            VALUES (@p1, @p2, @p3)
            ON CONFLICT ("Id")
            DO UPDATE SET "Price" = @p4
            """
        ],
        expectedParameters: [1, "Apple", 99.99m, 99.99m]
    )];

    public static TheoryData<SqlTestCase> OnConflictData => [new SqlTestCase(
        expectedSql: [
            """
            INSERT INTO "Products" ("Id", "PROD_NAME")
            VALUES (@p1, @p2)
            ON CONFLICT DO NOTHING
            """
        ],
        expectedParameters: [1, "Apple"]
    )];

    public static TheoryData<SqlTestCase> UpsertTemplateData => [new SqlTestCase(
        expectedSql: [
            """
            INSERT INTO "Users"
            ("Age", "Id", "Name")
            VALUES (@p1, @p2, @p3)
            ON CONFLICT ("Id")
            DO UPDATE SET "Age" = @p4, "Name" = @p5
            """
        ],
        expectedParameters: [32, 1, "Charlie", 32, "Charlie"]
    )];
}
