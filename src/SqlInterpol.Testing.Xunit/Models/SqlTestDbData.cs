using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using SqlInterpol.Schema;

namespace SqlInterpol.Testing.Xunit;

/// <summary>
/// Represents the expected database state and structure for end-to-end (E2E) test validation.
/// Used to assert column schema, affected row counts, and specific data results.
/// </summary>
public sealed class SqlTestDbData
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        TypeInfoResolver = new DefaultJsonTypeInfoResolver
        {
            Modifiers = { ApplySqlSchemaConventions }
        }
    };

    /// <summary>
    /// Gets or initializes the exact column names expected to be returned by the database, in order.
    /// </summary>
    public string[]? Columns { get; init; }

    /// <summary>
    /// Gets or initializes the expected number of rows returned by a query or affected by a mutation.
    /// </summary>
    public int? RowCount { get; init; }

    /// <summary>
    /// Gets or initializes an optional SQL query executed immediately after a mutation (INSERT, UPDATE, DELETE) 
    /// to fetch and verify the resulting state of the database.
    /// </summary>
    public string? VerifySql { get; init; }

    /// <summary>
    /// Gets or initializes the JSON-serialized representation of the expected data.
    /// Used primarily to support xUnit's cross-AppDomain serialization requirements.
    /// </summary>
    public string? DataJson { get; init; }

    /// <summary>
    /// Sets the expected records and automatically serializes them to JSON for xUnit cross-domain safety.
    /// Honors <see cref="SqlColumnAttribute"/> and <see cref="SqlIgnoreAttribute"/> on specification models.
    /// </summary>
    public IEnumerable<object>? Data
    {
        init => DataJson = value != null ? JsonSerializer.Serialize(value, SerializerOptions) : null;
    }

    /// <summary>
    /// Gets or initializes the JSON-serialized representation of expected post-execution output parameter values
    /// (in declaration order of non-input parameters).
    /// </summary>
    public string? OutputParametersJson { get; init; }

    /// <summary>
    /// Sets the expected post-execution values for all non-input (<c>Output</c>, <c>InputOutput</c>, <c>ReturnValue</c>)
    /// parameters in declaration order, serialized to JSON for xUnit cross-domain safety.
    /// </summary>
    public object?[]? OutputParameters
    {
        init => OutputParametersJson = value != null ? JsonSerializer.Serialize(value, SerializerOptions) : null;
    }

    private static void ApplySqlSchemaConventions(JsonTypeInfo typeInfo)
    {
        if (typeInfo.Kind != JsonTypeInfoKind.Object)
            return;

        ParameterInfo[]? ctorParameters = null;

        for (int i = typeInfo.Properties.Count - 1; i >= 0; i--)
        {
            var property = typeInfo.Properties[i];
            var memberName = (property.AttributeProvider as MemberInfo)?.Name ?? property.Name;

            if (GetAttribute<SqlIgnoreAttribute>(property.AttributeProvider, typeInfo.Type, memberName, ref ctorParameters) is not null)
            {
                typeInfo.Properties.RemoveAt(i);
                continue;
            }

            if (GetAttribute<SqlColumnAttribute>(property.AttributeProvider, typeInfo.Type, memberName, ref ctorParameters) is { Name.Length: > 0 } sqlColumn)
            {
                property.Name = sqlColumn.Name;
            }
        }
    }

    private static TAttribute? GetAttribute<TAttribute>(
        ICustomAttributeProvider? attributeProvider,
        Type declaringType,
        string memberName,
        ref ParameterInfo[]? ctorParameters)
        where TAttribute : Attribute
    {
        if (attributeProvider?.GetCustomAttributes(typeof(TAttribute), inherit: true).FirstOrDefault() is TAttribute directAttr)
        {
            return directAttr;
        }

        if (declaringType.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false))
        {
            return null;
        }

        ctorParameters ??= declaringType
            .GetConstructors(BindingFlags.Public | BindingFlags.Instance)
            .OrderByDescending(c => c.GetParameters().Length)
            .FirstOrDefault()?
            .GetParameters() ?? [];

        var matchingParam = ctorParameters.FirstOrDefault(
            p => string.Equals(p.Name, memberName, StringComparison.OrdinalIgnoreCase));

        return matchingParam?.GetCustomAttribute<TAttribute>(inherit: true);
    }
}