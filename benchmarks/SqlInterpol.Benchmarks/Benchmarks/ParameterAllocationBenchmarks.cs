using System.Data;
using BenchmarkDotNet.Attributes;

namespace SqlInterpol.Benchmarks;

[MemoryDiagnoser]
[MarkdownExporter]
public class ParameterAllocationBenchmarks
{
    private SqlBuilder _zeroParamBuilder = null!;
    private SqlBuilder _fiveParamBuilder = null!;
    private SqlBuilder _inputWrapperBuilder = null!;
    private SqlBuilder _clearRebuildBuilder = null!;

    private readonly int _id = 42;
    private readonly string _status = "Active";
    private readonly decimal _minTotal = 99.95m;
    private readonly bool _isVerified = true;
    private readonly long _tenantId = 1001L;

    [GlobalSetup]
    public void Setup()
    {
        _zeroParamBuilder = SqlBuilder.PostgreSql();
        _fiveParamBuilder = SqlBuilder.PostgreSql();
        _inputWrapperBuilder = SqlBuilder.PostgreSql();
        _clearRebuildBuilder = SqlBuilder.PostgreSql();

        // Warm up internal List<SqlSegment> and List<SqlQueryParameter> capacities once
        _zeroParamBuilder.Append($"SELECT 1").Build();
        _fiveParamBuilder.Append($"SELECT {_id}, {_status}, {_minTotal}, {_isVerified}, {_tenantId}").Build();
        _inputWrapperBuilder.Append($"SELECT {_inputWrapperBuilder.Parameter(_status)}, {_inputWrapperBuilder.Parameter(_id)}").Build();
        _clearRebuildBuilder.Append($"SELECT {_id}, {_status}, {_minTotal}, {_isVerified}, {_tenantId}").Build();
    }

    // 1. 0-parameter query: 0 B in parameter path (SqlQueryParameterCollection.Empty)
    [Benchmark(Baseline = true)]
    public SqlQueryParameterCollection ZeroParam_ContextOnly()
    {
        var ctx = _zeroParamBuilder.Context;
        var parameters = ctx.GetParameters();
        ctx.Reset();
        return parameters;
    }

    [Benchmark]
    public SqlQueryResult ZeroParam_AotBuild_ReusedBuilder()
    {
        return _zeroParamBuilder.Append($"SELECT 1").Build();
    }

    // 2. 5-parameter input query: 1 x SqlQueryParameter[5] in parameter path
    [Benchmark]
    public SqlQueryParameterCollection FiveParam_ContextOnly()
    {
        var ctx = _fiveParamBuilder.Context;
        ctx.AddParameter(_id);
        ctx.AddParameter(_status);
        ctx.AddParameter(_minTotal);
        ctx.AddParameter(_isVerified);
        ctx.AddParameter(_tenantId);
        var parameters = ctx.GetParameters();
        ctx.Reset();
        return parameters;
    }

    [Benchmark]
    public SqlQueryResult FiveParam_AotBuild_ReusedBuilder()
    {
        return _fiveParamBuilder.Append($"SELECT {_id}, {_status}, {_minTotal}, {_isVerified}, {_tenantId}").Build();
    }

    // 3. SqlQueryInputParameter<T>: zero wrapper struct boxing
    [Benchmark]
    public SqlQueryResult InputWrapper_NoOverrides_AotBuild()
    {
        var db = _inputWrapperBuilder;
        return db.Append($"SELECT {db.Parameter(_status)}, {db.Parameter(_id)}").Build();
    }

    [Benchmark]
    public SqlQueryResult InputWrapper_WithDbTypeAndSize_AotBuild()
    {
        var db = _inputWrapperBuilder;
        return db.Append($"SELECT {db.Parameter(_status, DbType.AnsiString, size: 32)}, {db.Parameter(_id)}").Build();
    }

    // 4. SqlBuilder.Clear() + rebuild: 0 B list reallocation on _segments / _params
    [Benchmark]
    public SqlQueryResult ClearAndRebuild_FiveParams_AotBuild()
    {
        var db = _clearRebuildBuilder;
        db.Clear();
        return db.Append($"SELECT {_id}, {_status}, {_minTotal}, {_isVerified}, {_tenantId}").Build(clear: false);
    }
}
