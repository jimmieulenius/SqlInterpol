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

        string kind = explicitKind ?? FormatDialectKindName(dialectType.Name);
        return new DialectQuoteInfo(kind, openQuote, closeQuote, supportsSchemas);
    }

    private static string FormatDialectKindName(string typeName)
    {
        if (typeName.EndsWith("SqlDialect", StringComparison.Ordinal) && typeName.Length > 10)
            return typeName.Substring(0, typeName.Length - 10);
        if (typeName.EndsWith("Dialect", StringComparison.Ordinal) && typeName.Length > 7)
            return typeName.Substring(0, typeName.Length - 7);
        return typeName;
    }
}