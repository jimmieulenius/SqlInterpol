using SqlInterpol.Configuration;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.Testing.Specifications;

[SqlTestSuite(typeof(IStoredProcedureTranspilationTestSuite))]
public abstract partial class StoredProcedureTranspilationTestSuite
{
    [SqlGeneratorIgnore]
    public abstract SqlBuilder CreateBuilder(SqlInterpolOptions? options = null);

    [SqlTest(nameof(IStoredProcedureTranspilationTestSuite.CallData))]
    public void StoredProcedure_Call(SqlTestCase testCase)
    {
        var db = CreateBuilder();

        testCase.Act(() =>
        {
            return [db.Append($"CALL process_order({1}, {"Active"})").Build()];
        });

        testCase.Assert();
        db.AssertAotIntercepted();
    }

    [SqlTest(nameof(IStoredProcedureTranspilationTestSuite.CallOutputData))]
    public void StoredProcedure_Call_Output(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        var outStatus = db.ParameterOut<string>(size: 50);
        var outTotal = db.ParameterOut<decimal>(precision: 18, scale: 2);

        testCase.Act(() =>
            db.Append($"CALL get_order_summary({1}, {outStatus}, {outTotal})").Build());

        testCase.Assert();
        db.AssertAotIntercepted();

        if (SqlTestCase.CurrentConnection.Value is not null && testCase.ExpectedExceptionType is null)
        {
            Assert.Equal("Shipped", outStatus.Value);
            Assert.Equal(149.95m, outTotal.Value);
        }
    }

    [SqlTest(nameof(IStoredProcedureTranspilationTestSuite.CallInputOutputData))]
    public void StoredProcedure_Call_InputOutput(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        var inOutTotal = db.ParameterInOut(100.00m, precision: 18, scale: 2);

        testCase.Act(() =>
            db.Append($"CALL apply_discount({1}, {inOutTotal})").Build());

        testCase.Assert();
        db.AssertAotIntercepted();

        if (SqlTestCase.CurrentConnection.Value is not null && testCase.ExpectedExceptionType is null)
        {
            Assert.Equal(85.00m, inOutTotal.Value);
        }
    }
}
