using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace SqlInterpol.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class UnsupportedDialectFeatureAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "SQLIA05";

    private static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "SQL feature not supported by dialect",
        messageFormat: "'{0}' is not supported by the {1} dialect and will throw at runtime",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "The SQL feature used is not supported by the configured dialect. " +
                     "Use a dialect that supports this feature, or remove the feature usage.");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    private readonly struct ResolvedDialectInfo
    {
        public ResolvedDialectInfo(string displayName, ISet<string> supportedFeatures)
        {
            DisplayName = displayName;
            SupportedFeatures = supportedFeatures;
        }

        public string DisplayName { get; }
        public ISet<string> SupportedFeatures { get; }
    }

    private static readonly IReadOnlyDictionary<string, string> FeatureDisplayNames =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["ForUpdate"]  = "FOR UPDATE",
            ["ForShare"]   = "FOR SHARE",
            ["Returning"]  = "RETURNING",
            ["OnConflict"] = "ON CONFLICT",
        };

    private static readonly (string FeatureKey, Regex Pattern)[] TextFeaturePatterns =
    [
        ("ForUpdate",  new Regex(@"\bFOR\s+UPDATE\b", RegexOptions.IgnoreCase)),
        ("ForShare",   new Regex(@"\bFOR\s+SHARE\b",  RegexOptions.IgnoreCase)),
        ("Returning",  new Regex(@"\bRETURNING\b",     RegexOptions.IgnoreCase)),
        ("OnConflict", new Regex(@"\bON\s+CONFLICT\b", RegexOptions.IgnoreCase)),
    ];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCodeBlockStartAction<SyntaxKind>(AnalyzeCodeBlock);
    }

    private static void AnalyzeCodeBlock(CodeBlockStartAnalysisContext<SyntaxKind> blockContext)
    {
        var variableDialects = new Dictionary<string, ResolvedDialectInfo>(StringComparer.Ordinal);

        blockContext.RegisterSyntaxNodeAction(ctx =>
        {
            var local = (LocalDeclarationStatementSyntax)ctx.Node;
            foreach (var variable in local.Declaration.Variables)
            {
                if (variable.Initializer?.Value is { } initExpr &&
                    TryResolveDialectFromExpression(initExpr, ctx.SemanticModel) is { } resolved)
                {
                    variableDialects[variable.Identifier.Text] = resolved;
                }
            }
        }, SyntaxKind.LocalDeclarationStatement);

        blockContext.RegisterSyntaxNodeAction(ctx =>
        {
            var expr = (ExpressionStatementSyntax)ctx.Node;
            if (expr.Expression is not AssignmentExpressionSyntax assignment) return;
            if (assignment.Left is not IdentifierNameSyntax leftIdent) return;
            if (TryResolveDialectFromExpression(assignment.Right, ctx.SemanticModel) is { } resolved)
            {
                variableDialects[leftIdent.Identifier.Text] = resolved;
            }
        }, SyntaxKind.ExpressionStatement);

        blockContext.RegisterSyntaxNodeAction(ctx =>
        {
            var invoc = (InvocationExpressionSyntax)ctx.Node;
            if (invoc.Expression is not MemberAccessExpressionSyntax memberAccess) return;

            var methodName = memberAccess.Name.Identifier.Text;
            if (methodName != "Append" && methodName != "AppendLine") return;

            var symbolInfo = ctx.SemanticModel.GetSymbolInfo(invoc);
            if (symbolInfo.Symbol is not IMethodSymbol method) return;
            if (method.ContainingType.ToDisplayString() != "SqlInterpol.SqlBuilder") return;

            ResolvedDialectInfo? resolvedDialect = null;
            switch (memberAccess.Expression)
            {
                case IdentifierNameSyntax receiverIdent:
                    if (variableDialects.TryGetValue(receiverIdent.Identifier.Text, out var tracked))
                        resolvedDialect = tracked;
                    break;

                default:
                    resolvedDialect = TryResolveDialectFromExpression(memberAccess.Expression, ctx.SemanticModel);
                    break;
            }

            resolvedDialect ??= TryGetDialectFromLambdaContext(invoc, variableDialects, ctx.SemanticModel);
            if (resolvedDialect is not { } dialectInfo) return;

            var args = invoc.ArgumentList.Arguments;
            if (args.Count == 0) return;
            if (args[0].Expression is not InterpolatedStringExpressionSyntax interpolated) return;

            foreach (var content in interpolated.Contents)
            {
                if (content is InterpolatedStringTextSyntax textSyntax)
                {
                    var rawText = textSyntax.TextToken.ValueText;
                    var stripped = StripSqlStringLiterals(rawText);
                    foreach (var (textFeatureKey, pattern) in TextFeaturePatterns)
                    {
                        if (pattern.IsMatch(stripped) && !dialectInfo.SupportedFeatures.Contains(textFeatureKey))
                        {
                            ctx.ReportDiagnostic(Diagnostic.Create(
                                Rule,
                                textSyntax.GetLocation(),
                                FeatureDisplayNames[textFeatureKey],
                                dialectInfo.DisplayName));
                        }
                    }
                    continue;
                }

                if (content is not InterpolationSyntax hole) continue;

                var featureInfo = TryGetRequiredFeature(hole.Expression, ctx.SemanticModel);
                if (featureInfo == null) continue;

                var (holeFeatureKey, displayName) = featureInfo.Value;
                if (!dialectInfo.SupportedFeatures.Contains(holeFeatureKey))
                {
                    ctx.ReportDiagnostic(Diagnostic.Create(
                        Rule,
                        hole.GetLocation(),
                        displayName,
                        dialectInfo.DisplayName));
                }
            }
        }, SyntaxKind.InvocationExpression);
    }

    private static ResolvedDialectInfo? TryResolveDialectFromExpression(ExpressionSyntax expr, SemanticModel model)
    {
        if (expr is InvocationExpressionSyntax invoc &&
            model.GetSymbolInfo(invoc).Symbol is IMethodSymbol method &&
            method.ReturnType?.ToDisplayString() == "SqlInterpol.SqlBuilder")
        {
            if (method.TypeArguments.Length == 1)
            {
                var typeArg = method.TypeArguments[0];
                if (TryResolveFromDialectType(typeArg) is { } genericResolved)
                    return genericResolved;
            }

            if (TryFindDialectTypeByConvention(method.Name, method.ContainingAssembly, model.Compilation) is { } conventionType &&
                TryResolveFromDialectType(conventionType) is { } conventionResolved)
            {
                return conventionResolved;
            }
        }

        if (expr is ObjectCreationExpressionSyntax creation &&
            model.GetTypeInfo(creation).Type?.ToDisplayString() == "SqlInterpol.SqlBuilder" &&
            creation.ArgumentList is { Arguments.Count: > 0 })
        {
            var firstArgType = model.GetTypeInfo(creation.ArgumentList.Arguments[0].Expression).Type;
            if (firstArgType is not null && TryResolveFromDialectType(firstArgType) is { } ctorResolved)
                return ctorResolved;
        }

        return null;
    }

    private static ITypeSymbol? TryFindDialectTypeByConvention(
        string factoryMethodName,
        IAssemblySymbol definingAssembly,
        Compilation compilation)
    {
        string[] candidateTypeNames = [$"{factoryMethodName}Dialect", $"{factoryMethodName}SqlDialect"];

        foreach (var typeName in candidateTypeNames)
        {
            var builtIn = compilation.GetTypeByMetadataName($"SqlInterpol.Dialects.{typeName}");
            if (builtIn is not null) return builtIn;
        }

        return FindTypeInNamespace(definingAssembly.GlobalNamespace, candidateTypeNames);
    }

    private static INamedTypeSymbol? FindTypeInNamespace(INamespaceSymbol ns, string[] candidateNames)
    {
        foreach (var type in ns.GetTypeMembers())
        {
            for (int i = 0; i < candidateNames.Length; i++)
            {
                if (string.Equals(type.Name, candidateNames[i], StringComparison.Ordinal))
                    return type;
            }
        }

        foreach (var childNs in ns.GetNamespaceMembers())
        {
            var found = FindTypeInNamespace(childNs, candidateNames);
            if (found is not null) return found;
        }

        return null;
    }

    private static ResolvedDialectInfo? TryResolveFromDialectType(ITypeSymbol dialectType)
    {
        const string SqlDialectAttrName = "SqlInterpol.Dialects.SqlDialectAttribute";
        const string SqlFeatureEnumName = "SqlInterpol.Configuration.SqlFeature";

        var sqlFeatureEnum = dialectType.ContainingAssembly?.GetTypeByMetadataName(SqlFeatureEnumName);

        foreach (var attr in dialectType.GetAttributes())
        {
            if (attr.AttributeClass?.ToDisplayString() != SqlDialectAttrName)
                continue;

            foreach (var named in attr.NamedArguments)
            {
                if (named.Key != "SupportedFeatures" || named.Value.Kind != TypedConstantKind.Array)
                    continue;

                var featureSet = new HashSet<string>(StringComparer.Ordinal);
                foreach (var element in named.Value.Values)
                {
                    var enumType = element.Type as INamedTypeSymbol ?? sqlFeatureEnum;
                    if (enumType is not null && element.Value is not null)
                    {
                        var memberName = ResolveEnumMemberName(enumType, element.Value);
                        if (memberName is not null)
                            featureSet.Add(memberName);
                    }
                }

                return new ResolvedDialectInfo(ResolveDialectDisplayName(dialectType), featureSet);
            }
        }

        return null;
    }

    private static string? ResolveEnumMemberName(INamedTypeSymbol enumType, object constantValue)
    {
        foreach (var member in enumType.GetMembers())
        {
            if (member is IFieldSymbol { HasConstantValue: true } field &&
                Equals(field.ConstantValue, constantValue))
            {
                return field.Name;
            }
        }
        return null;
    }

    private static string ResolveDialectDisplayName(ITypeSymbol dialectType)
    {
        var typeName = dialectType.Name;
        string? withoutDialect = typeName.EndsWith("Dialect", StringComparison.Ordinal) && typeName.Length > 7
            ? typeName.Substring(0, typeName.Length - 7)
            : null;
        string? withoutSqlDialect = typeName.EndsWith("SqlDialect", StringComparison.Ordinal) && typeName.Length > 10
            ? typeName.Substring(0, typeName.Length - 10)
            : null;

        var kindStruct = dialectType.ContainingAssembly?.GetTypeByMetadataName("SqlInterpol.Dialects.SqlDialectKind");
        if (kindStruct is not null)
        {
            if (withoutDialect is not null && kindStruct.GetMembers(withoutDialect).Length > 0)
                return withoutDialect;
            if (withoutSqlDialect is not null && kindStruct.GetMembers(withoutSqlDialect).Length > 0)
                return withoutSqlDialect;
        }

        return withoutSqlDialect ?? withoutDialect ?? typeName;
    }

    private static (string FeatureKey, string DisplayName)? TryGetRequiredFeature(
        ExpressionSyntax expr, SemanticModel model)
    {
        var type = model.GetTypeInfo(expr).Type;
        if (type == null) return null;

        const string FeatureRequirementInterface = "SqlInterpol.ISqlFeatureRequirement";
        var implementsInterface = false;
        foreach (var iface in type.AllInterfaces)
        {
            if (iface.ToDisplayString() == FeatureRequirementInterface)
            {
                implementsInterface = true;
                break;
            }
        }
        if (!implementsInterface) return null;

        return type.Name switch
        {
            "SqlReturningFragment" => ("Returning", FeatureDisplayNames["Returning"]),
            "SqlLockFragment" => TryGetLockModeName(expr) switch
            {
                "Update" => ("ForUpdate", FeatureDisplayNames["ForUpdate"]),
                "Share"  => ("ForShare",  FeatureDisplayNames["ForShare"]),
                _ => null
            },
            _ => null
        };
    }

    private static string? TryGetLockModeName(ExpressionSyntax expr)
    {
        if (expr is ObjectCreationExpressionSyntax { ArgumentList: { } argList } && argList.Arguments.Count > 0)
            return ExtractMemberName(argList.Arguments[0].Expression);

        if (expr is ImplicitObjectCreationExpressionSyntax { ArgumentList: { } implicitArgList } && implicitArgList.Arguments.Count > 0)
            return ExtractMemberName(implicitArgList.Arguments[0].Expression);

        return null;
    }

    private static string? ExtractMemberName(ExpressionSyntax expr) =>
        expr is MemberAccessExpressionSyntax member ? member.Name.Identifier.Text : null;

    private static ResolvedDialectInfo? TryGetDialectFromLambdaContext(
        InvocationExpressionSyntax appendInvoc,
        Dictionary<string, ResolvedDialectInfo> variableDialects,
        SemanticModel model)
    {
        SyntaxNode? current = appendInvoc.Parent;
        while (current != null)
        {
            if (current is BaseMethodDeclarationSyntax or TypeDeclarationSyntax or AccessorDeclarationSyntax)
                return null;

            if (current is LambdaExpressionSyntax &&
                current.Parent is ArgumentSyntax
                {
                    Parent: ArgumentListSyntax
                    {
                        Parent: InvocationExpressionSyntax queryInvoc
                    }
                })
            {
                if (queryInvoc.Expression is not MemberAccessExpressionSyntax queryMember)
                    break;

                var receiverType = model.GetTypeInfo(queryMember.Expression).Type;
                if (receiverType?.ToDisplayString() != "SqlInterpol.SqlBuilder")
                    break;

                if (queryMember.Expression is IdentifierNameSyntax queryReceiverIdent &&
                    variableDialects.TryGetValue(queryReceiverIdent.Identifier.Text, out var tracked))
                {
                    return tracked;
                }

                return TryResolveDialectFromExpression(queryMember.Expression, model);
            }

            current = current.Parent;
        }
        return null;
    }

    private static string StripSqlStringLiterals(string text)
    {
        var sb = new StringBuilder(text.Length);
        int i = 0;
        while (i < text.Length)
        {
            if (text[i] == '\'')
            {
                sb.Append(' ');
                i++;
                while (i < text.Length)
                {
                    if (text[i] == '\'' && i + 1 < text.Length && text[i + 1] == '\'') { sb.Append("  "); i += 2; }
                    else if (text[i] == '\'') { sb.Append(' '); i++; break; }
                    else { sb.Append(' '); i++; }
                }
            }
            else
            {
                sb.Append(text[i++]);
            }
        }
        return sb.ToString();
    }
}
