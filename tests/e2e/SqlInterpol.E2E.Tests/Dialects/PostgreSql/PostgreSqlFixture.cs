using SqlInterpol.E2E.Tests.Shared.Fixtures;
using Xunit;

namespace SqlInterpol.E2E.Tests.Dialects.PostgreSql;

[CollectionDefinition("PostgreSQL E2E", DisableParallelization = true)]
public sealed class PostgreSqlCollection : ICollectionFixture<PostgreSqlFixture>;