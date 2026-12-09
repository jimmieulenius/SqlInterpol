using SqlInterpol.Configuration;
using SqlInterpol.Testing.Specifications;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.Tests.Dialects.Firebird;

public abstract partial class FirebirdInsertTestSuiteBase : IInsertTestSuite
{
    public virtual SqlBuilder CreateBuilder(SqlInterpolOptions? options = null) => SqlBuilder.Firebird(options);

    public static TheoryData<SqlTestCase> InsertData => [new SqlTestCase(
        expectedSql: ["""
            INSERT INTO "Products"
            ("PROD_NAME", "CategoryId", "Price")
            VALUES (@p0, @p1, @p2)
            """],
        expectedParameters: ["Test Product", 5, 19.99m]
    )];

    public static TheoryData<SqlTestCase> ManualInsertData => [new SqlTestCase(
        expectedSql: ["""
            INSERT INTO "Orders"
            ("order_status", "Total")
            VALUES (@p0, @p1)
            """],
        expectedParameters: ["Manual", 100.00m]
    )];

    public static TheoryData<SqlTestCase> BulkInsertData => [new SqlTestCase(
        expectedSql: ["""
            INSERT INTO "Products" ("PROD_NAME", "CategoryId", "Price")
            SELECT CAST(@p0 AS VARCHAR(4000)), CAST(@p1 AS INTEGER), CAST(@p2 AS DECIMAL(18, 4)) FROM RDB$DATABASE
            UNION ALL
            SELECT CAST(@p3 AS VARCHAR(4000)), CAST(@p4 AS INTEGER), CAST(@p5 AS DECIMAL(18, 4)) FROM RDB$DATABASE
            """],
        expectedParameters: ["Prod1", 1, 10m, "Prod2", 2, 20m]
    )];

    public static TheoryData<SqlTestCase> ReturningSingleData => [new SqlTestCase(
        expectedSql: ["""
            INSERT INTO "Products" ("PROD_NAME", "CategoryId", "Price")
            VALUES (@p0, @p1, @p2)
            RETURNING "Id"
            """],
        expectedParameters: ["Test Product", 5, 19.99m]
    )];

    public static TheoryData<SqlTestCase> ReturningMultipleData => [new SqlTestCase(
        expectedSql: ["""
            INSERT INTO "Products" ("PROD_NAME", "CategoryId", "Price")
            VALUES (@p0, @p1, @p2)
            RETURNING "Id", "PROD_NAME"
            """],
        expectedParameters: ["Test Product", 5, 19.99m]
    )];

    public static TheoryData<SqlTestCase> InsertWithIgnoreData => [new SqlTestCase(
        expectedSql: ["""
            INSERT INTO "Products" ("Id", "PROD_NAME")
            VALUES (@p0, @p1)
            """],
        expectedParameters: [1, "Gadget"]
    )];

    public static TheoryData<SqlTestCase> InsertComplexData => [new SqlTestCase(
        expectedSql: ["""
            INSERT INTO "tbl_complex_products"
            ("Id", "Name", "Status", "Category")
            VALUES (@p0, @p1, @p2, @p3);
            """],
        expectedParameters: [42, "Mechanical Keyboard", 1, "Electronics"]
    )];

    public static TheoryData<SqlTestCase> InsertTemplateData => [new SqlTestCase(
        expectedSql: ["""
            INSERT INTO "Users"
            ("Age", "Id", "Name")
            VALUES (@p0, @p1, @p2)
            """],
        expectedParameters: [30, 1, "Alice"]
    )];
}