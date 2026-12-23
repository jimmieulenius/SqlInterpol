using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.E2E.Tests.Shared.Smoke;
using Xunit;

namespace SqlInterpol.Dapper.E2E.Tests.Dialects;

[Trait("Category", "SqlServer")]
[Trait("Category", "E2E")]
public sealed class SqlServerDapperE2ETests(SqlServerFixture fixture)
    : DapperE2ETestSuiteBase, IClassFixture<SqlServerFixture>
{
    protected override SqlFixtureBase Fixture => fixture;
    protected override string SmokeItemsTableDdl => SmokeDialectSchemas.SqlServer.SmokeItemsTable;
    protected override void SetupStoredProcedures() => SmokeDialectSchemas.SqlServer.SetupStoredProcedures(fixture);
}
