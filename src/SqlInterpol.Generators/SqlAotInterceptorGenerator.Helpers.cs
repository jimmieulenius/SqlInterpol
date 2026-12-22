using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace SqlInterpol.Generators;

public partial class SqlAotInterceptorGenerator
{
    private static string Escape(string s) => s.Replace("\"", "\\\"");

    /// <summary>
    /// Detects <c>SqlInterpol.SqlQueryInputParameter&lt;T&gt;</c> and <c>SqlInterpol.SqlQueryOutputParameter&lt;T&gt;</c>
    /// and extracts their element type argument <c>T</c>.
    /// </summary>
    private static bool TryGetParameterWrapperElementType(ITypeSymbol? type, out ITypeSymbol elementType)
    {
        if (type is INamedTypeSymbol named &&
            named.TypeArguments.Length == 1 &&
            named.ContainingNamespace?.ToDisplayString() == "SqlInterpol" &&
            named.Name is "SqlQueryInputParameter" or "SqlQueryOutputParameter")
        {
            elementType = named.TypeArguments[0];
            return true;
        }

        elementType = null!;
        return false;
    }

    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="type"/> is a known scalar CLR type
    /// (primitive, string, decimal, DateTime, Guid, DateOnly, TimeOnly, DateTimeOffset, TimeSpan,
    /// <c>byte[]</c>, enum, or <see cref="Nullable{T}"/> thereof) that can be registered directly via
    /// <c>AddParameter&lt;T&gt;</c> without DTO/collection expansion.
    /// </summary>
    private static bool IsDirectScalarParameterType(ITypeSymbol? type)
    {
        if (type is null || type.TypeKind == TypeKind.Error)
            return false;

        if (type is INamedTypeSymbol nullable &&
            nullable.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T &&
            nullable.TypeArguments.Length == 1)
        {
            type = nullable.TypeArguments[0];
        }

        if (type.TypeKind == TypeKind.Enum)
            return true;

        if (type is IArrayTypeSymbol arrayType)
            return arrayType.ElementType.SpecialType == SpecialType.System_Byte;

        switch (type.SpecialType)
        {
            case SpecialType.System_Boolean:
            case SpecialType.System_Char:
            case SpecialType.System_SByte:
            case SpecialType.System_Byte:
            case SpecialType.System_Int16:
            case SpecialType.System_UInt16:
            case SpecialType.System_Int32:
            case SpecialType.System_UInt32:
            case SpecialType.System_Int64:
            case SpecialType.System_UInt64:
            case SpecialType.System_Single:
            case SpecialType.System_Double:
            case SpecialType.System_Decimal:
            case SpecialType.System_String:
            case SpecialType.System_DateTime:
                return true;
        }

        if (type is INamedTypeSymbol named && named.ContainingNamespace?.ToDisplayString() == "System")
        {
            return named.Name is "Guid" or "DateTimeOffset" or "TimeSpan" or "DateOnly" or "TimeOnly" or "Half" or "Int128" or "UInt128";
        }

        return false;
    }

    /// <summary>
    /// Detects 1D arrays and generic <see cref="System.Collections.Generic.IEnumerable{T}"/> collections
    /// whose element type <c>T</c> is a direct scalar parameter type (excluding <c>string</c>, <c>byte[]</c>,
    /// and SQL fragment/entity/modifier interfaces).
    /// </summary>
    private static bool TryGetDirectScalarCollectionElementType(ITypeSymbol? type, out ITypeSymbol elementType)
    {
        elementType = null!;
        if (type is null || type.TypeKind == TypeKind.Error)
            return false;

        if (type.SpecialType == SpecialType.System_String)
            return false;

        if (type is IArrayTypeSymbol arrayType)
        {
            if (arrayType.Rank != 1 || arrayType.ElementType.SpecialType == SpecialType.System_Byte)
                return false;

            if (IsDirectScalarParameterType(arrayType.ElementType))
            {
                elementType = arrayType.ElementType;
                return true;
            }
            return false;
        }

        if (IsSqlEngineInterface(type))
            return false;

        foreach (var iface in type.AllInterfaces)
        {
            if (IsSqlEngineInterface(iface))
                return false;
        }

        ITypeSymbol? candidate = null;

        if (type is INamedTypeSymbol namedSelf &&
            namedSelf.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T &&
            namedSelf.TypeArguments.Length == 1)
        {
            candidate = namedSelf.TypeArguments[0];
        }
        else
        {
            foreach (var iface in type.AllInterfaces)
            {
                if (iface.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T &&
                    iface.TypeArguments.Length == 1)
                {
                    if (candidate is not null && !SymbolEqualityComparer.Default.Equals(candidate, iface.TypeArguments[0]))
                    {
                        return false;
                    }
                    candidate = iface.TypeArguments[0];
                }
            }
        }

        if (candidate is not null && IsDirectScalarParameterType(candidate))
        {
            elementType = candidate;
            return true;
        }

        return false;
    }

