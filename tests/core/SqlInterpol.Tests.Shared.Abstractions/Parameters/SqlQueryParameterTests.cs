using System.Data;
using System.Data.Common;
using SqlInterpol.AdoNet;
using SqlInterpol.Dialects;
using SqlInterpol.Execution;
using SqlInterpol.Segments;
using SqlInterpol.Testing.Specifications;
using Xunit;

namespace SqlInterpol.Tests.Parameters;

public class SqlQueryParameterTests
{
    [Fact]
    public void DefaultCollection_IsSafeOnAllReadOperations_AndThrowsIndexOutOfRange()
    {
        SqlQueryParameterCollection col = default;

        Assert.Empty(col);
        Assert.True(col.AsSpan().IsEmpty);

        int count = 0;
        foreach (ref readonly var _ in col)
        {
            count++;
        }
        Assert.Equal(0, count);

        Assert.Throws<IndexOutOfRangeException>(() => { _ = col[0]; });
        IReadOnlyList<SqlQueryParameter> asList = col;
        Assert.Throws<IndexOutOfRangeException>(() => { _ = asList[0]; });
    }

    [Fact]
    public void OutputParameterConstructor_RejectsInputDirection()
    {
        Assert.Throws<ArgumentException>(() => new SqlQueryOutputParameter<int>(ParameterDirection.Input));
    }

    [Fact]
    public void Binder_Strategy_TransformsNamesConfiguresCommandAndNormalizesOutputs()
    {
        var dialect = new AnsiDialect();
        var db = new SqlBuilder(dialect);
        var outCount = db.ParameterOut<int>();
        var segFrag = (SqlSegmentCollectionFragment)db.Fragment($"SELECT {10}, {outCount}");
        var result = db.Build(new SqlQuery(segFrag.Segments));

        var strategy = new FakePrefixStrippingStrategy();
        using var cmd = new FakeDbCommand();
        cmd.Parameters.Add(new FakeDbParameter { ParameterName = "preexisting", Value = 999 });

        var (startIndex, hasOutputs) = SqlParameterBinder.Bind(cmd, result.Parameters, dialect, strategy);

        Assert.True(strategy.ConfiguredCommand);
        Assert.Equal(1, startIndex);
        Assert.True(hasOutputs);
        Assert.Equal("0", cmd.Parameters[1].ParameterName);
        Assert.Equal("1", cmd.Parameters[2].ParameterName);

        cmd.Parameters[2].Value = "wrapped:42";
        SqlParameterBinder.ReadOutputParameters(cmd, result.Parameters, startIndex, strategy);
        Assert.Equal(42, outCount.Value);
    }

    private sealed class FakePrefixStrippingStrategy : IParameterBinderStrategy
    {
        public bool ConfiguredCommand { get; private set; }
        public string GetParameterName(string name) => name.TrimStart('@');
        public void ConfigureCommand(DbCommand command) => ConfiguredCommand = true;
        public bool ShouldSuppressDbType(Type clrType) => false;
        public object? NormalizeOutputValue(object? rawValue) =>
            rawValue is string s && s.StartsWith("wrapped:", StringComparison.Ordinal)
                ? int.Parse(s["wrapped:".Length..])
                : rawValue;
    }
}
