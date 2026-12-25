using System.Data;
using SqlInterpol.Configuration;
using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.Testing.Specifications;

[SqlTestSuite(typeof(IParameterBindingTestSuite))]
public abstract partial class ParameterBindingTestSuite
{
    [SqlGeneratorIgnore]
    public abstract SqlBuilder CreateBuilder(SqlInterpolOptions? options = null);

    [SqlTest(nameof(IParameterBindingTestSuite.TypedNullsData))]
    public void ParameterBinding_TypedNulls(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        int id = 10;
        long? nullableCount = null;
        string? label = null;
        byte[]? payload = null;

        testCase.Act(() =>
        {
            db.Entity<ParameterProbe>(out var p);
            return db.Append($"INSERT INTO {p} ({p.Id}, {p.NullableCount}, {p.Label}, {p.Payload}) VALUES ({id}, {nullableCount}, {label}, {payload})").Build();
        });

        testCase.Assert();
        db.AssertAotIntercepted();
    }

    [SqlTest(nameof(IParameterBindingTestSuite.ExplicitInputMetadataData))]
    public void ParameterBinding_ExplicitInputMetadata(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        int id = 11;

        testCase.Act(() =>
        {
            db.Entity<ParameterProbe>(out var p);
            return db.Append($"INSERT INTO {p} ({p.Id}, {p.Label}, {p.Amount}) VALUES ({id}, {db.Parameter("SKU-01", DbType.AnsiString, size: 32)}, {db.Parameter(12.34m, precision: 18, scale: 2)})").Build();
        });

        testCase.Assert();
        db.AssertAotIntercepted();
    }

    [SqlTest(nameof(IParameterBindingTestSuite.EnumIntegerFormatData))]
    public void ParameterBinding_EnumIntegerFormat(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        db.Context.Options.EnumFormat = SqlEnumFormat.Integer;

        int id = 12;
        var flags = ParameterTestFlags.Read | ParameterTestFlags.Admin;
        ParameterTestFlags? nullFlags = null;

        testCase.Act(() =>
        {
            db.Entity<ParameterProbe>(out var p);
            return db.Append($"INSERT INTO {p} ({p.Id}, {p.FlagsInt}, {p.NullableCount}) VALUES ({id}, {flags}, {nullFlags})").Build();
        });

        testCase.Assert();
        db.AssertAotIntercepted();
    }

    [SqlTest(nameof(IParameterBindingTestSuite.EnumStringFormatData))]
    public void ParameterBinding_EnumStringFormat(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        db.Context.Options.EnumFormat = SqlEnumFormat.String;

        int id = 13;
        var flags = ParameterTestFlags.Read | ParameterTestFlags.Admin;
        ParameterTestFlags? nullFlags = null;

        testCase.Act(() =>
        {
            db.Entity<ParameterProbe>(out var p);
            return db.Append($"INSERT INTO {p} ({p.Id}, {p.FlagsText}, {p.Label}) VALUES ({id}, {flags}, {nullFlags})").Build();
        });

        testCase.Assert();
        db.AssertAotIntercepted();
    }

    [SqlTest(nameof(IParameterBindingTestSuite.ScalarCollectionsAndEnumsData))]
    public void ParameterBinding_ScalarCollectionsAndEnums(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        db.Context.Options.EnumFormat = SqlEnumFormat.Integer;

        int[] ids = [1, 2, 3];
        ParameterTestFlags[] targetFlags = [ParameterTestFlags.Read, ParameterTestFlags.Read | ParameterTestFlags.Admin];

        testCase.Act(() =>
        {
            db.Entity<ParameterProbe>(out var p);
            return db.Append($"SELECT {p.Id}, {p.Label} FROM {p} WHERE {p.Id} IN ({ids}) AND {p.FlagsInt} IN ({targetFlags}) ORDER BY {p.Id}").Build();
        });

        testCase.Assert();
        db.AssertAotIntercepted();
    }

    [SqlTest(nameof(IParameterBindingTestSuite.ChainedAppendSequencingData))]
    public void ParameterBinding_ChainedAppendSequencing(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        int[] ids = [1, 2, 3];
        decimal minAmount = 15.00m;

        testCase.Act(() =>
        {
            db.Entity<ParameterProbe>(out var p);
            return db
                .Append($"SELECT {p.Id}, {p.Label} FROM {p}")
                .Append($" WHERE {p.Id} IN ({ids})")
                .Append($" AND {p.Amount} >= {db.Parameter(minAmount, precision: 18, scale: 2)}")
                .Append($" AND {p.Label} <> {db.Parameter("Gamma", DbType.AnsiString, size: 50)}")
                .Append($" ORDER BY {p.Id}")
                .Build();
        });

        testCase.Assert();
        db.AssertAotIntercepted();
    }
}
