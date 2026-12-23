using SqlInterpol.E2E.Tests.Shared.Fixtures;
using Xunit;

namespace SqlInterpol.E2E.Tests.Dialects.MySql;

[CollectionDefinition("MySql E2E", DisableParallelization = true)]
public sealed class MySqlCollection : ICollectionFixture<MySqlFixture>;