using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace SqlInterpol.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class StringColumnMismatchAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        id: "SQLIA03",
        title: "Unknown column name on entity",
        messageFormat: "Column name '{0}' does not exist on entity '{1}'. This will produce invalid SQL.",
        category: "Correctness",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
    }

    private void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;
        if (invocation.Expression is not MemberAccessExpressionSyntax memberAccess) return;

        var methodName = memberAccess.Name.Identifier.Text;
        if (methodName != "Column" && methodName != "OrderBy" && methodName != "OrderByDescending") return;

        if (invocation.ArgumentList.Arguments.Count == 0) return;
        var argExpr = invocation.ArgumentList.Arguments[0].Expression;
        if (!argExpr.IsKind(SyntaxKind.StringLiteralExpression)) return;

        var symbolInfo = context.SemanticModel.GetSymbolInfo(invocation, context.CancellationToken);
        if (symbolInfo.Symbol is not IMethodSymbol methodSymbol) return;

        var ns = methodSymbol.ContainingNamespace?.ToDisplayString() ?? string.Empty;
        if (ns != "SqlInterpol" && !ns.StartsWith("SqlInterpol.", StringComparison.Ordinal))
            return;

        var receiverType = context.SemanticModel.GetTypeInfo(memberAccess.Expression, context.CancellationToken).Type;
        if (receiverType == null) return;

        ITypeSymbol? modelType = null;
        if (receiverType is INamedTypeSymbol { Name: "ISqlEntityBase", TypeArguments.Length: 1 } directIface)
        {
            modelType = directIface.TypeArguments[0];
        }
        else
        {
            foreach (var iface in receiverType.AllInterfaces)
            {
                if (iface.Name == "ISqlEntityBase" && iface.TypeArguments.Length == 1)
                {
                    modelType = iface.TypeArguments[0];
                    break;
                }
            }
        }

        if (modelType == null && (methodSymbol.IsExtensionMethod || methodSymbol.ReducedFrom != null))
        {
            modelType = receiverType;
        }

        if (modelType == null || modelType.TypeKind == TypeKind.TypeParameter) return;

        var validColumnNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var member in modelType.GetMembers())
        {
            if (member is not IPropertySymbol prop) continue;
            if (prop.DeclaredAccessibility != Accessibility.Public || prop.IsStatic) continue;
            if (HasAttribute(prop, "SqlIgnoreAttribute")) continue;

            validColumnNames.Add(prop.Name);
            foreach (var attr in prop.GetAttributes())
            {
                if (attr.AttributeClass?.Name == "SqlColumnAttribute" &&
                    attr.ConstructorArguments.Length >= 1 &&
                    attr.ConstructorArguments[0].Value is string attrName)
                {
                    validColumnNames.Add(attrName);
                    break;
                }
            }
        }

        var requestedName = (string)((LiteralExpressionSyntax)argExpr).Token.Value!;
        if (!validColumnNames.Contains(requestedName))
        {
            context.ReportDiagnostic(Diagnostic.Create(Rule, argExpr.GetLocation(), requestedName, modelType.Name));
        }
    }

    private static bool HasAttribute(ISymbol symbol, string attributeName) =>
        symbol.GetAttributes().Any(a => a.AttributeClass?.Name == attributeName);
}
