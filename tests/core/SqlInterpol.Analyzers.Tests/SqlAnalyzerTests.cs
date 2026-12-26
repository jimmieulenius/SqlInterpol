using System.Collections.Immutable;
using System.Data;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using SqlInterpol.Analyzers;
using SqlInterpol.Dialects;
using Xunit;

namespace SqlInterpol.Analyzers.Tests;

public class SqlAnalyzerTests
{
    private static readonly Lazy<ImmutableArray<MetadataReference>> PlatformReferences = new(() =>
    {
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") is string tpa)
        {
            foreach (var p in tpa.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
                paths.Add(p);
        }

        paths.Add(typeof(SqlBuilder).Assembly.Location);
        paths.Add(typeof(DbType).Assembly.Location);

        return paths
            .Select(static p => (MetadataReference)MetadataReference.CreateFromFile(p))
            .ToImmutableArray();
    });

    private static string FormatDefaultLiteral(Type type) =>
        type == typeof(string) ? "\"\\\"\"" :
        type == typeof(bool) ? "false" :
        $"default({type.FullName})";

    private static string BuildSqlDialectAttributeSyntax()
    {
        var attrType = typeof(SqlDialectAttribute);
        var ctor = attrType
            .GetConstructors()
            .OrderBy(static c => c.GetParameters().Length)
            .First();

        var args = new List<string>();
        foreach (var p in ctor.GetParameters())
            args.Add(FormatDefaultLiteral(p.ParameterType));

        foreach (var prop in attrType.GetProperties())
        {
            bool isRequired = prop.CustomAttributes.Any(
                static a => a.AttributeType.Name == "RequiredMemberAttribute");
            if (isRequired && prop.CanWrite)
                args.Add($"{prop.Name} = {FormatDefaultLiteral(prop.PropertyType)}");
        }

        return args.Count == 0
            ? "[SqlDialect]"
            : $"[SqlDialect({string.Join(", ", args)})]";
    }

    private static ImmutableArray<DiagnosticAnalyzer> CreateAllAnalyzers() =>
    [
        new RequireInterpolatedStringAnalyzer(),
        new BuildAssignmentsMismatchAnalyzer(),
        new StringColumnMismatchAnalyzer(),
        new UnintentionalSystemMethodAnalyzer(),
        new UnsupportedDialectFeatureAnalyzer(),
        new SqlDialectAttributeAnalyzer(),
        new SqlTemplateMisuseAnalyzer(),
        new OutputParameterReuseAnalyzer(),
        new UnregisteredEntityInterpolationAnalyzer()
    ];

    private static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(
        string bodyOrMembers,
        bool isTypeLevel = false,
        bool allowCompilerErrors = false)
    {
        string members = isTypeLevel
            ? bodyOrMembers
            : $$"""
              public static void Execute(
                  bool flag,
                  int mode,
                  int[] ids,
                  string dynamicCol,
                  ISqlEntityBase<AnalyzerProduct> entity)
              {
                  {{bodyOrMembers}}
              }
              """;

        string source = $$"""
            using System;
            using System.Collections.Generic;
            using System.Data;
            using System.Linq;
            using SqlInterpol;
            using SqlInterpol.Configuration;
            using SqlInterpol.Dialects;
            using SqlInterpol.Execution;
            using SqlInterpol.Schema;
            using SqlInterpol.Segments;

            [AttributeUsage(AttributeTargets.Method)]
            public sealed class GlobalSetupAttribute : Attribute { }

            [SqlTable("Products")]
            public sealed class AnalyzerProduct
            {
                public int Id { get; set; }
                public string Name { get; set; } = string.Empty;
                public string Code { get; set; } = string.Empty;

                [SqlColumn("unit_price")]
                public decimal Price { get; set; }

                [SqlIgnore]
                public string IgnoredUiState { get; set; } = string.Empty;
            }

            public class AnalyzerHarness
            {
                {{members}}
            }
            """;

        var parseOptions = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.CSharp12);
        var tree = CSharpSyntaxTree.ParseText(source, parseOptions);
        var compilation = CSharpCompilation.Create(
            assemblyName: "SqlInterpolAnalyzerSpecTests",
            syntaxTrees: [tree],
            references: PlatformReferences.Value,
            options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        if (!allowCompilerErrors)
        {
            var compilerErrors = compilation.GetDiagnostics()
                .Where(static d => d.Severity == DiagnosticSeverity.Error)
                .ToArray();
            Assert.True(
                compilerErrors.Length == 0,
                string.Join(Environment.NewLine, compilerErrors.Select(static d => d.ToString())));
        }

        var withAnalyzers = compilation.WithAnalyzers(CreateAllAnalyzers());
        var diagnostics = await withAnalyzers.GetAnalyzerDiagnosticsAsync();
        return diagnostics
            .Where(static d => d.Id.StartsWith("SQLIA", StringComparison.Ordinal))
            .OrderBy(static d => d.Location.SourceSpan.Start)
            .ToImmutableArray();
    }

    [Fact]
    public async Task SQLIA01_CannotPassRawStrings_CanPassInterpolatedAndTemplates()
    {
        var forbidden = await AnalyzeAsync("""
            var db = SqlBuilder.PostgreSql();
            string rawFilter = "SELECT 1";
            db.Append(rawFilter);
            db.Append("SELECT 2");
            db.AppendLine("SELECT " + rawFilter);
            """, allowCompilerErrors: true);

        Assert.Equal(["SQLIA01", "SQLIA01", "SQLIA01"], forbidden.Select(static d => d.Id));

        var allowed = await AnalyzeAsync("""
            public static readonly ISqlTemplate Cached = Compile();
            private static ISqlTemplate Compile()
            {
                var b = SqlBuilder.PostgreSql();
                b.Entity<AnalyzerProduct>(out var p);
                return b.Template($"SELECT {p.Id} FROM {p} WHERE {p.Id} = {Sql.Arg("Id")}");
            }

            public static void ValidCalls(int id)
            {
                var db = SqlBuilder.PostgreSql();
                db.Entity<AnalyzerProduct>(out var p);
                db.Append($"SELECT {p.Id} FROM {p} WHERE {p.Id} = {id} ORDER BY {p.Id} {Sql.Raw("DESC")}");
                db.Append(Cached, new { Id = id });
            }
            """, isTypeLevel: true);

        Assert.Empty(allowed);
    }

    [Fact]
    public async Task SQLIA02_CannotMapMissingDtoProperty_CanMapValidProperties()
    {
        var forbidden = await AnalyzeAsync("""
            var db = SqlBuilder.PostgreSql();
            _ = Sql.BuildAssignments(entity, new { Name = "Ok", ShippingWeight = 2.5m }, db.Context);
            """);

        var diag = Assert.Single(forbidden);
        Assert.Equal("SQLIA02", diag.Id);
        Assert.Equal(DiagnosticSeverity.Error, diag.Severity);
        Assert.Contains("ShippingWeight", diag.GetMessage(), StringComparison.Ordinal);

        var allowed = await AnalyzeAsync("""
            var db = SqlBuilder.PostgreSql();
            _ = Sql.BuildAssignments(entity, new { Name = "Widget", Price = 19.99m }, db.Context);
            """);

        Assert.Empty(allowed);
    }

    [Fact]
    public async Task SQLIA03_CannotReferenceUnknownColumnLiteral_CanUseValidColumnsAndVars()
    {
        var forbidden = await AnalyzeAsync("""
            var db = SqlBuilder.PostgreSql();
            db.Entity<AnalyzerProduct>(out var p);
            _ = db.Append($"SELECT {p.Column("UnknownProp")}, {p.Column("MissingCol")} FROM {p}").Build();
            """);

        Assert.Equal(["SQLIA03", "SQLIA03"], forbidden.Select(static d => d.Id));

        var allowed = await AnalyzeAsync("""
            var db = SqlBuilder.PostgreSql();
            db.Entity<AnalyzerProduct>(out var p);
            _ = db.Append($"SELECT {p.Column("Name")}, {p.Column("unit_price")}, {p.Column(dynamicCol)} FROM {p}").Build();
            """);

        Assert.Empty(allowed);
    }

    [Fact]
    public async Task SQLIA04_CannotCallObjectMethodsOnSqlObjectsInQuery_CanCallOnClrValues()
    {
        var forbidden = await AnalyzeAsync("""
            var db = SqlBuilder.PostgreSql();
            db.Entity<AnalyzerProduct>(out var p);
            var frag = db.Fragment($"1 = 1");
            var outId = db.ParameterOut<int>();
            _ = db.Append($"SELECT {p.ToString()} FROM {p} WHERE {frag.ToString()} AND {p.Id} = {outId.GetHashCode()}").Build();
            """);

        Assert.Equal(["SQLIA04", "SQLIA04", "SQLIA04"], forbidden.Select(static d => d.Id));

        var allowed = await AnalyzeAsync("""
            var db = SqlBuilder.PostgreSql();
            db.Entity<AnalyzerProduct>(out var p);
            var frag = db.Fragment($"1 = 1");
            var correlationId = Guid.NewGuid();
            string nonSqlLog = $"Fragment debug: {frag.ToString()}";
            _ = nonSqlLog;
            _ = db.Append($"SELECT {p.Name} FROM {p} WHERE {p.Code} = {correlationId.ToString()}").Build();
            """);

        Assert.Empty(allowed);
    }

    [Fact]
    public async Task SQLIA05_CannotUseUnsupportedDialectClauses_CanUseSupportedAndLiterals()
    {
        var forbidden = await AnalyzeAsync("""
            var mysql = SqlBuilder.MySql();
            mysql.Entity<AnalyzerProduct>(out var p1);
            _ = mysql.Append($"INSERT INTO {p1} ({p1.Name}) VALUES ({"A"}) RETURNING {p1.Id}").Build();

            var sqlite = SqlBuilder.SqLite();
            sqlite.Entity<AnalyzerProduct>(out var p2);
            _ = sqlite.Append($"SELECT {p2.Id} FROM {p2} FOR UPDATE").Build();

            var oracle = SqlBuilder.Oracle();
            oracle.Entity<AnalyzerProduct>(out var p3);
            _ = oracle.Append($"SELECT {p3.Id} FROM {p3} FOR SHARE").Build();
            """);

        Assert.Equal(["SQLIA05", "SQLIA05", "SQLIA05"], forbidden.Select(static d => d.Id));

        var allowed = await AnalyzeAsync("""
            var pg = SqlBuilder.PostgreSql();
            pg.Entity<AnalyzerProduct>(out var p);
            _ = pg.Append($"INSERT INTO {p} ({p.Name}) VALUES ({"A"}) RETURNING {p.Id}").Build();

            var mysql = SqlBuilder.MySql();
            mysql.Entity<AnalyzerProduct>(out var pm);
            _ = mysql.Append($"SELECT {pm.Id} FROM {pm} WHERE {pm.Name} = 'RETURNING FOR SHARE'").Build();
            """);

        Assert.Empty(allowed);
    }

    [Fact]
    public async Task SQLIA06_CannotOmitSqlDialectAttributeOnConcreteDialect_CanOmitOnAbstract()
    {
        var forbidden = await AnalyzeAsync("""
            public sealed class UnannotatedCustomDialect : AnsiDialect { }
            """, isTypeLevel: true);

        var diag = Assert.Single(forbidden);
        Assert.Equal("SQLIA06", diag.Id);

        string attrSyntax = BuildSqlDialectAttributeSyntax();
        var allowed = await AnalyzeAsync($$"""
            public abstract class AbstractBaseCustomDialect : AnsiDialect { }

            {{attrSyntax}}
            public sealed class AnnotatedCustomDialect : AbstractBaseCustomDialect { }
            """, isTypeLevel: true);

        Assert.Empty(allowed);
    }

    [Fact]
    public async Task SQLIA07_CannotCompileTemplateInInstanceMethod_CanCompileInStaticOrSetup()
    {
        var forbidden = await AnalyzeAsync("""
            public SqlQueryResult InstanceEndpoint(int id)
            {
                var db = SqlBuilder.PostgreSql();
                db.Entity<AnalyzerProduct>(out var p);
                var tpl = db.Template($"SELECT {p.Id} FROM {p} WHERE {p.Id} = {Sql.Arg("Id")}");
                return db.Append(tpl, new { Id = id }).Build();
            }
            """, isTypeLevel: true);

        var diag = Assert.Single(forbidden);
        Assert.Equal("SQLIA07", diag.Id);

        var allowed = await AnalyzeAsync("""
            private ISqlTemplate? _benchTemplate;

            public static ISqlTemplate StaticFactory()
            {
                var db = SqlBuilder.PostgreSql();
                db.Entity<AnalyzerProduct>(out var p);
                return db.Template($"SELECT {p.Id} FROM {p} WHERE {p.Id} = {Sql.Arg("Id")}");
            }

            [GlobalSetup]
            public void BenchmarkSetup()
            {
                var db = SqlBuilder.PostgreSql();
                db.Entity<AnalyzerProduct>(out var p);
                _benchTemplate = db.Template($"SELECT {p.Id} FROM {p} WHERE {p.Id} = {Sql.Arg("Id")}");
            }
            """, isTypeLevel: true);

        Assert.Empty(allowed);
    }

    [Fact]
    public async Task SQLIA08_CannotReuseOutputHandleAcrossHolesQueriesLoopsOrTemplates()
    {
        var sameString = await AnalyzeAsync("""
            var db = SqlBuilder.PostgreSql();
            var outId = db.ParameterOut<int>();
            _ = db.Append($"CALL my_proc({outId}, {outId})").Build();
            """);
        Assert.Equal(["SQLIA08"], sameString.Select(static d => d.Id));

        var sequential = await AnalyzeAsync("""
            var db = SqlBuilder.PostgreSql();
            var total = db.ParameterInOut(10m, precision: 18, scale: 2);
            _ = db.Append($"CALL step_one({total})").Append($"CALL step_two({total})").Build();

            var status = db.ParameterOut<string>(size: 32);
            _ = db.Append($"CALL first_query({status})").Build();
            _ = db.Append($"CALL second_query({status})").Build();
            """);
        Assert.Equal(["SQLIA08", "SQLIA08"], sequential.Select(static d => d.Id));

        var inLoop = await AnalyzeAsync("""
            var db = SqlBuilder.PostgreSql();
            var loopOut = db.ParameterOut<int>();
            foreach (var id in ids)
            {
                _ = db.Append($"CALL per_item({id}, {loopOut})").Build();
            }
            """);
        Assert.Equal(["SQLIA08"], inLoop.Select(static d => d.Id));

        var inTemplate = await AnalyzeAsync("""
            public static ISqlTemplate BadTemplate()
            {
                var db = SqlBuilder.PostgreSql();
                var outId = db.ParameterOut<int>();
                return db.Template($"CALL my_proc({Sql.Arg("Id")}, {outId})");
            }
            """, isTypeLevel: true);
        Assert.Equal(["SQLIA08"], inTemplate.Select(static d => d.Id));
    }

    [Fact]
    public async Task SQLIA08_CanUseBranchesInputWrappersReassignmentAndValueReads()
    {
        var allowed = await AnalyzeAsync("""
            var db = SqlBuilder.PostgreSql();

            var reusableInput = db.Parameter("SKU-01", DbType.AnsiString, size: 32);
            _ = db.Append($"SELECT {reusableInput}, {reusableInput}").Build();
            foreach (var id in ids)
            {
                _ = db.Append($"SELECT {id}, {reusableInput}").Build();
            }

            var branchOut = db.ParameterOut<int>();
            if (flag)
                db.Append($"CALL fast_proc({branchOut})");
            else
                db.Append($"CALL slow_proc({branchOut})");
            _ = db.Build();

            var switchOut = db.ParameterInOut(100m, precision: 18, scale: 2);
            _ = mode switch
            {
                1 => db.Append($"CALL proc_a({switchOut})").Build(),
                _ => db.Append($"CALL proc_b({switchOut})").Build()
            };

            SqlQueryOutputParameter<int> stepOut;
            foreach (var id in ids)
            {
                stepOut = db.ParameterOut<int>();
                _ = db.Append($"CALL fetch_next({id}, {stepOut})").Build();
                _ = db.Append($"SELECT {stepOut.Value}, {db.Parameter(stepOut.Value, DbType.Int32)}").Build();
            }

            var guardOut = db.ParameterOut<int>();
            if (mode == 99)
            {
                _ = db.Append($"CALL early_exit({guardOut})").Build();
                return;
            }
            _ = db.Append($"CALL normal_flow({guardOut})").Build();
            """);

        Assert.Empty(allowed);
    }

    [Fact]
    public async Task SQLIA09_CannotDetachProxyOrInterpolateCrossMethodEntity_CanUseColumnAndDataDtos()
    {
        var forbidden = await AnalyzeAsync("""
            public static void BrokenHelper(SqlBuilder db, AnalyzerProduct p, string sortColumn, decimal minPrice)
            {
                db.AppendLine($"AND {p.Price} >= {minPrice}");
                db.AppendLine($"ORDER BY {p.Name} DESC");
            }

            [SqlQuery]
            public static void BrokenSqlQueryHelper(SqlBuilder db, AnalyzerProduct p)
            {
                db.Entity<AnalyzerProduct>(out var other);
                db.Append($"SELECT {other.Id} FROM {other} WHERE {other.Id} = {p.Id}");
            }

            public static void DetachedLocalTrap(string sortColumn)
            {
                var db = SqlBuilder.PostgreSql();
                db.Entity<AnalyzerProduct>(out var p);
                object sortRef = sortColumn switch { "price" => p.Price, _ => p.Name };
                var aliasCopy = p;
                db.Append($"SELECT {aliasCopy.Id} FROM {p} ORDER BY {sortRef}");
            }
            """, isTypeLevel: true);

        Assert.Equal(
            ["SQLIA09", "SQLIA09", "SQLIA09", "SQLIA09", "SQLIA09"],
            forbidden.Select(static d => d.Id));

        var allowed = await AnalyzeAsync("""
            public static void ValidHelper(SqlBuilder db, AnalyzerProduct p, string sortColumn, decimal minPrice)
            {
                db.AppendLine($"AND {p.Column(p.Price)} >= {minPrice}");
                ISqlFragment sortCol = sortColumn switch
                {
                    "price" => p.Column(p.Price),
                    _ => p.Column(p.Name)
                };
                db.AppendLine($"ORDER BY {sortCol} DESC");
            }

            [SqlQuery]
            public static void ValidSqlQueryHelper(SqlBuilder db, AnalyzerProduct p)
            {
                db.Entity<AnalyzerProduct>(out var other);
                db.Append($"SELECT {other.Id} FROM {other} WHERE {other.Id} = {p.Column(p.Id)}");
            }

            public static void ValidInsertDataEntity(SqlBuilder db, AnalyzerProduct dataToSave)
            {
                db.Entity<AnalyzerProduct>(out var p);
                db.Append($"INSERT INTO {p} ({p.Name}, {p.Price}) VALUES ({dataToSave.Name}, {dataToSave.Price})");
            }

            public static void ValidValueComparisonOnDataDto(SqlBuilder db, AnalyzerProduct filterDto)
            {
                db.Append($"AND \"Price\" >= {filterDto.Price}");
            }
            """, isTypeLevel: true);

        Assert.Empty(allowed);
    }
}