    private static bool IsSqlEngineInterface(ITypeSymbol type)
    {
        var ns = type.ContainingNamespace?.ToDisplayString();
        if (ns is null || (!ns.Equals("SqlInterpol", System.StringComparison.Ordinal) &&
                           !ns.StartsWith("SqlInterpol.", System.StringComparison.Ordinal)))
        {
            return false;
        }

        return type.Name is "ISqlFragment" or "ISqlCollectionFragment" or "ISqlEntityBase"
            or "ISqlDeclaration" or "ISqlReference" or "ISqlRenderModifier"
            or "ISqlExpandable" or "ISqlQuery" or "ISqlQueryFragment";
    }

    /// <summary>
    /// Verifies that <paramref name="type"/> (and all containing/generic argument types) is accessible from
    /// the generated <c>SqlInterpol.Generators.Generated.AotInterceptors</c> class in the same assembly.
    /// </summary>
    private static bool IsAccessibleFromInterceptor(ITypeSymbol? type)
    {
        if (type is null || type.TypeKind == TypeKind.Error || type.TypeKind == TypeKind.TypeParameter)
            return false;

        if (type is IArrayTypeSymbol arrayType)
            return IsAccessibleFromInterceptor(arrayType.ElementType);

        if (type is INamedTypeSymbol named)
        {
            if (named.IsAnonymousType || named.IsFileLocal)
                return false;

            foreach (var arg in named.TypeArguments)
            {
                if (!IsAccessibleFromInterceptor(arg))
                    return false;
            }
        }

        ISymbol? current = type;
        while (current is ITypeSymbol currentType)
        {
            if (currentType.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Internal or Accessibility.ProtectedOrInternal))
                return false;

            current = currentType.ContainingType;
        }

