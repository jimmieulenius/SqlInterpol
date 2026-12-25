using System.Data;
using System.Data.Common;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SqlInterpol.AdoNet;
using SqlInterpol.EFCore;

namespace SqlInterpol.EntityFrameworkCore.Tests;

public class EFCoreBinderStrategyTests
{
    private sealed class EfStrategyDbContext(DbContextOptions<EfStrategyDbContext> options) : DbContext(options);

    private sealed class ExplicitEfOutputStrategy(int value) : IParameterBinderStrategy
    {
        public sealed record Box(int Value);

        public int PopulateCalls { get; private set; }
        public int NormalizeCalls { get; private set; }

        public string GetParameterName(string name) => name;
        public void ConfigureCommand(DbCommand command) { }
        public bool ShouldSuppressDbType(Type clrType) => false;
        public ParameterDirection GetParameterDirection(ParameterDirection direction, CommandType commandType) =>
            ParameterDirection.Input;

        public void PopulateOutputParameters(
            DbConnection connection,
            DbTransaction? transaction,
            CommandType commandType,
            SqlQueryParameterCollection parameters,
            DbParameter[] dbParameters)
        {
            PopulateCalls++;
            dbParameters[0].Value = new Box(value);
        }

        public object? NormalizeOutputValue(object? rawValue)
        {
            NormalizeCalls++;
            return rawValue is Box b ? b.Value : rawValue;
        }
    }

    [Fact]
    public async Task ExecuteSqlAsync_ForwardsExplicitStrategy_AndNormalizesOutput()
    {
        await using var conn = new SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();

        var options = new DbContextOptionsBuilder<EfStrategyDbContext>()
            .UseSqlite(conn)
            .Options;

        await using var context = new EfStrategyDbContext(options);
        var db = context.CreateSqlBuilder();
        var outVal = db.ParameterOut<int>();
        var query = db.Append($"SELECT {outVal}").Build();
        var strategy = new ExplicitEfOutputStrategy(5150);

        await context.ExecuteSqlAsync(query, strategy: strategy);

        Assert.Equal(1, strategy.PopulateCalls);
        Assert.Equal(1, strategy.NormalizeCalls);
        Assert.Equal(5150, outVal.Value);
    }
}
