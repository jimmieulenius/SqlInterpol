using System.Collections.Immutable;
using System.Data;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using SqlInterpol.Analyzers;
using SqlInterpol.Generators;
using Xunit;

namespace SqlInterpol.Analyzers.Tests;

public class AotGeneratorAnalyzerCoexistenceTests
{
    private const string UserFilePath = "CoexistenceTest.cs";
    private const string DefaultInterceptorsNamespaces = "SqlInterpol.Generators.Generated";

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

    private static ISourceGenerator CreateAotSourceGenerator()
    {
        object generator = new SqlAotInterceptorGenerator();
        return generator switch
        {
            IIncrementalGenerator inc => inc.AsSourceGenerator(),
            ISourceGenerator sg => sg,
            _ => throw new InvalidOperationException(
                $"Unexpected generator type: {generator.GetType().FullName}")
        };
    }

    private sealed class TestAnalyzerConfigOptions(IReadOnlyDictionary<string, string> values)
        : AnalyzerConfigOptions
    {
        public override bool TryGetValue(string key, [NotNullWhen(true)] out string? value) =>
            values.TryGetValue(key, out value);
    }

    private sealed class TestAnalyzerConfigOptionsProvider(IReadOnlyDictionary<string, string> globalValues)
        : AnalyzerConfigOptionsProvider
    {
        private readonly AnalyzerConfigOptions _global = new TestAnalyzerConfigOptions(globalValues);
        private readonly AnalyzerConfigOptions _empty = new TestAnalyzerConfigOptions(
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase));

