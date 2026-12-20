using System.Linq;
using SqlInterpol.Configuration;
using SqlInterpol.Schema;
using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.Testing.Specifications;

[SqlTestSuite(typeof(IGroupByTestSuite))]
public abstract partial class GroupByTestSuite
{
    [SqlGeneratorIgnore]
    public abstract SqlBuilder CreateBuilder(SqlInterpolOptions? options = null);

    [SqlTest(nameof(IGroupByTestSuite.GroupByCombinerData))]
    public void GroupBy_EntityExpression(SqlTestCase testCase)
    {
        var db = CreateBuilder();

        testCase.Act(() =>
        {
            db.Entity<OrderModel>(out var o);
            return db.Append($$"""
            SELECT {{o.CategoryId}}, {{o.Status}}, COUNT(*)
            FROM {{o}}
            GROUP BY {{o.CategoryId}}, {{o.Status}}
            """).Build();
        });

        testCase.Assert();
        db.AssertAotIntercepted();
    }

    [SqlTest(nameof(IGroupByTestSuite.GroupByCombinerData))]
    public void GroupBy_WithEnumerableCombiner(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        string[] apiRequestFields = ["CategoryId", "Status"];

        testCase.Act(() =>
        {
            db.Entity<OrderModel>(out var o);

#pragma warning disable SQLIG10
            return db.Append($$"""
            SELECT {{o.CategoryId}}, {{o.Status}}, COUNT(*)
            FROM {{o}}
            GROUP BY {{apiRequestFields.Select(f => o.Column(f))}}
            """).Build();
#pragma warning restore SQLIG10
        });

        testCase.Assert();
    }

    [SqlTest(nameof(IGroupByTestSuite.GroupByWithSqlRawData))]
    public void GroupBy_WithSqlRaw(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        var rawStatus = $"UPPER({db.Context.Dialect.QuoteIdentifier("order_status")})";

        testCase.Act(() =>
        {
            db.Entity<OrderModel>(out var o);

#pragma warning disable SQLIG10
            return db.Append($$"""
            SELECT {{Sql.Raw(rawStatus)}}, COUNT(*)
            FROM {{o}}
            GROUP BY {{Sql.Raw(rawStatus)}}
            """).Build();
#pragma warning restore SQLIG10
        });

        testCase.Assert();
    }

    [SqlTest(nameof(IGroupByTestSuite.GroupByMixingTypedAndRawData))]
    public void GroupBy_MixingTypedAndRaw(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        var rawStatus = $"UPPER({db.Context.Dialect.QuoteIdentifier("order_status")})";

        testCase.Act(() =>
        {
            db.Entity<OrderModel>(out var o);

#pragma warning disable SQLIG10
            return db.Append($$"""
            SELECT {{o.CategoryId}}, {{Sql.Raw(rawStatus)}}, COUNT(*)
            FROM {{o}}
            GROUP BY {{o.CategoryId}}, {{Sql.Raw(rawStatus)}}
            """).Build();
#pragma warning restore SQLIG10
        });

        testCase.Assert();
    }
}
