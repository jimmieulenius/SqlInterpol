using SqlInterpol.Configuration;
using SqlInterpol.Testing.Specifications;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.Tests.Dialects.Oracle;

public abstract partial class OracleParametersTestSuiteBase : IParametersTestSuite
{
    public virtual SqlBuilder CreateBuilder(SqlInterpolOptions? options = null) => SqlBuilder.Oracle(options);

    public static TheoryData<SqlTestCase> SingleParameterData => [new SqlTestCase(
        expectedSql: ["SELECT * FROM Users WHERE Id = :0 AND Name = :1"],
        expectedParameters: [42, "Test"]
    )];

    public static TheoryData<SqlTestCase> NullParameterData => [new SqlTestCase(
        expectedSql: ["SELECT * FROM Users WHERE Name = :0"],
        expectedParameters: [null]
    )];

    public static TheoryData<SqlTestCase> CollectionParameterData => [new SqlTestCase(
        expectedSql: ["SELECT * FROM Users WHERE Id IN (:0, :1, :2)"],
        expectedParameters: [1, 2, 3]
    )];

    public static TheoryData<SqlTestCase> ExplicitSqlArgData => [new SqlTestCase(
        expectedSql: ["SELECT * FROM Users WHERE Name = :0"],
        expectedParameters: ["Alice"]
    )];

    public static TheoryData<SqlTestCase> ZeroParameterData => [new SqlTestCase(
        expectedSql: ["SELECT 1"]
    )];

    public static TheoryData<SqlTestCase> TypedNullParametersData => [new SqlTestCase(
        expectedSql: ["SELECT :0, :1, :2"],
        expectedParameters: [null, null, null]
    )];

    public static TheoryData<SqlTestCase> EnumIntegerParametersData => [new SqlTestCase(
        expectedSql: ["SELECT :0, :1"],
        expectedParameters: [(long)(ParameterTestFlags.Read | ParameterTestFlags.Admin), null]
    )];

    public static TheoryData<SqlTestCase> EnumStringParametersData => [new SqlTestCase(
        expectedSql: ["SELECT :0, :1"],
        expectedParameters: ["Read, Admin", null]
    )];

    public static TheoryData<SqlTestCase> ParameterPrefixOverrideData => [new SqlTestCase(
        expectedSql: ["SELECT $arg0"],
        expectedParameters: [42]
    )];

    public static TheoryData<SqlTestCase> InputAndOutputWrappersData => [new SqlTestCase(
        expectedSql: ["BEGIN CALL CreateOrder(:0, :1, :2); END;"],
        expectedParameters: ["SKU-01", null, 12.34m]
    )];

    public static TheoryData<SqlTestCase> ParameterNameCacheData => [new SqlTestCase(
        expectedSql: [":128"]
    )];

    public static TheoryData<SqlTestCase> OutputConversionData => [new SqlTestCase(
        expectedSql: ["SELECT :0, :1, :2, :3, :4, :5, :6, :7"],
        expectedParameters: [null, null, null, null, null, null, null, null]
    )];

    public static TheoryData<SqlTestCase> BinderDbTypeInferenceData => [new SqlTestCase(
        expectedSql: ["SELECT :0, :1, :2"],
        expectedParameters: [new DateTime(2026, 12, 3, 12, 0, 0, DateTimeKind.Utc), null, null]
    )];

    public static TheoryData<string, SqlTestCase> UnsizedOutputValidationData => new()
    {
        { "decimal", new SqlTestCase(expectedSql: ["SELECT :0"], expectedParameters: [null]) },
        { "string",  new SqlTestCase(expectedSql: ["SELECT :0"], expectedParameters: [null]) },
        { "binary",  new SqlTestCase(expectedSql: ["SELECT :0"], expectedParameters: [null]) },
    };

    public static TheoryData<SqlTestCase> ReaderDeferredOutputData => [new SqlTestCase(
        expectedSql: ["SELECT :0"],
        expectedParameters: [null]
    )];

