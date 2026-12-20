using SqlInterpol.Configuration;
using SqlInterpol.Testing.Specifications;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.Extensibility.Tests.Dialects.CustomDb;

public partial class CustomDbUpsertTestSuite : IUpsertTestSuite
{
    public SqlBuilder CreateBuilder(SqlInterpolOptions? options = null) => 
#if CSHARP14_EXTENSION_TYPES
        SqlBuilder.CustomDb(options);
#else
        SqlBuilderFactory.CustomDb(options);
#endif

    public static TheoryData<SqlTestCase> UpsertData => [new SqlTestCase(
        expectedSql: [
            """
            INSERT INTO <<dbo>>.<<Products>> (<<Id>>, <<PROD_NAME>>, <<CategoryId>>, <<Price>>)
            VALUES (!!100, !!101, !!102, !!103)
            ON CONFLICT <<Id>>
            DO UPDATE SET <<PROD_NAME>> = !!104, <<Price>> = !!105
            """
        ],
        expectedParameters: [42, "Apple", 1, 10m, "Apple", 10m]
    )];

    public static TheoryData<SqlTestCase> ExplicitUpsertData => [new SqlTestCase(
        expectedSql: [
            """
            INSERT INTO <<dbo>>.<<Products>> (<<Id>>, <<PROD_NAME>>, <<Price>>)
            VALUES (!!100, !!101, !!102)
            ON CONFLICT (<<Id>>)
            DO UPDATE SET <<Price>> = !!103
            """
        ],
        expectedParameters: [1, "Apple", 99.99m, 99.99m]
    )];

    public static TheoryData<SqlTestCase> OnConflictData => [new SqlTestCase(
        expectedSql: [
            """
            INSERT INTO <<dbo>>.<<Products>> (<<Id>>, <<PROD_NAME>>)
            VALUES (!!100, !!101)
            ON CONFLICT DO NOTHING
            """
        ],
        expectedParameters: [1, "Apple"]
    )];

    public static TheoryData<SqlTestCase> UpsertTemplateData => [new SqlTestCase(expectedExceptionType: typeof(SqlDialectException))];
}
