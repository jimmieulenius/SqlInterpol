using System;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace SqlInterpol.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class UnintentionalSystemMethodAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        id: "SQLIA04",
        title: "Unintentional System Method Call inside SQL Interpolation",
        messageFormat: "Do not call '{0}()' on a SQL framework object inside a query string. Pass the object directly (e.g., {{{1}}}) so the engine can process its metadata.",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeMethodInvocation, SyntaxKind.InvocationExpression);
    }

    private static void AnalyzeMethodInvocation(SyntaxNodeAnalysisContext context)
    {
        var invocationExpr = (InvocationExpressionSyntax)context.Node;
        if (invocationExpr.Expression is not MemberAccessExpressionSyntax memberAccess) return;

        var methodName = memberAccess.Name.Identifier.Text;
        if (methodName is not ("ToString" or "GetType" or "GetHashCode" or "Equals"))
            return;

        var interpolation = invocationExpr.Ancestors().OfType<InterpolationSyntax>().FirstOrDefault();
        if (interpolation?.Parent is not InterpolatedStringExpressionSyntax interpolatedString)
            return;

        var interpTypeInfo = context.SemanticModel.GetTypeInfo(interpolatedString, context.CancellationToken);
        var handlerType = interpTypeInfo.ConvertedType ?? interpTypeInfo.Type;
        bool isSqlHandler = handlerType?.ToDisplayString() == "SqlInterpol.SqlQueryInterpolatedStringHandler";

        if (!isSqlHandler &&
            interpolatedString.Parent is ArgumentSyntax parentArg &&
            parentArg.Parent is ArgumentListSyntax parentArgList &&
            parentArgList.Parent is InvocationExpressionSyntax parentInv &&
            context.SemanticModel.GetSymbolInfo(parentInv, context.CancellationToken).Symbol is IMethodSymbol targetMethod)
        {
            isSqlHandler = targetMethod.Parameters.Any(
                static p => p.Type.ToDisplayString() == "SqlInterpol.SqlQueryInterpolatedStringHandler");
        }

        if (!isSqlHandler)
            return;

        var receiverType = context.SemanticModel.GetTypeInfo(memberAccess.Expression, context.CancellationToken).Type;
        bool isFrameworkTarget = IsSqlFrameworkType(receiverType) ||
            IsRegisteredEntityOutVariable(memberAccess.Expression, context.SemanticModel, context.CancellationToken);

        if (isFrameworkTarget)
        {
            var variableName = memberAccess.Expression.ToString();
            context.ReportDiagnostic(Diagnostic.Create(Rule, invocationExpr.GetLocation(), methodName, variableName));
        }
    }

    private static bool IsSqlFrameworkType(ITypeSymbol? type)
    {
        if (type == null) return false;
        if (IsKnownFrameworkTypeName(type)) return true;
        return type.AllInterfaces.Any(IsKnownFrameworkTypeName);
    }

    private static bool IsKnownFrameworkTypeName(ITypeSymbol type) =>
        type.Name is "ISqlFragment" or "ISqlEntityBase" or "ISqlQuery" or "SqlQueryInputParameter" or "SqlQueryOutputParameter";

    private static bool IsRegisteredEntityOutVariable(ExpressionSyntax expr, SemanticModel model, System.Threading.CancellationToken ct)
    {
        if (model.GetSymbolInfo(expr, ct).Symbol is not ILocalSymbol local)
            return false;

        foreach (var syntaxRef in local.DeclaringSyntaxReferences)
        {
            var syntax = syntaxRef.GetSyntax(ct);
            var arg = syntax.AncestorsAndSelf().OfType<ArgumentSyntax>().FirstOrDefault();
            if (arg == null || !arg.RefKindKeyword.IsKind(SyntaxKind.OutKeyword))
                continue;

            if (arg.Parent?.Parent is InvocationExpressionSyntax inv &&
                model.GetSymbolInfo(inv, ct).Symbol is IMethodSymbol m &&
                m.Name == "Entity" &&
                m.ContainingNamespace?.ToDisplayString() == "SqlInterpol")
            {
                return true;
            }
        }

        return false;
    }
}