    public static TheoryData<SqlTestCase> ManualReturningIntoData => [new SqlTestCase(
        expectedSql: ["""
            INSERT INTO "dbo"."Products" ("PROD_NAME", "CategoryId", "Price")
            VALUES (:0, :1, :2)
            RETURNING "Id" INTO :3
            """],
        expectedParameters: ["Widget", 5, 14.50m, null]
    )];

    public static TheoryData<SqlTestCase> MultiRowInsertReturningData => [new SqlTestCase(
        expectedExceptionType: typeof(SqlDialectException),
        expectedExceptionMessage: "The SQL dialect 'Oracle' does not support the operation or fragment type: 'multi-row INSERT ... RETURNING'."
    )];

    public static TheoryData<SqlTestCase> SynthesizedReturningReaderData => [new SqlTestCase(
        expectedSql: ["""
            INSERT INTO "dbo"."Products" ("PROD_NAME", "CategoryId", "Price")
            VALUES (:0, :1, :2)
            RETURNING "Id", "PROD_NAME" INTO :3, :4
            """],
        expectedParameters: ["Widget", 5, 14.50m, null, null]
    )];

    [Fact]
    public void OracleReturningInto_RejectsUpdateDeleteInsertSelectAndManualMultiRowValues()
    {
        var dbUpdate = CreateBuilder();
        dbUpdate.Entity<ParameterProduct>(out var pUp);
        var upFrag = (SqlInterpol.Segments.SqlSegmentCollectionFragment)dbUpdate.Fragment(
            $"UPDATE {pUp} SET {pUp.Price} = {25m} WHERE {pUp.Id} = {1} RETURNING {pUp.Id}");
        var upEx = Assert.Throws<SqlDialectException>(() => dbUpdate.Build(new SqlInterpol.Execution.SqlQuery(upFrag.Segments)));
        Assert.Contains("UPDATE ... RETURNING", upEx.Message);

        var dbDelete = CreateBuilder();
        dbDelete.Entity<ParameterProduct>(out var pDel);
        var delFrag = (SqlInterpol.Segments.SqlSegmentCollectionFragment)dbDelete.Fragment(
            $"DELETE FROM {pDel} WHERE {pDel.Id} = {1} RETURNING {pDel.Id}");
        var delEx = Assert.Throws<SqlDialectException>(() => dbDelete.Build(new SqlInterpol.Execution.SqlQuery(delFrag.Segments)));
        Assert.Contains("DELETE ... RETURNING", delEx.Message);

        var dbInsertSelect = CreateBuilder();
        dbInsertSelect.Entity<ParameterProduct>(out var pSel);
        var selFrag = (SqlInterpol.Segments.SqlSegmentCollectionFragment)dbInsertSelect.Fragment(
            $"INSERT INTO {pSel} ({pSel.Name}, {pSel.CategoryId}, {pSel.Price}) SELECT {"Widget"}, {5}, {14.50m} FROM DUAL RETURNING {pSel.Id}");
        var selEx = Assert.Throws<SqlDialectException>(() => dbInsertSelect.Build(new SqlInterpol.Execution.SqlQuery(selFrag.Segments)));
        Assert.Contains("INSERT ... SELECT ... RETURNING", selEx.Message);

        var dbManualMulti = CreateBuilder();
        dbManualMulti.Entity<ParameterProduct>(out var pMul);
        var mulFrag = (SqlInterpol.Segments.SqlSegmentCollectionFragment)dbManualMulti.Fragment(
            $"INSERT INTO {pMul} ({pMul.Name}, {pMul.Price}) VALUES ({"A"}, {10m}), ({"B"}, {20m}) RETURNING {pMul.Id}");
        var mulEx = Assert.Throws<SqlDialectException>(() => dbManualMulti.Build(new SqlInterpol.Execution.SqlQuery(mulFrag.Segments)));
        Assert.Contains("multi-row INSERT ... RETURNING", mulEx.Message);
    }

    public static TheoryData<SqlTestCase> ChainedAppendParametersData => [new SqlTestCase(
        expectedSql: ["SELECT * FROM Users WHERE Active = :0 AND Id IN (:1, :2) AND Note = :3 AND Tag = :4 AND Count = :5"],
        expectedParameters: [true, 10, 20, null, "VIP", null]
    )];
}
