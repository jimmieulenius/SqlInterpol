using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using SqlInterpol.AdoNet;
using SqlInterpol.Dapper;
using SqlInterpol.Dialects;
using SqlInterpol.EFCore;
using CustomDbSqlDialect = SqlInterpol.Extensibility.Dialects.CustomDbSqlDialect;
using Xunit;

namespace SqlInterpol.Extensibility.Integrations.Tests;

public class DialectFactoryWrappedResolverTests
{
    // Matches SqlDialectFactory's built-in SqLite matcher (t.Name == "SqliteConnection")
        private class SqliteConnection : DbConnection
    {
        [AllowNull] public override string ConnectionString { get; set; } = string.Empty;
        public override string Database => "SqliteDb";
        public override string DataSource => "SqliteSource";
        public override string ServerVersion => "1.0";
        public override ConnectionState State => ConnectionState.Closed;
        public override void ChangeDatabase(string databaseName) { }
        public override void Close() { }
        public override void Open() { }
        protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) => throw new NotImplementedException();
        protected override DbCommand CreateDbCommand() => throw new NotImplementedException();
    }

    private sealed class SubclassedSqliteConnection : SqliteConnection;

    private sealed class SubclassedCustomDbConnection : CustomDbConnection;

    private sealed class InnerDecoratorDbConnection(DbConnection inner) : DbConnection
    {
        public DbConnection InnerConnection { get; } = inner;

        [AllowNull]
        public override string ConnectionString
        {
            get => InnerConnection.ConnectionString;
            set => InnerConnection.ConnectionString = value;
        }

        public override string Database => InnerConnection.Database;
        public override string DataSource => InnerConnection.DataSource;
        public override string ServerVersion => InnerConnection.ServerVersion;
        public override ConnectionState State => InnerConnection.State;
        public override void ChangeDatabase(string databaseName) => InnerConnection.ChangeDatabase(databaseName);
        public override void Close() => InnerConnection.Close();
        public override void Open() => InnerConnection.Open();
        protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) => InnerConnection.BeginTransaction(isolationLevel);
        protected override DbCommand CreateDbCommand() => InnerConnection.CreateCommand();
    }

    private sealed class ProfiledDecoratorDbConnection(DbConnection wrapped) : DbConnection
    {
        public DbConnection WrappedConnection { get; } = wrapped;

        [AllowNull]
        public override string ConnectionString
        {
            get => WrappedConnection.ConnectionString;
            set => WrappedConnection.ConnectionString = value;
        }

        public override string Database => WrappedConnection.Database;
        public override string DataSource => WrappedConnection.DataSource;
        public override string ServerVersion => WrappedConnection.ServerVersion;
        public override ConnectionState State => WrappedConnection.State;
        public override void ChangeDatabase(string databaseName) => WrappedConnection.ChangeDatabase(databaseName);
        public override void Close() => WrappedConnection.Close();
        public override void Open() => WrappedConnection.Open();
        protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) => WrappedConnection.BeginTransaction(isolationLevel);
        protected override DbCommand CreateDbCommand() => WrappedConnection.CreateCommand();
    }

    private sealed class InMemoryOverrideDbContext : DbContext
    {
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseInMemoryDatabase("DialectFactoryWrappedResolverTests");
        }
    }

    [Fact]
    public void TryResolveConnection_UnwrapsNestedDecoratorConnections_ForBuiltInAndCustomDialects()
    {
        using var rawSqlite = new SubclassedSqliteConnection();
        using var wrappedOnce = new InnerDecoratorDbConnection(rawSqlite);
        using var wrappedTwice = new ProfiledDecoratorDbConnection(wrappedOnce);

        var adoBuilder = SqlInterpolAdoNetExtensions.CreateSqlBuilder(wrappedTwice);
        var dapperBuilder = SqlInterpolDapperExtensions.CreateSqlBuilder(wrappedTwice);

        Assert.Equal(SqlDialectKind.SqLite, adoBuilder.Context.Dialect.Kind);
        Assert.Equal(SqlDialectKind.SqLite, dapperBuilder.Context.Dialect.Kind);

        Func<Type, ISqlDialect?> customResolver = static t =>
            t == typeof(CustomDbConnection) ? new CustomDbSqlDialect() : null;

        SqlDialectFactory.ConnectionResolvers.Add(customResolver);
        try
        {
            using var subConn = new SubclassedCustomDbConnection();
            using var decoratedCustom = new ProfiledDecoratorDbConnection(new InnerDecoratorDbConnection(subConn));

            var resolved = SqlDialectFactory.TryResolveConnection(decoratedCustom);
            Assert.IsType<CustomDbSqlDialect>(resolved);
        }
        finally
        {
            SqlDialectFactory.ConnectionResolvers.Remove(customResolver);
        }
    }

    [Fact]
    public void ConnectionAndProviderResolvers_OverrideBuiltInMappings_OnWrappedAndNativeTargets()
    {
        Assert.Equal(SqlDialectKind.SqLite, SqlDialectFactory.TryResolveProvider("Microsoft.EntityFrameworkCore.Sqlite")?.Kind);

        Func<Type, ISqlDialect?> wrapperOverride = static t =>
            t == typeof(ProfiledDecoratorDbConnection) ? new CustomDbSqlDialect() : null;
        Func<string, ISqlDialect?> providerOverride = static name =>
            name is "Microsoft.EntityFrameworkCore.Sqlite" or "Microsoft.EntityFrameworkCore.InMemory"
                ? new CustomDbSqlDialect()
                : null;

        SqlDialectFactory.ConnectionResolvers.Add(wrapperOverride);
        SqlDialectFactory.ProviderResolvers.Add(providerOverride);
        try
        {
            using var sqlite = new SqliteConnection();
            using var decorated = new ProfiledDecoratorDbConnection(sqlite);

            var connBuilder = SqlInterpolDapperExtensions.CreateSqlBuilder(decorated);
            Assert.IsType<CustomDbSqlDialect>(connBuilder.Context.Dialect);

            Assert.IsType<CustomDbSqlDialect>(SqlDialectFactory.TryResolveProvider("Microsoft.EntityFrameworkCore.Sqlite"));

            using var dbContext = new InMemoryOverrideDbContext();
            var efBuilder = dbContext.CreateSqlBuilder();
            Assert.IsType<CustomDbSqlDialect>(efBuilder.Context.Dialect);
        }
        finally
        {
            SqlDialectFactory.ConnectionResolvers.Remove(wrapperOverride);
            SqlDialectFactory.ProviderResolvers.Remove(providerOverride);
        }
    }
}