        return true;
    }

    /// <summary>
    /// Replaces content inside SQL string literals (<c>'...'</c>) and comments
    /// (<c>-- ...</c> and <c>/* ... */</c>) with spaces so that keyword regexes
    /// do not fire on non-structural text (e.g., <c>RETURNING</c> inside a string).
    /// </summary>
    private static string StripSqlStringsAndComments(string text)
    {
        char[] result = text.ToCharArray();
        int i = 0;
        while (i < text.Length)
        {
            if (text[i] == '\'')
            {
                // SQL single-quoted string: skip until closing ', handling '' escapes
                result[i++] = ' ';
                while (i < text.Length)
                {
                    if (text[i] == '\'')
                    {
                        result[i++] = ' ';
                        if (i < text.Length && text[i] == '\'') // escaped ''
                            result[i++] = ' ';
                        else
                            break;
                    }
                    else
                    {
                        result[i++] = ' ';
                    }
                }
            }
            else if (i + 1 < text.Length && text[i] == '-' && text[i + 1] == '-')
            {
                // Line comment: skip to end of line, preserving \n for clause detection
                while (i < text.Length && text[i] != '\n')
                    result[i++] = ' ';
            }
            else if (i + 1 < text.Length && text[i] == '/' && text[i + 1] == '*')
            {
                // Block comment: skip to */
                result[i++] = ' ';
                result[i++] = ' ';
                while (i < text.Length)
                {
                    if (i + 1 < text.Length && text[i] == '*' && text[i + 1] == '/')
                    {
                        result[i++] = ' ';
                        result[i++] = ' ';
                        break;
                    }
                    result[i++] = ' ';
                }
            }
            else
            {
                i++;
            }
        }
        return new string(result);
    }

    private static void UnwrapRenderExtension(ref ExpressionSyntax baseExpr, ref string? explicitExtensionMode)
    {
        if (baseExpr is not InvocationExpressionSyntax invExpr) return;
        if (invExpr.Expression is not MemberAccessExpressionSyntax invMa) return;

        var methodName = invMa.Name.Identifier.Text;

        string? resolvedMode = methodName switch
        {
            GeneratorConstants.ExtensionAsDeclaration => GeneratorConstants.FormatDeclaration,
            GeneratorConstants.ExtensionAsAlias        => GeneratorConstants.FormatAlias,
            GeneratorConstants.ExtensionAsBase         => GeneratorConstants.FormatBaseName,
            GeneratorConstants.ExtensionAsColumn       => GeneratorConstants.FormatColumn,
            _                                          => null
        };

        if (resolvedMode is null) return;

        baseExpr = invMa.Expression;
        explicitExtensionMode = resolvedMode;
    }

    internal readonly struct DialectQuoteInfo
    {
        public DialectQuoteInfo(string kind, string openQuote, string closeQuote, bool? supportsSchemas)
        {
            Kind = kind;
            OpenQuote = openQuote;
            CloseQuote = closeQuote;
            SupportsSchemas = supportsSchemas;
        }

        public string Kind { get; }
        public string OpenQuote { get; }
        public string CloseQuote { get; }
        public bool? SupportsSchemas { get; }
    }

    private static List<DialectQuoteInfo> ResolveTargetDialects(string? msBuildDialectsRaw, Compilation compilation)
    {
        var discovered = DiscoverCompiledDialects(compilation);

        if (string.IsNullOrWhiteSpace(msBuildDialectsRaw))
        {
            discovered.Sort(static (a, b) => string.CompareOrdinal(a.Info.Kind, b.Info.Kind));
            var all = new List<DialectQuoteInfo>(discovered.Count);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < discovered.Count; i++)
            {
                if (seen.Add(discovered[i].Info.Kind))
                    all.Add(discovered[i].Info);
            }
            return all;
        }

        var requested = msBuildDialectsRaw!
            .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(static d => d.Trim())
            .Where(static d => d.Length > 0);

        var resolved = new List<DialectQuoteInfo>();
        var addedKinds = new HashSet<string>(StringComparer.Ordinal);

        foreach (var req in requested)
        {
            DialectQuoteInfo? match = null;
            for (int i = 0; i < discovered.Count; i++)
            {
                var entry = discovered[i];
                if (string.Equals(entry.Info.Kind, req, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(entry.TypeName, req, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(entry.FullName, req, StringComparison.OrdinalIgnoreCase))
                {
                    match = entry.Info;
                    break;
                }
            }

            if (match is null && compilation.GetTypeByMetadataName(req) is { } directType)
            {
                match = TryExtractDialectQuoteInfo(directType);
            }

            var finalInfo = match ?? new DialectQuoteInfo(req, "\"", "\"", null);
            if (addedKinds.Add(finalInfo.Kind))
                resolved.Add(finalInfo);
        }

        return resolved;
    }

    private static List<(DialectQuoteInfo Info, string TypeName, string FullName)> DiscoverCompiledDialects(Compilation compilation)
    {
        var results = new List<(DialectQuoteInfo, string, string)>();
        CollectDialectTypesFromNamespace(compilation.Assembly.GlobalNamespace, results);

        foreach (var asm in compilation.SourceModule.ReferencedAssemblySymbols)
        {
            if (string.Equals(asm.Name, "SqlInterpol", StringComparison.Ordinal) || ReferencesSqlInterpol(asm))
            {
                CollectDialectTypesFromNamespace(asm.GlobalNamespace, results);
            }
        }

        return results;
    }

    private static bool ReferencesSqlInterpol(IAssemblySymbol assembly)
    {
        foreach (var module in assembly.Modules)
        {
            foreach (var refAsm in module.ReferencedAssemblies)
            {
                if (string.Equals(refAsm.Name, "SqlInterpol", StringComparison.Ordinal))
                    return true;
            }
        }
        return false;
    }

    private static void CollectDialectTypesFromNamespace(
        INamespaceSymbol ns,
        List<(DialectQuoteInfo Info, string TypeName, string FullName)> results)
    {
        foreach (var type in ns.GetTypeMembers())
        {
            if (!type.IsAbstract && type.TypeKind == TypeKind.Class &&
                TryExtractDialectQuoteInfo(type) is { } info)
            {
                results.Add((info, type.Name, type.ToDisplayString()));
            }
        }

        foreach (var child in ns.GetNamespaceMembers())
        {
            CollectDialectTypesFromNamespace(child, results);
        }
    }

    private static DialectQuoteInfo? TryExtractDialectQuoteInfo(INamedTypeSymbol dialectType)
    {
        var attr = dialectType.GetAttributes()
            .FirstOrDefault(static a => a.AttributeClass?.Name is "SqlDialectAttribute" or "SqlDialect");

        if (attr is null) return null;

        string openQuote = "\"";
        string closeQuote = "\"";
        string? explicitKind = null;
        bool? supportsSchemas = null;

        foreach (var named in attr.NamedArguments)
        {
            switch (named.Key)
            {
                case "OpenQuote" when named.Value.Value is string o:
                    openQuote = o;
                    break;
                case "CloseQuote" when named.Value.Value is string c:
                    closeQuote = c;
                    break;
                case "Kind" when named.Value.Value is string k && !string.IsNullOrEmpty(k):
                    explicitKind = k;
                    break;
                case "SupportedFeatures" when named.Value.Kind == TypedConstantKind.Array:
                    bool foundSchemas = false;
                    foreach (var elem in named.Value.Values)
                    {
                        if (elem.Type is INamedTypeSymbol enumType && elem.Value is not null)
                        {
                            foreach (var member in enumType.GetMembers("Schemas"))
                            {
                                if (member is IFieldSymbol { HasConstantValue: true } field &&
                                    Equals(field.ConstantValue, elem.Value))
                                {
                                    foundSchemas = true;
                                    break;
                                }
                            }
                        }
                        if (foundSchemas) break;
                    }
                    supportsSchemas = foundSchemas;
                    break;
            }
        }

        string kind = explicitKind ?? ResolveDialectKindName(dialectType);
        return new DialectQuoteInfo(kind, openQuote, closeQuote, supportsSchemas);
    }

    private static string ResolveDialectKindName(INamedTypeSymbol dialectType)
    {
        var typeName = dialectType.Name;
        string? withoutDialect = typeName.EndsWith("Dialect", StringComparison.Ordinal) && typeName.Length > 7
            ? typeName.Substring(0, typeName.Length - 7)
            : null;
        string? withoutSqlDialect = typeName.EndsWith("SqlDialect", StringComparison.Ordinal) && typeName.Length > 10
            ? typeName.Substring(0, typeName.Length - 10)
            : null;

        // Match against SqlDialectKind static properties if defined on SqlInterpol.Dialects.SqlDialectKind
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

    private static string SanitizeIdentifier(string name)
    {
        if (string.IsNullOrEmpty(name)) return "entity";
        var sb = new System.Text.StringBuilder(name.Length);
        for (int i = 0; i < name.Length; i++)
        {
            char c = name[i];
            if (char.IsLetterOrDigit(c) || c == '_')
                sb.Append(c);
        }
        return sb.Length > 0 ? sb.ToString() : "entity";
    }

    internal sealed class HoistedEntityUsage
    {
        public List<string> ReferencedOrder { get; } = new();
        public HashSet<string> NeedsAlias { get; } = new(StringComparer.Ordinal);
        public HashSet<string> NeedsRuntimePrefix { get; } = new(StringComparer.Ordinal);
        public HashSet<string> NeedsEntityInstance { get; } = new(StringComparer.Ordinal);
        public HashSet<string> HasDynamicAliasHole { get; } = new(StringComparer.Ordinal);

        public bool CanHoistAlias(string varName, SqlAotAnalysisResult analysis) =>
            !HasDynamicAliasHole.Contains(varName) &&
            !analysis.InlineAliases.ContainsKey(varName) &&
            !analysis.InlineAliasesFromHoles.ContainsKey(varName);
    }

    private static HoistedEntityUsage CollectEntityUsage(
        InterpolatedStringExpressionSyntax interpolatedString,
        CompileTimeQueryContext queryContext,
        SqlAotAnalysisResult analysis)
    {
        var usage = new HoistedEntityUsage();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var contents = interpolatedString.Contents;

        string currentSqlClause = "UNKNOWN";
        string? activeTextReplacement = null;
        bool expectsAlias = false;

        void TrackOrdered(string varName)
        {
            if (seen.Add(varName))
                usage.ReferencedOrder.Add(varName);
        }

        for (int i = 0; i < contents.Count; i++)
        {
            var content = contents[i];
            if (content is InterpolatedStringTextSyntax textContent)
            {
                var rawText = textContent.TextToken.ValueText;
                if (activeTextReplacement != null)
                {
                    rawText = activeTextReplacement;
                    activeTextReplacement = null;
                }

                var trimmed = rawText.TrimEnd();
                expectsAlias = trimmed.EndsWith(SqlKeyword.As.Value, StringComparison.OrdinalIgnoreCase) &&
                    (trimmed.Length == SqlKeyword.As.Value.Length ||
                     !char.IsLetterOrDigit(trimmed[trimmed.Length - (SqlKeyword.As.Value.Length + 1)]));

                var upperText = StripSqlStringsAndComments(rawText).ToUpperInvariant();
                int maxIdx = -1;
                SqlKeyword? matchedKeyword = null;
                foreach (var kw in SqlKeyword.AllOrdered)
                {
                    if (!kw.IsClause) continue;
                    int idx = FindLastWholeWord(upperText, kw.Value);
                    if (idx > maxIdx)
                    {
                        maxIdx = idx;
                        matchedKeyword = kw;
                    }
                }
                if (matchedKeyword != null)
                    currentSqlClause = matchedKeyword.ClauseGroup;
            }
            else if (content is InterpolationSyntax interpolation)
            {
                ExpressionSyntax baseExpr = interpolation.Expression;
                string? explicitExtensionMode = null;
                UnwrapRenderExtension(ref baseExpr, ref explicitExtensionMode);

                string? format = explicitExtensionMode ?? interpolation.FormatClause?.FormatStringToken.ValueText;
                bool isAliasHole = expectsAlias || string.Equals(format, "alias", StringComparison.OrdinalIgnoreCase);
                bool isBaseHole = string.Equals(format, "col", StringComparison.OrdinalIgnoreCase) ||
                                  string.Equals(format, "base", StringComparison.OrdinalIgnoreCase);
                expectsAlias = false;

                string? propertyName = null;
                string? entityIdentifier = null;

                if (baseExpr is MemberAccessExpressionSyntax holeMemberAccess &&
                    holeMemberAccess.Expression is IdentifierNameSyntax identifier &&
                    queryContext.Entities.ContainsKey(identifier.Identifier.Text))
                {
                    propertyName = holeMemberAccess.Name.Identifier.Text;
                    entityIdentifier = identifier.Identifier.Text;
                }
                else if (baseExpr is InvocationExpressionSyntax inv &&
                         inv.Expression is MemberAccessExpressionSyntax innerInvMa &&
                         innerInvMa.Name.Identifier.Text == "Column" &&
                         innerInvMa.Expression is IdentifierNameSyntax invIdent &&
                         queryContext.Entities.ContainsKey(invIdent.Identifier.Text) &&
                         inv.ArgumentList.Arguments.Count == 1 &&
                         inv.ArgumentList.Arguments[0].Expression is LiteralExpressionSyntax lit)
                {
                    propertyName = lit.Token.ValueText;
                    entityIdentifier = invIdent.Identifier.Text;
                }

                if (propertyName != null && entityIdentifier != null)
                {
                    if (queryContext.SubqueryEntities.Contains(entityIdentifier))
                        continue;

                    if (analysis.InlinePropertyAliases.ContainsKey(i) && string.IsNullOrEmpty(format) &&
                        analysis.ReplacementForNextText.TryGetValue(i, out var rep))
                    {
                        activeTextReplacement = rep;
                    }

                    bool hasInline = analysis.InlineAliases.ContainsKey(entityIdentifier) ||
                                     analysis.InlineAliasesFromHoles.ContainsKey(entityIdentifier);

                    if (!isAliasHole && !isBaseHole && currentSqlClause != SqlKeyword.Insert.Value && !hasInline)
                    {
                        TrackOrdered(entityIdentifier);
                        usage.NeedsAlias.Add(entityIdentifier);
                        usage.NeedsRuntimePrefix.Add(entityIdentifier);
                    }
                }
                else if (baseExpr is IdentifierNameSyntax singleIdentifier &&
                         queryContext.Entities.TryGetValue(singleIdentifier.Identifier.Text, out var tableDecl))
                {
                    var varName = tableDecl.VariableName;
                    if (queryContext.SubqueryEntities.Contains(varName))
                        continue;

                    string prevUpperText = "";
                    if (i > 0 && contents[i - 1] is InterpolatedStringTextSyntax prevTextSyntax)
                        prevUpperText = prevTextSyntax.TextToken.ValueText.ToUpperInvariant();

                    bool isDeleteFrom = currentSqlClause == SqlKeyword.From.Value &&
                                        prevUpperText.LastIndexOf(SqlKeyword.Delete.Value) > prevUpperText.LastIndexOf(SqlKeyword.Select.Value);

                    if (currentSqlClause == SqlKeyword.Insert.Value || currentSqlClause == SqlKeyword.Update.Value || isDeleteFrom)
                        continue;

                    bool isBaseFormat = string.Equals(format, GeneratorConstants.FormatBaseName, StringComparison.OrdinalIgnoreCase);
                    bool hasInlineAliasForHole = analysis.ReplacementForNextText.ContainsKey(i);
                    string? inlineAlias = null;
                    if (string.IsNullOrEmpty(format))
                    {
                        if (analysis.InlineAliases.TryGetValue(varName, out inlineAlias) ||
                            analysis.InlineAliasesFromHoles.TryGetValue(varName, out inlineAlias))
                        {
                            if (analysis.ReplacementForNextText.TryGetValue(i, out var rep))
                                activeTextReplacement = rep;
                        }
                    }
                    else if (isBaseFormat && hasInlineAliasForHole && analysis.InlineAliases.TryGetValue(varName, out inlineAlias))
                    {
                        activeTextReplacement = analysis.ReplacementForNextText[i];
                    }

                    bool isFollowedByExplicitAliasHole = false;
                    if (string.IsNullOrEmpty(format) && inlineAlias == null &&
                        i + 1 < contents.Count && contents[i + 1] is InterpolatedStringTextSyntax nextTxt)
                    {
                        var ntTrimmed = nextTxt.TextToken.ValueText.TrimEnd();
                        bool endsWithAs = ntTrimmed.EndsWith(SqlKeyword.As.Value, StringComparison.OrdinalIgnoreCase) &&
                            (ntTrimmed.Length == SqlKeyword.As.Value.Length ||
                             !char.IsLetterOrDigit(ntTrimmed[ntTrimmed.Length - (SqlKeyword.As.Value.Length + 1)]));

                        if (endsWithAs && i + 2 < contents.Count && contents[i + 2] is InterpolationSyntax nextAliasHole)
                        {
                            ExpressionSyntax nextAliasExpr = nextAliasHole.Expression;
                            string? nextAliasExtMode = null;
                            UnwrapRenderExtension(ref nextAliasExpr, ref nextAliasExtMode);
                            string? nextAliasFmt = nextAliasExtMode ?? nextAliasHole.FormatClause?.FormatStringToken.ValueText;

                            isFollowedByExplicitAliasHole =
                                nextAliasExpr is IdentifierNameSyntax nhAliasId &&
                                nhAliasId.Identifier.Text == varName &&
                                string.Equals(nextAliasFmt, "alias", StringComparison.OrdinalIgnoreCase);
                        }
                    }

                    bool isColumnsExpansion =
                        string.Equals(format, "columns", StringComparison.OrdinalIgnoreCase) ||
                        (string.IsNullOrEmpty(format) && (currentSqlClause == SqlKeyword.Select.Value || currentSqlClause == SqlKeyword.Returning.Value));

                    if (isColumnsExpansion)
                    {
                        if (inlineAlias == null)
                        {
                            TrackOrdered(varName);
                            usage.NeedsAlias.Add(varName);
                        }
                    }
                    else if (inlineAlias != null && string.IsNullOrEmpty(format))
                    {
                        TrackOrdered(varName);
                        usage.NeedsEntityInstance.Add(varName);
                    }
                    else if (isAliasHole)
                    {
                        if (inlineAlias == null)
                            usage.HasDynamicAliasHole.Add(varName);
                    }
                    else if (isBaseFormat || isFollowedByExplicitAliasHole ||
                             (string.IsNullOrEmpty(format) &&
                              (currentSqlClause == SqlKeyword.Create.Value ||
                               currentSqlClause == SqlKeyword.Drop.Value ||
                               currentSqlClause == SqlKeyword.Alter.Value ||
                               currentSqlClause == SqlKeyword.Truncate.Value)))
                    {
                        if (isBaseFormat && inlineAlias != null && hasInlineAliasForHole)
                        {
                            TrackOrdered(varName);
                            usage.NeedsEntityInstance.Add(varName);
                        }
                        // Plain base-only or DDL table emission requires neither runtime alias nor entity instance.
                    }
                    else
                    {
                        TrackOrdered(varName);
                        usage.NeedsAlias.Add(varName);
                        usage.NeedsEntityInstance.Add(varName);
                    }
                }
            }
        }

        return usage;
    }
}
