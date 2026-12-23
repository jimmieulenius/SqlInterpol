using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.E2E.Tests.Shared.Smoke;
using Xunit;

namespace SqlInterpol.Dapper.E2E.Tests.Dialects;

[Trait("Category", "SqLite")]
[Trait("Category", "E2E")]
public sealed class SqLiteDapperE2ETests(SqLiteFixture fixture)
    : DapperE2ETestSuiteBase, IClassFixture<SqLiteFixture>
{
    protected override SqlFixtureBase Fixture => fixture;
    protected override bool SupportsStoredProcedures => false;
    protected override bool SupportsInputOutputProcedures => false;
    protected override string SmokeItemsTableDdl => SmokeDialectSchemas.SqLite.SmokeItemsTable;
}
