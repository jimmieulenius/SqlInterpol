using SqlInterpol.Configuration;
using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.Testing.Specifications;

[SqlTestSuite(typeof(IOrderBySubqueryTestSuite))]
public abstract partial class OrderBySubqueryTestSuite
{
    [SqlGeneratorIgnore]
    public abstract SqlBuilder CreateBuilder(SqlInterpolOptions? options = null);

    [SqlTest(nameof(IOrderBySubqueryTestSuite.OrderBySubqueryData))]
    public void OrderBy_AgainstSubquery(SqlTestCase testCase)
    {
        var db = CreateBuilder();

        testCase.Act(() => 
        {
            db.Entity<StatsModel>(out var stats, "stats")
              .Entity<Product>(out var p, "p");

            return db.Append($$"""
                SELECT *
                FROM
                (
                    SELECT
                        {{p.CategoryId}} AS {{stats.CategoryId:alias}},
                        MAX({{p.Price}}) AS {{stats.MaxPrice:alias}}
                    FROM {{p}}
                    GROUP BY {{p.CategoryId}}
                ) AS {{stats:alias}}
                ORDER BY {{stats.MaxPrice}} DESC
                """).Build();
        });

        testCase.Assert();
        db.AssertAotIntercepted();
    }
}
