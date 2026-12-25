using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace SqlInterpol.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class OutputParameterReuseAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "SQLIA08";

    private static readonly DiagnosticDescriptor Rule = new(
        id: DiagnosticId,
        title: "Invalid reuse of output parameter handle",
        messageFormat: "Output parameter '{0}' cannot be bound to multiple query holes or captured in a reusable template; create a fresh handle via db.ParameterOut<T>() or db.ParameterInOut<T>() for each execution",
        category: "Correctness",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "SqlQueryOutputParameter<T> instances bind mutable output state for a single query hole. " +
                     "Reusing the same handle across multiple holes, queries, loop iterations, or templates causes parameter collisions.");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    private readonly struct SymbolVersion : IEquatable<SymbolVersion>
    {
        public SymbolVersion(ISymbol symbol, int version)
        {
            Symbol = symbol;
            Version = version;
        }

        public ISymbol Symbol { get; }
        public int Version { get; }

        public bool Equals(SymbolVersion other) =>
            Version == other.Version &&
            SymbolEqualityComparer.Default.Equals(Symbol, other.Symbol);

        public override bool Equals(object? obj) =>
            obj is SymbolVersion other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                return (SymbolEqualityComparer.Default.GetHashCode(Symbol) * 397) ^ Version;
            }
        }
    }

    private sealed class FlowState
    {
        public Dictionary<ISymbol, int> CurrentVersions { get; }
        public HashSet<SymbolVersion> UsedVersions { get; }

        public FlowState()
        {
            CurrentVersions = new Dictionary<ISymbol, int>(SymbolEqualityComparer.Default);
            UsedVersions = new HashSet<SymbolVersion>();
        }

        private FlowState(Dictionary<ISymbol, int> currentVersions, HashSet<SymbolVersion> usedVersions)
        {
            CurrentVersions = currentVersions;
            UsedVersions = usedVersions;
        }

        public FlowState Clone() =>
            new(
                new Dictionary<ISymbol, int>(CurrentVersions, SymbolEqualityComparer.Default),
                new HashSet<SymbolVersion>(UsedVersions));

        public int GetOrInitVersion(ISymbol symbol)
        {
            if (!CurrentVersions.TryGetValue(symbol, out int version))
            {
                version = 1;
                CurrentVersions[symbol] = 1;
            }
            return version;
        }

        public int AdvanceVersion(ISymbol symbol)
        {
            if (!CurrentVersions.TryGetValue(symbol, out int version))
            {
                CurrentVersions[symbol] = 1;
                return 1;
            }
            int next = version + 1;
            CurrentVersions[symbol] = next;
            return next;
        }

        public static FlowState MergeBranches(IReadOnlyList<FlowState> branches, FlowState fallback)
        {
            if (branches.Count == 0)
                return fallback.Clone();

            if (branches.Count == 1)
                return branches[0].Clone();

            var merged = new FlowState();
            var allSymbols = new HashSet<ISymbol>(SymbolEqualityComparer.Default);

            for (int i = 0; i < branches.Count; i++)
            {
                foreach (var used in branches[i].UsedVersions)
                    merged.UsedVersions.Add(used);

                foreach (var sym in branches[i].CurrentVersions.Keys)
                    allSymbols.Add(sym);
            }

            foreach (var sym in allSymbols)
            {
                int chosenVersion = 1;
                bool anyExitUsed = false;

                for (int i = 0; i < branches.Count; i++)
                {
                    if (branches[i].CurrentVersions.TryGetValue(sym, out int branchVer))
                    {
                        if (branches[i].UsedVersions.Contains(new SymbolVersion(sym, branchVer)))
                        {
                            chosenVersion = branchVer;
                            anyExitUsed = true;
                            break;
                        }
                        if (branchVer > chosenVersion)
                            chosenVersion = branchVer;
                    }
                }

                if (!anyExitUsed)
                {
                    while (merged.UsedVersions.Contains(new SymbolVersion(sym, chosenVersion)))
                        chosenVersion++;
                }

                merged.CurrentVersions[sym] = chosenVersion;
            }

            return merged;
        }
    }

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(compilationContext =>
        {
            var outputParamType = compilationContext.Compilation.GetTypeByMetadataName("SqlInterpol.SqlQueryOutputParameter`1");
            var handlerType = compilationContext.Compilation.GetTypeByMetadataName("SqlInterpol.SqlQueryInterpolatedStringHandler");
            var sqlBuilderType = compilationContext.Compilation.GetTypeByMetadataName("SqlInterpol.SqlBuilder");

            if (outputParamType is null || handlerType is null)
                return;

            compilationContext.RegisterSyntaxNodeAction(
                ctx => AnalyzeRootNode(ctx, outputParamType, handlerType, sqlBuilderType),
                SyntaxKind.MethodDeclaration,
                SyntaxKind.ConstructorDeclaration,
                SyntaxKind.GetAccessorDeclaration,
                SyntaxKind.SetAccessorDeclaration,
                SyntaxKind.InitAccessorDeclaration,
                SyntaxKind.AddAccessorDeclaration,
                SyntaxKind.RemoveAccessorDeclaration,
                SyntaxKind.OperatorDeclaration,
                SyntaxKind.ConversionOperatorDeclaration,
                SyntaxKind.CompilationUnit);
        });
    }

    private static void AnalyzeRootNode(
        SyntaxNodeAnalysisContext context,
        INamedTypeSymbol outputParamType,
        INamedTypeSymbol handlerType,
        INamedTypeSymbol? sqlBuilderType)
    {
        var walker = new FlowWalker(context, outputParamType, handlerType, sqlBuilderType);
        var state = new FlowState();

        if (context.Node is CompilationUnitSyntax unit)
        {
            foreach (var member in unit.Members)
            {
                if (member is GlobalStatementSyntax globalStmt)
                    walker.VisitNode(globalStmt.Statement, ref state);
            }
            return;
        }

        switch (context.Node)
        {
            case BaseMethodDeclarationSyntax methodDecl:
                if (methodDecl.Body is not null) walker.VisitNode(methodDecl.Body, ref state);
                else if (methodDecl.ExpressionBody is not null) walker.VisitNode(methodDecl.ExpressionBody.Expression, ref state);
                break;

            case AccessorDeclarationSyntax accessorDecl:
                if (accessorDecl.Body is not null) walker.VisitNode(accessorDecl.Body, ref state);
                else if (accessorDecl.ExpressionBody is not null) walker.VisitNode(accessorDecl.ExpressionBody.Expression, ref state);
                break;
        }
    }

    private sealed class FlowWalker
    {
        private readonly SyntaxNodeAnalysisContext _ctx;
        private readonly INamedTypeSymbol _outputParamType;
        private readonly INamedTypeSymbol _handlerType;
        private readonly INamedTypeSymbol? _sqlBuilderType;
        private readonly Stack<HashSet<SymbolVersion>> _loopEntryVersions = new();

        public FlowWalker(
            SyntaxNodeAnalysisContext ctx,
            INamedTypeSymbol outputParamType,
            INamedTypeSymbol handlerType,
            INamedTypeSymbol? sqlBuilderType)
        {
            _ctx = ctx;
            _outputParamType = outputParamType;
            _handlerType = handlerType;
            _sqlBuilderType = sqlBuilderType;
        }

        public void VisitNode(SyntaxNode? node, ref FlowState state)
        {
            if (node is null) return;
            _ctx.CancellationToken.ThrowIfCancellationRequested();

            switch (node)
            {
                case BlockSyntax block:
                    foreach (var stmt in block.Statements)
                    {
                        VisitNode(stmt, ref state);
                        if (StatementTerminatesScope(stmt))
                            break;
                    }
                    return;

                case IfStatementSyntax ifStmt:
                    VisitNode(ifStmt.Condition, ref state);
                    var thenState = state.Clone();
                    VisitNode(ifStmt.Statement, ref thenState);
                    bool thenTerminates = StatementTerminatesScope(ifStmt.Statement);

                    var elseState = state.Clone();
                    bool elseTerminates = false;
                    if (ifStmt.Else is not null)
                    {
                        VisitNode(ifStmt.Else.Statement, ref elseState);
                        elseTerminates = StatementTerminatesScope(ifStmt.Else.Statement);
                    }

                    var surviving = new List<FlowState>(2);
                    if (!thenTerminates) surviving.Add(thenState);
                    if (!elseTerminates) surviving.Add(elseState);
                    state = FlowState.MergeBranches(surviving, state);
                    return;

                case SwitchStatementSyntax switchStmt:
                    VisitNode(switchStmt.Expression, ref state);
                    var preSwitch = state.Clone();
                    var survivingSections = new List<FlowState>(switchStmt.Sections.Count + 1);
                    bool hasDefault = false;

                    foreach (var section in switchStmt.Sections)
                    {
                        foreach (var label in section.Labels)
                        {
                            if (label is DefaultSwitchLabelSyntax) hasDefault = true;
                        }

                        var secState = preSwitch.Clone();
                        bool secReturnsOrThrows = false;
                        foreach (var stmt in section.Statements)
                        {
                            VisitNode(stmt, ref secState);
                            if (StatementExitsFunctionOrLoop(stmt))
                            {
                                secReturnsOrThrows = true;
                                break;
                            }
                            if (stmt is BreakStatementSyntax)
                                break;
                        }

                        if (!secReturnsOrThrows)
                            survivingSections.Add(secState);
                    }

                    if (!hasDefault)
                        survivingSections.Add(preSwitch);

                    state = FlowState.MergeBranches(survivingSections, preSwitch);
                    return;

                case ConditionalExpressionSyntax condExpr:
                    VisitNode(condExpr.Condition, ref state);
                    var trueBranch = state.Clone();
                    VisitNode(condExpr.WhenTrue, ref trueBranch);
                    var falseBranch = state.Clone();
                    VisitNode(condExpr.WhenFalse, ref falseBranch);

                    var condSurviving = new List<FlowState>(2);
                    if (condExpr.WhenTrue is not ThrowExpressionSyntax) condSurviving.Add(trueBranch);
                    if (condExpr.WhenFalse is not ThrowExpressionSyntax) condSurviving.Add(falseBranch);
                    state = FlowState.MergeBranches(condSurviving, state);
                    return;

                case SwitchExpressionSyntax switchExpr:
                    VisitNode(switchExpr.GoverningExpression, ref state);
                    var preSwitchExpr = state.Clone();
                    var armStates = new List<FlowState>(switchExpr.Arms.Count);

                    foreach (var arm in switchExpr.Arms)
                    {
                        var armState = preSwitchExpr.Clone();
                        if (arm.WhenClause is not null)
                            VisitNode(arm.WhenClause.Condition, ref armState);
                        VisitNode(arm.Expression, ref armState);

                        if (arm.Expression is not ThrowExpressionSyntax)
                            armStates.Add(armState);
                    }

                    state = FlowState.MergeBranches(armStates, preSwitchExpr);
                    return;

                case ForStatementSyntax forStmt:
                    if (forStmt.Declaration is not null)
                        VisitNode(forStmt.Declaration, ref state);
                    foreach (var init in forStmt.Initializers)
                        VisitNode(init, ref state);

                    PushLoopSnapshot(state);
                    try
                    {
                        VisitNode(forStmt.Condition, ref state);
                        VisitNode(forStmt.Statement, ref state);
                        foreach (var inc in forStmt.Incrementors)
                            VisitNode(inc, ref state);
                    }
                    finally
                    {
                        _loopEntryVersions.Pop();
                    }
                    return;

                case CommonForEachStatementSyntax forEachStmt:
                    VisitNode(forEachStmt.Expression, ref state);
                    PushLoopSnapshot(state);
                    try
                    {
                        VisitNode(forEachStmt.Statement, ref state);
                    }
                    finally
                    {
                        _loopEntryVersions.Pop();
                    }
                    return;

                case WhileStatementSyntax whileStmt:
                    PushLoopSnapshot(state);
                    try
                    {
                        VisitNode(whileStmt.Condition, ref state);
                        VisitNode(whileStmt.Statement, ref state);
                    }
                    finally
                    {
                        _loopEntryVersions.Pop();
                    }
                    return;

                case DoStatementSyntax doStmt:
                    PushLoopSnapshot(state);
                    try
                    {
                        VisitNode(doStmt.Statement, ref state);
                        VisitNode(doStmt.Condition, ref state);
                    }
                    finally
                    {
                        _loopEntryVersions.Pop();
                    }
                    return;

                case VariableDeclaratorSyntax declarator:
                    if (declarator.Initializer is not null)
                        VisitNode(declarator.Initializer.Value, ref state);

                    var declaredSymbol = _ctx.SemanticModel.GetDeclaredSymbol(declarator, _ctx.CancellationToken);
                    if (declaredSymbol is ILocalSymbol localSym && IsOutputParameterType(localSym.Type))
                        state.AdvanceVersion(localSym);
                    return;

                case AssignmentExpressionSyntax assignment when assignment.IsKind(SyntaxKind.SimpleAssignmentExpression):
                    VisitNode(assignment.Right, ref state);
                    VisitNode(assignment.Left, ref state);

                    if (TryGetTrackedSymbol(assignment.Left, out var assignedSym))
                        state.AdvanceVersion(assignedSym);
                    return;

                case AnonymousFunctionExpressionSyntax anonFunc:
                    bool isRepeatedCallback = IsMultiInvocationLambdaContext(anonFunc);
                    if (isRepeatedCallback) PushLoopSnapshot(state);
                    try
                    {
                        VisitNode(anonFunc.Body, ref state);
                    }
                    finally
                    {
                        if (isRepeatedCallback) _loopEntryVersions.Pop();
                    }
                    return;

                case LocalFunctionStatementSyntax localFunc:
                    var localFuncState = state.Clone();
                    if (localFunc.Body is not null) VisitNode(localFunc.Body, ref localFuncState);
                    else if (localFunc.ExpressionBody is not null) VisitNode(localFunc.ExpressionBody.Expression, ref localFuncState);
                    return;

                case InterpolatedStringExpressionSyntax interpolated:
                    AnalyzeInterpolatedString(interpolated, ref state);
                    return;
            }

            foreach (var child in node.ChildNodes())
            {
                VisitNode(child, ref state);
            }
        }

        private void AnalyzeInterpolatedString(InterpolatedStringExpressionSyntax interpolated, ref FlowState state)
        {
            var typeInfo = _ctx.SemanticModel.GetTypeInfo(interpolated, _ctx.CancellationToken);
            bool isSqlHandler =
                SymbolEqualityComparer.Default.Equals(typeInfo.ConvertedType, _handlerType) ||
                SymbolEqualityComparer.Default.Equals(typeInfo.Type, _handlerType);

            if (!isSqlHandler &&
                interpolated.Parent is ArgumentSyntax parentArg &&
                parentArg.Parent is ArgumentListSyntax parentArgList &&
                parentArgList.Parent is InvocationExpressionSyntax parentInv &&
                _ctx.SemanticModel.GetSymbolInfo(parentInv, _ctx.CancellationToken).Symbol is IMethodSymbol targetMethod)
            {
                foreach (var param in targetMethod.Parameters)
                {
                    if (SymbolEqualityComparer.Default.Equals(param.Type, _handlerType))
                    {
                        isSqlHandler = true;
                        break;
                    }
                }
            }

            if (!isSqlHandler)
            {
                foreach (var content in interpolated.Contents)
                {
                    if (content is InterpolationSyntax nonSqlHole)
                        VisitNode(nonSqlHole.Expression, ref state);
                }
                return;
            }

            bool isTemplateCall = IsTemplateInvocation(interpolated);

            foreach (var content in interpolated.Contents)
            {
                if (content is not InterpolationSyntax hole)
                    continue;

                VisitNode(hole.Expression, ref state);

                var expr = UnwrapExpression(hole.Expression);
                var exprType = _ctx.SemanticModel.GetTypeInfo(expr, _ctx.CancellationToken).Type;
                if (!IsOutputParameterType(exprType))
                    continue;

                if (isTemplateCall)
                {
                    string display = TryGetTrackedSymbol(expr, out var tplSym) ? tplSym.Name : expr.ToString();
                    _ctx.ReportDiagnostic(Diagnostic.Create(Rule, hole.GetLocation(), display));
                    continue;
                }

                if (TryGetTrackedSymbol(expr, out var sym))
                {
                    int ver = state.GetOrInitVersion(sym);
                    var sv = new SymbolVersion(sym, ver);

                    if (IsCapturedFromOuterLoop(sv) || state.UsedVersions.Contains(sv))
                    {
                        _ctx.ReportDiagnostic(Diagnostic.Create(Rule, hole.GetLocation(), sym.Name));
                    }
                    else
                    {
                        state.UsedVersions.Add(sv);
                    }
                }
                else if (_loopEntryVersions.Count > 0 && expr is not InvocationExpressionSyntax and not BaseObjectCreationExpressionSyntax)
                {
                    _ctx.ReportDiagnostic(Diagnostic.Create(Rule, hole.GetLocation(), expr.ToString()));
                }
            }
        }

        private void PushLoopSnapshot(FlowState state)
        {
            var snapshot = new HashSet<SymbolVersion>();
            foreach (var kvp in state.CurrentVersions)
                snapshot.Add(new SymbolVersion(kvp.Key, kvp.Value));
            _loopEntryVersions.Push(snapshot);
        }

        private bool IsCapturedFromOuterLoop(SymbolVersion sv)
        {
            foreach (var frame in _loopEntryVersions)
            {
                if (frame.Contains(sv))
                    return true;
            }
            return false;
        }

        private bool IsTemplateInvocation(InterpolatedStringExpressionSyntax interpolated)
        {
            if (interpolated.Parent is not ArgumentSyntax arg ||
                arg.Parent is not ArgumentListSyntax argList ||
                argList.Parent is not InvocationExpressionSyntax invocation)
            {
                return false;
            }

            if (_ctx.SemanticModel.GetSymbolInfo(invocation, _ctx.CancellationToken).Symbol is not IMethodSymbol method)
                return false;

            if (!string.Equals(method.Name, "Template", StringComparison.Ordinal))
                return false;

            return _sqlBuilderType is not null
                ? SymbolEqualityComparer.Default.Equals(method.ContainingType, _sqlBuilderType)
                : string.Equals(method.ContainingType?.Name, "SqlBuilder", StringComparison.Ordinal);
        }

        private static bool IsMultiInvocationLambdaContext(AnonymousFunctionExpressionSyntax anonFunc)
        {
            if (anonFunc.Parent is ArgumentSyntax arg &&
                arg.Parent is ArgumentListSyntax argList &&
                argList.Parent is InvocationExpressionSyntax inv &&
                inv.Expression is MemberAccessExpressionSyntax ma)
            {
                string name = ma.Name.Identifier.Text;
                return name is "Select" or "SelectMany" or "Where" or "ForEach" or "All" or "Any" or "Count" or "For";
            }
            return false;
        }

        private bool IsOutputParameterType(ITypeSymbol? type) =>
            type is INamedTypeSymbol named &&
            SymbolEqualityComparer.Default.Equals(named.OriginalDefinition, _outputParamType);

        private bool TryGetTrackedSymbol(ExpressionSyntax expr, out ISymbol symbol)
        {
            expr = UnwrapExpression(expr);
            var candidate = _ctx.SemanticModel.GetSymbolInfo(expr, _ctx.CancellationToken).Symbol;
            if (candidate is ILocalSymbol or IParameterSymbol or IFieldSymbol or IPropertySymbol)
            {
                var symType = candidate switch
                {
                    ILocalSymbol l => l.Type,
                    IParameterSymbol p => p.Type,
                    IFieldSymbol f => f.Type,
                    IPropertySymbol prop => prop.Type,
                    _ => null
                };

                if (IsOutputParameterType(symType))
                {
                    symbol = candidate;
                    return true;
                }
            }

            symbol = null!;
            return false;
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

        private static bool StatementTerminatesScope(StatementSyntax stmt)
        {
            switch (stmt)
            {
                case ReturnStatementSyntax:
                case ThrowStatementSyntax:
                case BreakStatementSyntax:
                case ContinueStatementSyntax:
                    return true;

                case BlockSyntax block:
                    foreach (var inner in block.Statements)
                    {
                        if (StatementTerminatesScope(inner))
                            return true;
                    }
                    return false;

                default:
                    return false;
            }
        }

        private static bool StatementExitsFunctionOrLoop(StatementSyntax stmt)
        {
            switch (stmt)
            {
                case ReturnStatementSyntax:
                case ThrowStatementSyntax:
                case ContinueStatementSyntax:
                    return true;

                case BlockSyntax block:
                    foreach (var inner in block.Statements)
                    {
                        if (StatementExitsFunctionOrLoop(inner))
                            return true;
                    }
                    return false;

                default:
                    return false;
            }
        }
    }
}
