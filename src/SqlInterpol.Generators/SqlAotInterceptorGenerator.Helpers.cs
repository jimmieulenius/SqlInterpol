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

    private static Dictionary<string, (string Open, string Close)> ExtractDialectQuotes(
        ImmutableArray<string> dialects, 
        Compilation compilation)
    {
        var quoteMap = new Dictionary<string, (string Open, string Close)>(StringComparer.OrdinalIgnoreCase);
        
        foreach (var dialectName in dialects)
        {
            string openQuote = "\""; 
            string closeQuote = "\"";

            var dialectType = compilation.GetTypeByMetadataName(dialectName)
                           ?? compilation.GetTypeByMetadataName($"SqlInterpol.Dialects.{dialectName}Dialect")
                           ?? compilation.GetTypeByMetadataName($"SqlInterpol.{dialectName}Dialect");

            if (dialectType != null)
            {
                var quoteAttribute = dialectType.GetAttributes()
                    .FirstOrDefault(a => a.AttributeClass?.Name == "SqlDialectAttribute" || a.AttributeClass?.Name == "SqlDialect");

                if (quoteAttribute != null)
                {
                    var openArg = quoteAttribute.NamedArguments.FirstOrDefault(n => n.Key == "OpenQuote");
                    if (openArg.Value.Value is string o) openQuote = o;

                    var closeArg = quoteAttribute.NamedArguments.FirstOrDefault(n => n.Key == "CloseQuote");
                    if (closeArg.Value.Value is string c) closeQuote = c;
                }
            }
            
            quoteMap[dialectName] = (openQuote, closeQuote);
        }
        
        return quoteMap;
    }
}