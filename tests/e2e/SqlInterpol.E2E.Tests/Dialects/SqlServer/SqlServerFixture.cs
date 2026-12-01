using SqlInterpol.E2E.Tests.Shared.Fixtures;
using Xunit;

namespace SqlInterpol.E2E.Tests.Dialects.SqlServer;

[CollectionDefinition("SqlServer E2E", DisableParallelization = true)]
public sealed class SqlServerCollection : ICollectionFixture<SqlServerFixture>;