using SqlInterpol.Configuration;
using SqlInterpol.Testing.Specifications;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.Tests.Dialects.Oracle;

public abstract partial class OracleRenderExtensionTestSuiteBase : IRenderExtensionTestSuite
{
    public virtual SqlBuilder CreateBuilder(SqlInterpolOptions? options = null) => SqlBuilder.Oracle(options);

    public static TheoryData<SqlTestCase> AsDeclarationData => [new SqlTestCase(["SELECT * FROM \"dbo\".\"Products\" \"prod\""])];
    public static TheoryData<SqlTestCase> AsAliasData => [new SqlTestCase(["SELECT \"prod\".* FROM Products \"prod\""])];
        public static TheoryData<SqlTestCase> AsBaseData => [new SqlTestCase(["SELECT * FROM \"dbo\".\"Products\""])];
    public static TheoryData<SqlTestCase> AsBaseAliasOverrideData => [new SqlTestCase(["SELECT \"active_prod\".\"Id\", \"active_prod\".\"PROD_NAME\" FROM \"dbo\".\"Products\" \"active_prod\""])];
    public static TheoryData<SqlTestCase> DdlDropTableAutoBaseNameData => [new SqlTestCase(["DROP TABLE \"dbo\".\"Products\""])];
    public static TheoryData<SqlTestCase> AsColumnData => [new SqlTestCase(["SELECT \"PROD_NAME\" FROM \"dbo\".\"Products\" \"prod\""])];

    public static TheoryData<SqlTestCase> CombinedData => [new SqlTestCase([
        """
        SELECT 
            "prod"."Id", 
            "prod"."PROD_NAME"
        FROM "dbo"."Products" "prod"
        INNER JOIN "dbo"."Products" "backup_prod" ON "backup_prod"."Id" = "prod"."Id"
        """
    ])];
}
