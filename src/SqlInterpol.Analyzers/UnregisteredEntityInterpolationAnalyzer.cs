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
public sealed class UnregisteredEntityInterpolationAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "SQLIA09";

    private static readonly DiagnosticDescriptor Rule = new(
        id: DiagnosticId,
        title: "Unregistered entity or detached column reference in SQL interpolation",
        messageFormat: "'{0}' cannot be resolved to a registered entity column via [CallerArgumentExpression] and will silently parameterize a default CLR value. Use '{1}' instead.",
        category: "Correctness",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Entity proxies are resolved by matching the caller's variable name via [CallerArgumentExpression]. " +
                     "Detaching an entity property into a local variable (such as a switch expression) or interpolating a member of an entity parameter passed across a method boundary silently falls back to scalar parameterization. Use entity.Column(entity.Property) instead.");

    private static readonly string[] ValueTrailingKeywords =
    [
        "VALUES",
        "LIKE",
        "ILIKE",
        "OFFSET",
        "LIMIT",
        "SKIP",
        "FIRST",
        "TOP",
        "NEXT",
        "INTO"
    ];

    private static readonly string[] ColumnTrailingKeywords =
    [
        "SELECT",
        "DISTINCT",
        "WHERE",
        "AND",
        "OR",
        "ON",
        "BY",
        "HAVING",
        "SET",
        "RETURNING",
        "NOT",
        "AS"
    ];

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(compilationContext =>
        {
            var handlerType = compilationContext.Compilation.GetTypeByMetadataName("SqlInterpol.SqlQueryInterpolatedStringHandler");
            var sqlBuilderType = compilationContext.Compilation.GetTypeByMetadataName("SqlInterpol.SqlBuilder");
            if (handlerType is null || sqlBuilderType is null)
                return;

            compilationContext.RegisterSyntaxNodeAction(
                ctx => AnalyzeExecutableNode(ctx, handlerType, sqlBuilderType),
                SyntaxKind.MethodDeclaration,
                SyntaxKind.LocalFunctionStatement,
                SyntaxKind.ConstructorDeclaration,
                SyntaxKind.GetAccessorDeclaration,
                SyntaxKind.SetAccessorDeclaration,
                SyntaxKind.InitAccessorDeclaration);
        });
    }

    private static void AnalyzeExecutableNode(
        SyntaxNodeAnalysisContext context,
        INamedTypeSymbol handlerType,
        INamedTypeSymbol sqlBuilderType)
    {
        SyntaxNode? body = context.Node switch
        {
            BaseMethodDeclarationSyntax m => (SyntaxNode?)m.Body ?? m.ExpressionBody?.Expression,
            LocalFunctionStatementSyntax lf => (SyntaxNode?)lf.Body ?? lf.ExpressionBody?.Expression,
            AccessorDeclarationSyntax acc => (SyntaxNode?)acc.Body ?? acc.ExpressionBody?.Expression,
            _ => null
        };

        if (body is null)
            return;

        var ct = context.CancellationToken;
        var model = context.SemanticModel;

        var enclosingSymbol = model.GetDeclaredSymbol(context.Node, ct) as IMethodSymbol;
        bool isSqlQueryMethod = enclosingSymbol is not null && HasAttribute(enclosingSymbol, "SqlQueryAttribute");
        bool hasSqlBuilderParam = enclosingSymbol is not null &&
            enclosingSymbol.Parameters.Any(p => SymbolEqualityComparer.Default.Equals(p.Type, sqlBuilderType));

        // 1. Collect locally registered entity proxies (`db.Entity<T>(out var p)`) and their types.
        var registeredEntityLocals = new HashSet<ILocalSymbol>(SymbolEqualityComparer.Default);
        var registeredEntityTypes = new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default);
        var proxyUsedParameters = new HashSet<IParameterSymbol>(SymbolEqualityComparer.Default);

        foreach (var invocation in body.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            var invSymbol = model.GetSymbolInfo(invocation, ct).Symbol as IMethodSymbol;
            if (invSymbol is null)
                continue;

            string ns = invSymbol.ContainingNamespace?.ToDisplayString() ?? string.Empty;
            if (ns != "SqlInterpol" && !ns.StartsWith("SqlInterpol.", StringComparison.Ordinal))
                continue;

            if (invSymbol.Name is "Entity" or "Table" or "View" or "Cte")
            {
                foreach (var arg in invocation.ArgumentList.Arguments)
                {
                    if (!arg.RefKindKeyword.IsKind(SyntaxKind.OutKeyword))
                        continue;

                    ILocalSymbol? outLocal = null;
                    if (arg.Expression is DeclarationExpressionSyntax decl &&
                        decl.Designation is SingleVariableDesignationSyntax singleVar)
                    {
                        outLocal = model.GetDeclaredSymbol(singleVar, ct) as ILocalSymbol;
                    }
                    else
                    {
                        outLocal = model.GetSymbolInfo(arg.Expression, ct).Symbol as ILocalSymbol;
                    }

                    if (outLocal is not null)
                    {
                        registeredEntityLocals.Add(outLocal);
                        registeredEntityTypes.Add(outLocal.Type);
                    }
                }
            }
            else if (invSymbol.Name is "Column" or "OrderBy" or "OrderByDescending" &&
                     invocation.Expression is MemberAccessExpressionSyntax ma)
            {
                if (model.GetSymbolInfo(ma.Expression, ct).Symbol is IParameterSymbol paramSym)
                {
                    proxyUsedParameters.Add(paramSym);
                }
            }
        }

        // 2. Collect detached locals initialized or assigned from registered entity locals or their properties.
        var detachedLocals = new Dictionary<ILocalSymbol, string>(SymbolEqualityComparer.Default);

        if (registeredEntityLocals.Count > 0)
        {
            foreach (var declarator in body.DescendantNodes().OfType<VariableDeclaratorSyntax>())
            {
                if (declarator.Initializer is null)
                    continue;

                if (model.GetDeclaredSymbol(declarator, ct) is not ILocalSymbol localSym)
                    continue;

                if (IsSqlFrameworkSafeType(localSym.Type))
                    continue;

                if (TryFindDetachedProxyReference(declarator.Initializer.Value, registeredEntityLocals, model, ct, out string suggestion))
                {
                    detachedLocals[localSym] = suggestion;
                }
            }

            foreach (var assignment in body.DescendantNodes().OfType<AssignmentExpressionSyntax>())
            {
                if (!assignment.IsKind(SyntaxKind.SimpleAssignmentExpression))
                    continue;

                if (model.GetSymbolInfo(assignment.Left, ct).Symbol is not ILocalSymbol localSym)
                    continue;

                if (IsSqlFrameworkSafeType(localSym.Type))
                    continue;

                if (TryFindDetachedProxyReference(assignment.Right, registeredEntityLocals, model, ct, out string suggestion))
                {
                    detachedLocals[localSym] = suggestion;
                }
            }
        }

        // 3. Scan every SQL interpolated string hole inside this executable body.
        foreach (var interpolated in body.DescendantNodes().OfType<InterpolatedStringExpressionSyntax>())
        {
            if (!IsSqlInterpolatedString(interpolated, handlerType, model, ct))
                continue;

            for (int i = 0; i < interpolated.Contents.Count; i++)
            {
                if (interpolated.Contents[i] is not InterpolationSyntax hole)
                    continue;

                var expr = UnwrapExpression(hole.Expression);

                // Pattern A: Detached local variable (alias copy or extracted property such as switch-expression sortRef)
                if (expr is IdentifierNameSyntax idSyntax &&
                    model.GetSymbolInfo(idSyntax, ct).Symbol is ILocalSymbol idLocal &&
                    detachedLocals.TryGetValue(idLocal, out string? localSuggestion))
                {
                    context.ReportDiagnostic(Diagnostic.Create(
                        Rule,
                        hole.Expression.GetLocation(),
                        expr.ToString(),
                        localSuggestion));
                    continue;
                }

                if (expr is MemberAccessExpressionSyntax detachedMa &&
                    model.GetSymbolInfo(detachedMa.Expression, ct).Symbol is ILocalSymbol aliasLocal &&
                    detachedLocals.TryGetValue(aliasLocal, out string? aliasSuggestion))
                {
                    context.ReportDiagnostic(Diagnostic.Create(
                        Rule,
                        hole.Expression.GetLocation(),
                        expr.ToString(),
                        aliasSuggestion));
                    continue;
                }

                // Pattern B: Direct member access on an unregistered entity parameter passed across a method boundary
                if (expr is MemberAccessExpressionSyntax paramMa &&
                    model.GetSymbolInfo(paramMa.Expression, ct).Symbol is IParameterSymbol paramSym)
                {
                    if (IsSqlFrameworkSafeType(paramSym.Type) ||
                        paramSym.Type.SpecialType == SpecialType.System_String ||
                        paramSym.Type.SpecialType == SpecialType.System_Object ||
                        paramSym.Type.TypeKind != TypeKind.Class)
                    {
                        continue;
                    }

                    bool isProxyParam = proxyUsedParameters.Contains(paramSym);
                    bool hasEntityAttr = HasAttribute(paramSym.Type, "SqlTableAttribute") ||
                                         HasAttribute(paramSym.Type, "SqlViewAttribute");
                    bool typeRegisteredLocally = registeredEntityTypes.Contains(paramSym.Type);

                    bool shouldFlag = false;
                    if (isProxyParam)
                    {
                        shouldFlag = true;
                    }
                    else if (isSqlQueryMethod && hasEntityAttr)
                    {
                        shouldFlag = true;
                    }
                    else if (hasSqlBuilderParam && hasEntityAttr && !typeRegisteredLocally &&
                             IsColumnSqlPosition(interpolated, i))
                    {
                        shouldFlag = true;
                    }

                    if (shouldFlag)
                    {
                        string propName = paramMa.Name.Identifier.Text;
                        string suggestion = $"{paramSym.Name}.Column({paramSym.Name}.{propName})";
                        context.ReportDiagnostic(Diagnostic.Create(
                            Rule,
                            hole.Expression.GetLocation(),
                            expr.ToString(),
                            suggestion));
                    }
                }
            }
        }
    }

    private static bool TryFindDetachedProxyReference(
        ExpressionSyntax expr,
        HashSet<ILocalSymbol> registeredLocals,
        SemanticModel model,
        System.Threading.CancellationToken ct,
        out string suggestion)
    {
        expr = UnwrapExpression(expr);

        switch (expr)
        {
            case IdentifierNameSyntax id:
                if (model.GetSymbolInfo(id, ct).Symbol is ILocalSymbol local &&
                    registeredLocals.Contains(local))
                {
                    suggestion = $"{local.Name}.Column(...)";
                    return true;
                }
                break;

            case MemberAccessExpressionSyntax ma:
                if (model.GetSymbolInfo(ma.Expression, ct).Symbol is ILocalSymbol targetLocal &&
                    registeredLocals.Contains(targetLocal))
                {
                    suggestion = $"{targetLocal.Name}.Column({targetLocal.Name}.{ma.Name.Identifier.Text})";
                    return true;
                }
                break;

            case CastExpressionSyntax cast:
                return TryFindDetachedProxyReference(cast.Expression, registeredLocals, model, ct, out suggestion);

            case ConditionalExpressionSyntax cond:
                return TryFindDetachedProxyReference(cond.WhenTrue, registeredLocals, model, ct, out suggestion) ||
                       TryFindDetachedProxyReference(cond.WhenFalse, registeredLocals, model, ct, out suggestion);

            case SwitchExpressionSyntax sw:
                foreach (var arm in sw.Arms)
                {
                    if (TryFindDetachedProxyReference(arm.Expression, registeredLocals, model, ct, out suggestion))
                        return true;
                }
                break;
        }

        suggestion = string.Empty;
        return false;
    }

    private static bool IsSqlInterpolatedString(
        InterpolatedStringExpressionSyntax interpolated,
        INamedTypeSymbol handlerType,
        SemanticModel model,
        System.Threading.CancellationToken ct)
    {
        var typeInfo = model.GetTypeInfo(interpolated, ct);
        if (SymbolEqualityComparer.Default.Equals(typeInfo.ConvertedType, handlerType) ||
            SymbolEqualityComparer.Default.Equals(typeInfo.Type, handlerType))
        {
            return true;
        }

        if (interpolated.Parent is ArgumentSyntax parentArg &&
            parentArg.Parent is ArgumentListSyntax parentArgList &&
            parentArgList.Parent is InvocationExpressionSyntax parentInv &&
            model.GetSymbolInfo(parentInv, ct).Symbol is IMethodSymbol targetMethod)
        {
            foreach (var p in targetMethod.Parameters)
            {
                if (SymbolEqualityComparer.Default.Equals(p.Type, handlerType))
                    return true;
            }
        }

        return false;
    }

    private static bool IsColumnSqlPosition(InterpolatedStringExpressionSyntax interpolated, int holeIndex)
    {
        string prevText = string.Empty;
        if (holeIndex > 0 && interpolated.Contents[holeIndex - 1] is InterpolatedStringTextSyntax prevToken)
            prevText = prevToken.TextToken.ValueText;

        string nextText = string.Empty;
        if (holeIndex + 1 < interpolated.Contents.Count &&
            interpolated.Contents[holeIndex + 1] is InterpolatedStringTextSyntax nextToken)
        {
            nextText = nextToken.TextToken.ValueText;
        }

        string trimmedPrev = prevText.TrimEnd();
        string trimmedNext = nextText.TrimStart();

        // Explicit RHS value operators immediately before the hole -> value position, never a column.
        if (trimmedPrev.Length > 0)
        {
            char lastChar = trimmedPrev[trimmedPrev.Length - 1];
            if (lastChar is '=' or '<' or '>' or '!' or '+' or '-' or '*' or '/')
                return false;

            if (lastChar == '(')
            {
                string beforeParen = trimmedPrev.Substring(0, trimmedPrev.Length - 1).TrimEnd();
                string beforeWord = ExtractLastWord(beforeParen);
                if (string.Equals(beforeWord, "VALUES", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(beforeWord, "IN", StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            string lastWord = ExtractLastWord(trimmedPrev);
            if (lastWord.Length > 0)
            {
                for (int k = 0; k < ValueTrailingKeywords.Length; k++)
                {
                    if (string.Equals(lastWord, ValueTrailingKeywords[k], StringComparison.OrdinalIgnoreCase))
                        return false;
                }

                for (int k = 0; k < ColumnTrailingKeywords.Length; k++)
                {
                    if (string.Equals(lastWord, ColumnTrailingKeywords[k], StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }
        }

        // Check if immediately followed by a comparison / SQL clause operator on the LHS of a predicate.
        if (trimmedNext.Length > 0)
        {
            if (trimmedNext.StartsWith("=", StringComparison.Ordinal) ||
                trimmedNext.StartsWith("!=", StringComparison.Ordinal) ||
                trimmedNext.StartsWith("<>", StringComparison.Ordinal) ||
                trimmedNext.StartsWith("<", StringComparison.Ordinal) ||
                trimmedNext.StartsWith(">", StringComparison.Ordinal))
            {
                return true;
            }

            string firstNextWord = ExtractFirstWord(trimmedNext);
            if (string.Equals(firstNextWord, "IN", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(firstNextWord, "IS", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(firstNextWord, "LIKE", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(firstNextWord, "ILIKE", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(firstNextWord, "BETWEEN", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(firstNextWord, "ASC", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(firstNextWord, "DESC", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static string ExtractLastWord(string text)
    {
        if (text.Length == 0) return string.Empty;
        int end = text.Length - 1;
        while (end >= 0 && !char.IsLetterOrDigit(text[end]) && text[end] != '_')
            end--;
        if (end < 0) return string.Empty;
        int start = end;
        while (start > 0 && (char.IsLetterOrDigit(text[start - 1]) || text[start - 1] == '_'))
            start--;
        return text.Substring(start, end - start + 1);
    }

    private static string ExtractFirstWord(string text)
    {
        if (text.Length == 0) return string.Empty;
        int start = 0;
        while (start < text.Length && !char.IsLetter(text[start]))
            start++;
        if (start >= text.Length) return string.Empty;
        int end = start;
        while (end < text.Length && (char.IsLetterOrDigit(text[end]) || text[end] == '_'))
            end++;
        return text.Substring(start, end - start);
    }

    private static ExpressionSyntax UnwrapExpression(ExpressionSyntax expr)
    {
        while (true)
        {
            if (expr is ParenthesizedExpressionSyntax paren)
            {
                expr = paren.Expression;
                continue;
            }
            if (expr is PostfixUnaryExpressionSyntax postfix && postfix.IsKind(SyntaxKind.SuppressNullableWarningExpression))
            {
                expr = postfix.Operand;
                continue;
            }
            return expr;
        }
    }

    private static bool IsSqlFrameworkSafeType(ITypeSymbol? type)
    {
        if (type is null) return false;
        if (IsKnownSafeTypeName(type)) return true;
        foreach (var iface in type.AllInterfaces)
        {
            if (IsKnownSafeTypeName(iface))
                return true;
        }
        return false;
    }

    private static bool IsKnownSafeTypeName(ITypeSymbol type) =>
        type.Name is "ISqlFragment" or "ISqlEntityBase" or "ISqlQuery" or "ISqlTemplate"
            or "SqlBuilder" or "SqlRenderModifier" or "SqlQueryInputParameter" or "SqlQueryOutputParameter";

    private static bool HasAttribute(ISymbol symbol, string attributeName)
    {
        foreach (var attr in symbol.GetAttributes())
        {
            if (attr.AttributeClass?.Name == attributeName)
                return true;
        }
        return false;
    }
}
