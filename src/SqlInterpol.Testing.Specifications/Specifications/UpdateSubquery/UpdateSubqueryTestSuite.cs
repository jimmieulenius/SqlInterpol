using SqlInterpol.Configuration;
using SqlInterpol.Schema;
using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.Testing.Specifications;

[SqlTestSuite(typeof(IUpdateSubqueryTestSuite))]
public abstract partial class UpdateSubqueryTestSuite
{
    protected const decimal TargetPrice = 99.99m;

    [SqlGeneratorIgnore]
    public abstract SqlBuilder CreateBuilder(SqlInterpolOptions? options = null);

    [SqlTest(nameof(IUpdateSubqueryTestSuite.UpdateSubqueryData))]
    public void Update_AgainstRawSubquery(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        var dialect = db.Context.Dialect;
        var rawSql = $"SELECT {dialect.QuoteIdentifier("CategoryId")}, {dialect.QuoteIdentifier("Price")} FROM {dialect.QuoteEntityName("Products", "dbo")} WHERE {dialect.QuoteIdentifier("Price")} > 0";
        var updateDto = new { Price = TargetPrice };

        testCase.Act(() => 
        {
            db.Entity<OrderStatsModel>(out var stats);

#pragma warning disable SQLIG10
            return db.Append($$"""
                UPDATE (
                    {{db.Query(stats, () => db.Append($$"""
                        {{Sql.Raw(rawSql)}}
                        """))}}
                ) AS {{"stats"}}
                SET {{updateDto}}
                WHERE {{stats.CategoryId}} = 5
                """).Build();
#pragma warning restore SQLIG10
        });

        testCase.Assert();
    }

    [SqlTest(nameof(IUpdateSubqueryTestSuite.UpdateTypeSafeSubqueryData))]
    public void Update_AgainstTypeSafeSubquery(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        var updateDto = new { Price = TargetPrice };

        testCase.Act(() => 
        {
            db.Entity<OrderStatsModel>(out var stats)
              .Entity<Product>(out var p);

#pragma warning disable SQLIG10
            return db.Append($$"""
                UPDATE (
                    {{db.Query(stats, () => db.Append($$"""
                        SELECT
                            {{p.CategoryId}} AS {{stats.CategoryId}},
                            {{p.Price}} AS {{stats.Price}}
                        FROM {{p}} AS {{"p"}}
                        WHERE {{p.Price}} > 0
                        """))}}
                ) AS {{"stats"}}
                SET {{updateDto}}
                WHERE {{stats.CategoryId}} = 5
                """).Build();
#pragma warning restore SQLIG10
        });

        testCase.Assert();
    }
}