        public override AnalyzerConfigOptions GlobalOptions => _global;
        public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => _empty;
        public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => _empty;
    }

    private static CSharpParseOptions CreateParseOptions(string interceptorsNamespaces) =>
        CSharpParseOptions.Default
            .WithLanguageVersion(LanguageVersion.CSharp12)
            .WithFeatures(
            [
                new KeyValuePair<string, string>("InterceptorsNamespaces", interceptorsNamespaces),
                new KeyValuePair<string, string>("InterceptorsPreviewNamespaces", interceptorsNamespaces)
            ]);

    private static TestAnalyzerConfigOptionsProvider CreateOptionsProvider(string interceptorsNamespaces) =>
        new(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["build_property.InterceptorsNamespaces"] = interceptorsNamespaces,
            ["build_property.InterceptorsPreviewNamespaces"] = interceptorsNamespaces,
            ["build_property.SqlInterpolDisableAot"] = "false"
        });

    private sealed record CoexistenceRunResult(
        Compilation UpdatedCompilation,
        GeneratorDriverRunResult GeneratorResult,
        ImmutableArray<Diagnostic> AnalyzerDiagnostics);

    private static async Task<CoexistenceRunResult> RunGeneratorAndAnalyzersAsync(
        string classMembers,
        bool assertZeroCompilerErrors = true)
    {
        string source = $$"""
            using System;
            using System.Collections.Generic;
            using System.Data;
            using System.Linq;
            using SqlInterpol;
            using SqlInterpol.Configuration;
            using SqlInterpol.Dialects;
            using SqlInterpol.Schema;

            [SqlTable("Products")]
            public sealed class CoexistenceProduct
            {
                public int Id { get; set; }
                public string Name { get; set; } = string.Empty;

                [SqlColumn("unit_price")]
                public decimal Price { get; set; }
            }

            public static class CoexistenceHarness
            {
                {{classMembers}}
            }
            """;

        string activeNamespaces = DefaultInterceptorsNamespaces;
        Compilation updatedCompilation;
        GeneratorDriverRunResult runResult;

        while (true)
        {
            var parseOptions = CreateParseOptions(activeNamespaces);
            var optionsProvider = CreateOptionsProvider(activeNamespaces);
            var tree = CSharpSyntaxTree.ParseText(
                source,
                parseOptions,
                path: UserFilePath,
                encoding: Encoding.UTF8);

            var compilation = CSharpCompilation.Create(
                assemblyName: "SqlInterpolCoexistenceTests",
                syntaxTrees: [tree],
                references: PlatformReferences.Value,
                options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

            GeneratorDriver driver = CSharpGeneratorDriver.Create(
                generators: [CreateAotSourceGenerator()],
                additionalTexts: null,
                parseOptions: parseOptions,
                optionsProvider: optionsProvider);

            driver = driver.RunGeneratorsAndUpdateCompilation(
                compilation,
                out updatedCompilation,
                out _);

            runResult = driver.GetRunResult();

            var discovered = new HashSet<string>(
                activeNamespaces.Split(';', StringSplitOptions.RemoveEmptyEntries),
                StringComparer.Ordinal);
            bool addedNewNamespace = false;

            foreach (var generatedTree in runResult.GeneratedTrees)
            {
                var root = await generatedTree.GetRootAsync();
                foreach (var nsDecl in root.DescendantNodes().OfType<BaseNamespaceDeclarationSyntax>())
                {
                    string nsName = nsDecl.Name.ToString();
                    if (!string.Equals(nsName, "System.Runtime.CompilerServices", StringComparison.Ordinal) &&
                        discovered.Add(nsName))
                    {
                        addedNewNamespace = true;
                    }
                }
            }

            if (!addedNewNamespace)
                break;

            activeNamespaces = string.Join(";", discovered);
        }

        Assert.NotEmpty(runResult.GeneratedTrees);
        Assert.Contains(
            runResult.GeneratedTrees,
            static t => t.GetText().ToString().Contains("InterceptsLocation", StringComparison.Ordinal));

        var generatorErrors = runResult.Diagnostics
            .Where(static d => d.Severity == DiagnosticSeverity.Error)
            .ToArray();
        Assert.True(
            generatorErrors.Length == 0,
            string.Join(Environment.NewLine, generatorErrors.Select(static d => d.ToString())));

        if (assertZeroCompilerErrors)
        {
            var compilerErrors = updatedCompilation.GetDiagnostics()
                .Where(static d => d.Severity == DiagnosticSeverity.Error)
                .ToArray();
            Assert.True(
                compilerErrors.Length == 0,
                string.Join(Environment.NewLine, compilerErrors.Select(static d => d.ToString())));
        }

        var withAnalyzers = updatedCompilation.WithAnalyzers(CreateAllAnalyzers());
        var allAnalyzerDiags = await withAnalyzers.GetAnalyzerDiagnosticsAsync();
        var sqliaDiagnostics = allAnalyzerDiags
            .Where(static d => d.Id.StartsWith("SQLIA", StringComparison.Ordinal))
            .OrderBy(static d => d.Location.SourceSpan.Start)
            .ToImmutableArray();

        return new CoexistenceRunResult(updatedCompilation, runResult, sqliaDiagnostics);
    }

    [Fact]
    public async Task GeneratedAotInterceptors_ProduceZeroAnalyzerFalsePositives_AcrossAllRules()
    {
        var result = await RunGeneratorAndAnalyzersAsync("""
            public static readonly ISqlTemplate CachedById = CompileById();

            private static ISqlTemplate CompileById()
            {
                var db = SqlBuilder.PostgreSql();
                db.Entity<CoexistenceProduct>(out var p);
                return db.Template($"SELECT {p.Id}, {p.Name} FROM {p} WHERE {p.Id} = {Sql.Arg("Id")}");
            }

            public static void RunValidAotQueries(int id, bool flag, int[] ids)
            {
                var db = SqlBuilder.PostgreSql();
                db.Entity<CoexistenceProduct>(out var p);

                _ = db.Append($"SELECT {p.Id}, {p.Name}, {p.Price} FROM {p} WHERE {p.Id} = {id}").Build();

                db.Clear();
                var sku = db.Parameter("SKU-01", DbType.AnsiString, size: 32);
                var outStatus = db.ParameterOut<string>(size: 50);
                var inOutTotal = db.ParameterInOut(100.00m, precision: 18, scale: 2);
                _ = db.Append($"CALL process_order({sku}, {outStatus}, {inOutTotal})").Build();

                db.Clear();
                _ = db.Append($"SELECT {p.Id} FROM {p} WHERE {p.Id} IN ({ids})").Build();

                db.Clear();
                var branchOut = db.ParameterOut<int>();
                if (flag)
                    db.Append($"CALL fast_path({branchOut})");
                else
                    db.Append($"CALL slow_path({branchOut})");
                _ = db.Build();

                db.Clear();
                _ = db.Append(CachedById, new { Id = id }).Build();
            }
            """);

        Assert.True(
            result.AnalyzerDiagnostics.IsEmpty,
            string.Join(Environment.NewLine, result.AnalyzerDiagnostics.Select(static d => d.ToString())));
    }

    [Fact]
    public async Task GeneratedAotInterceptors_PreserveUserDiagnostics_AndEmitZeroDiagnosticsOnGeneratedTrees()
    {
        var result = await RunGeneratorAndAnalyzersAsync("""
            public static void RunMixedValidAndInvalidAotQueries(int id)
            {
                var db = SqlBuilder.PostgreSql();
                db.Entity<CoexistenceProduct>(out var p);
                _ = db.Append($"SELECT {p.Id} FROM {p} WHERE {p.Id} = {id}").Build();

                var reusedOut = db.ParameterOut<int>();
                _ = db.Append($"CALL step_one({reusedOut})").Build();
                _ = db.Append($"CALL step_two({reusedOut})").Build();

                _ = db.Append($"SELECT {p.ToString()} FROM {p}").Build();

                var mysql = SqlBuilder.MySql();
                mysql.Entity<CoexistenceProduct>(out var mp);
                _ = mysql.Append($"INSERT INTO {mp} ({mp.Name}) VALUES ({"A"}) RETURNING {mp.Id}").Build();
            }
            """);

        var generatedPaths = result.GeneratorResult.GeneratedTrees
            .Select(static t => t.FilePath)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            result.AnalyzerDiagnostics,
            d => d.Location.SourceTree is not null &&
                 generatedPaths.Contains(d.Location.SourceTree.FilePath));

        Assert.All(
            result.AnalyzerDiagnostics,
            static d => Assert.Equal(UserFilePath, d.Location.SourceTree?.FilePath));

        Assert.Equal(
            ["SQLIA08", "SQLIA04", "SQLIA05"],
            result.AnalyzerDiagnostics.Select(static d => d.Id));
    }
}
