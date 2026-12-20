using SqlInterpol.Configuration;
using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.Testing.Specifications;

[SqlTestSuite(typeof(IGroupBySubqueryTestSuite))]
public abstract partial class GroupBySubqueryTestSuite
{
    [SqlGeneratorIgnore]
    public abstract SqlBuilder CreateBuilder(SqlInterpolOptions? options = null);

    [SqlTest(nameof(IGroupBySubqueryTestSuite.GroupBySubqueryData))]
    public void GroupBy_AgainstSubquery(SqlTestCase testCase)
    {
        var db = CreateBuilder();

        testCase.Act(() =>
        {
            db.Entity<StatsModel>(out var stats, "stats")
              .Entity<Product>(out var p, "p");

            db.Query(stats, out var statsQuery, () => db.Append($$"""
                SELECT {{p.CategoryId}} AS {{stats.CategoryId:alias}}, MAX({{p.Price}}) AS {{stats.MaxPrice:alias}} FROM {{p}} GROUP BY {{p.CategoryId}}
                """));

            return db.Append($$"""
                SELECT {{stats.CategoryId}}, COUNT(*)
                FROM {{stats:decl}}
                GROUP BY {{stats.CategoryId}}
                """).Build();
        });

        testCase.Assert();
        db.AssertAotIntercepted();
    }
}
