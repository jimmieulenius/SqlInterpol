using System.Collections.Frozen;
using System.Data;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using SqlInterpol.Configuration;
using SqlInterpol.Dialects.Firebird;
using SqlInterpol.Segments;

namespace SqlInterpol.Dialects;

/// <summary>
/// The Firebird 3.0+ dialect: positional parameters, strict maximum parameter limits,
/// SQL:2008 OFFSET/FETCH pagination, typed CAST generation for SELECT parameters and multi-row inserts,
/// and explicit feature gatekeeping.
/// </summary>
[SqlDialect(
    OpenQuote = _openQuote,
    CloseQuote = _closeQuote,
    SupportedFeatures = [
        SqlFeature.ForUpdate, SqlFeature.Returning, SqlFeature.OnConflict,
        SqlFeature.TrailingStatementSemicolon
    ])]
public partial class FirebirdDialect : SqlDialectBase
{
    private const string _openQuote = "\"";
    private const string _closeQuote = "\"";

    [GeneratedRegex(@"\bAS\b", RegexOptions.IgnoreCase)]
    private static partial Regex AsKeywordRegex();

    /// <inheritdoc />
    public override SqlDialectKind Kind => SqlDialectKind.Firebird;
    
    /// <inheritdoc />
    public override string OpenQuote => _openQuote;
    
    /// <inheritdoc />
    public override string CloseQuote => _closeQuote;
    
    /// <inheritdoc />
    public override string ParameterPrefix => "@p";
    
    private static readonly FrozenSet<SqlFeature> _supportedFeatures = FrozenSet.ToFrozenSet(
        [
            SqlFeature.ForUpdate,
            SqlFeature.Returning,
            SqlFeature.OnConflict,
            SqlFeature.TrailingStatementSemicolon
        ]);

    /// <inheritdoc />
    public override IReadOnlySet<SqlFeature> SupportedFeatures => _supportedFeatures;
        
    /// <inheritdoc />
    public override int QueryParametersMaxCount => 1499;

    /// <inheritdoc />
    public override string RenderBatch(
        IReadOnlyList<string> statements,
        IReadOnlyList<(string ParameterName, Type ClrType)> parameters,
        ISqlContext context)
    {
        if (statements.Count <= 1)
            return base.RenderBatch(statements, parameters, context);

        var internalCtx = context as ISqlContextInternal;
        var seen = new Dictionary<string, string>(StringComparer.Ordinal);
        var headerParams = new List<string>();

        foreach (var (paramName, clrType) in parameters)
        {
            if (seen.ContainsKey(paramName)) continue;

            string trimmed = paramName.TrimStart('@', ':', '$'); string varName = trimmed.StartsWith("p", StringComparison.OrdinalIgnoreCase) ? trimmed : "p" + trimmed;
            seen[paramName] = varName;

            bool mapped = internalCtx is not null && internalCtx.TryGetParameter(paramName, out var qp)
                ? TryGetSqlTypeName(in qp, out var fbType)
                : TryGetSqlTypeName(clrType, null, null, null, out fbType);

            if (!mapped) fbType = "VARCHAR(4000)";
            headerParams.Add($"{varName} {fbType} = {paramName}");
        }

        var sb = new StringBuilder();
        sb.Append("EXECUTE BLOCK (").Append(string.Join(", ", headerParams)).AppendLine(")");
        sb.AppendLine("AS");
        sb.AppendLine("BEGIN");

        foreach (var rawStmt in statements)
        {
            var stmt = rawStmt.Trim().TrimEnd(';');
            foreach (var kv in seen)
            {
                stmt = System.Text.RegularExpressions.Regex.Replace(
                    stmt,
                    System.Text.RegularExpressions.Regex.Escape(kv.Key) + @"(?![A-Za-z0-9_])",
                    ":" + kv.Value);
            }
            sb.Append("    ").Append(stmt).AppendLine(";");
        }

        sb.Append("END");
        return sb.ToString();
    }

    /// <inheritdoc />
    protected override string RenderProcedureCall(SqlProcedureCallFragment fragment, ISqlContext context)
    {
        var proc = fragment.Procedure.ToSql(context).Trim();
        var segs = fragment.Arguments.Segments;
        if (segs.Count == 0)
            return $"EXECUTE PROCEDURE {proc}";

        var internalCtx = context as ISqlContextInternal;
        var renderer = context.Options?.Renderer ?? SqlInterpol.Pipeline.SqlSegmentRenderer.Instance;
        var groups = SplitTopLevelArgumentGroups(segs);
        var renderedInputs = new List<string>(groups.Count);

        foreach (var group in groups)
        {
            bool hasNonWhitespace = false;
            bool hasInputOrExpression = false;
            bool hasPureOutput = false;

            for (int i = 0; i < group.Count; i++)
            {
                var seg = group[i];
                if (seg.Type == SqlSegmentType.Literal && seg.Value is string lit)
                {
                    if (!string.IsNullOrWhiteSpace(lit))
                    {
                        hasNonWhitespace = true;
                        hasInputOrExpression = true;
                    }
                    continue;
                }

                hasNonWhitespace = true;
                if (seg.Type == SqlSegmentType.Parameter &&
                    internalCtx is not null)
                {
                    var paramKey = renderer.Render(context, seg, i, group);
                    if (!string.IsNullOrEmpty(paramKey) && internalCtx.TryGetParameter(paramKey, out var qp))
                    {
                        if (qp.Direction == System.Data.ParameterDirection.InputOutput)
                            throw new SqlDialectException(Kind.ToString(), "InputOutput procedure parameter");

                        if (qp.IsOutput)
                        {
                            hasPureOutput = true;
                            continue;
                        }
                    }
                }

                hasInputOrExpression = true;
            }

            if (!hasNonWhitespace || (hasPureOutput && !hasInputOrExpression))
                continue;

            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < group.Count; i++)
            {
                sb.Append(renderer.Render(context, group[i], i, group));
            }

            var argText = sb.ToString().Trim();
            if (argText.Length > 0)
                renderedInputs.Add(argText);
        }

        return renderedInputs.Count == 0
            ? $"EXECUTE PROCEDURE {proc}"
            : $"EXECUTE PROCEDURE {proc}({string.Join(", ", renderedInputs)})";
    }

    private static List<List<SqlSegment>> SplitTopLevelArgumentGroups(IReadOnlyList<SqlSegment> segments)
    {
        var groups = new List<List<SqlSegment>>(4);
        var current = new List<SqlSegment>(2);
        int depth = 0;
        bool inString = false;

        for (int i = 0; i < segments.Count; i++)
        {
            var seg = segments[i];
            if (seg.Type != SqlSegmentType.Literal || seg.Value is not string text)
            {
                current.Add(seg);
                continue;
            }

            int sliceStart = 0;
            for (int j = 0; j < text.Length; j++)
            {
                char c = text[j];
                if (inString)
                {
                    if (c == '\'')
                    {
                        if (j + 1 < text.Length && text[j + 1] == '\'') j++;
                        else inString = false;
                    }
                    continue;
                }

                if (c == '\'') { inString = true; continue; }
                if (c == '(') { depth++; continue; }
                if (c == ')') { if (depth > 0) depth--; continue; }

                if (c == ',' && depth == 0)
                {
                    if (j > sliceStart)
                        current.Add(new SqlSegment(SqlSegmentType.Literal, text[sliceStart..j], seg.RenderMode, seg.Tags));

                    groups.Add(current);
                    current = new List<SqlSegment>(2);
                    sliceStart = j + 1;
                }
            }

            if (sliceStart < text.Length)
                current.Add(new SqlSegment(SqlSegmentType.Literal, text[sliceStart..], seg.RenderMode, seg.Tags));
        }

        if (current.Count > 0)
            groups.Add(current);

        return groups;
    }

    /// <inheritdoc />
    public override SqlInterpolOptions GetDefaultOptions()
    {
        var options = base.GetDefaultOptions();
        options.Rewriters.Add(new FirebirdSyntaxRewriter());
        return options;
    }

    /// <summary>
    /// Maps a compiled <see cref="SqlQueryParameter"/> to a Firebird 3.0 SQL type suitable for <c>CAST(@pN AS type)</c>.
    /// Returns <see langword="false"/> when the parameter is untyped (<see cref="object"/> without an explicit <see cref="DbType"/>).
    /// </summary>
    internal static bool TryGetSqlTypeName(in SqlQueryParameter parameter, out string sqlType)
    {
        if (parameter.DbType.HasValue)
        {
            sqlType = parameter.DbType.Value switch
            {
                DbType.Boolean => "BOOLEAN",
                DbType.SByte or DbType.Byte or DbType.Int16 => "SMALLINT",
                DbType.UInt16 or DbType.Int32 => "INTEGER",
                DbType.UInt32 or DbType.Int64 => "BIGINT",
                DbType.UInt64 => "DECIMAL(18, 0)",
                DbType.Single => "FLOAT",
                DbType.Double => "DOUBLE PRECISION",
                DbType.Decimal or DbType.Currency or DbType.VarNumeric => FormatDecimal(parameter.Precision, parameter.Scale),
                DbType.Date => "DATE",
                DbType.Time => "TIME",
                DbType.DateTime or DbType.DateTime2 => "TIMESTAMP",
                DbType.DateTimeOffset => "VARCHAR(64)",
                DbType.Guid => parameter.Size == 16 ? "CHAR(16) CHARACTER SET OCTETS" : "VARCHAR(36)",
                DbType.Binary => "BLOB SUB_TYPE BINARY",
                DbType.String or DbType.AnsiString or DbType.Xml => FormatVarchar(parameter.Size),
                DbType.StringFixedLength or DbType.AnsiStringFixedLength =>
                    parameter.Size is > 0 and <= 8191
                        ? string.Create(CultureInfo.InvariantCulture, $"CHAR({parameter.Size.Value})")
                        : "VARCHAR(4000)",
                _ => string.Empty
            };

            if (sqlType.Length > 0) return true;
        }

        return TryGetSqlTypeName(parameter.ClrType, parameter.Size, parameter.Precision, parameter.Scale, out sqlType);
    }

    internal static bool TryGetSqlTypeName(Type? clrType, int? size, byte? precision, byte? scale, out string sqlType)
    {
        if (clrType is null)
        {
            sqlType = string.Empty;
            return false;
        }

        var underlying = Nullable.GetUnderlyingType(clrType) ?? clrType;
        if (underlying.IsEnum)
        {
            underlying = Enum.GetUnderlyingType(underlying);
        }

        if (underlying == typeof(bool))           { sqlType = "BOOLEAN"; return true; }
        if (underlying == typeof(sbyte) ||
            underlying == typeof(byte) ||
            underlying == typeof(short))          { sqlType = "SMALLINT"; return true; }
        if (underlying == typeof(ushort) ||
            underlying == typeof(int))            { sqlType = "INTEGER"; return true; }
        if (underlying == typeof(uint) ||
            underlying == typeof(long))           { sqlType = "BIGINT"; return true; }
        if (underlying == typeof(ulong))          { sqlType = "DECIMAL(18, 0)"; return true; }
        if (underlying == typeof(float))          { sqlType = "FLOAT"; return true; }
        if (underlying == typeof(double))         { sqlType = "DOUBLE PRECISION"; return true; }
        if (underlying == typeof(decimal))        { sqlType = FormatDecimal(precision, scale); return true; }
        if (underlying == typeof(char))           { sqlType = "CHAR(1)"; return true; }
        if (underlying == typeof(string))         { sqlType = FormatVarchar(size); return true; }
        if (underlying == typeof(byte[]))         { sqlType = "BLOB SUB_TYPE BINARY"; return true; }
        if (underlying == typeof(DateTime))       { sqlType = "TIMESTAMP"; return true; }
        if (underlying == typeof(DateOnly))       { sqlType = "DATE"; return true; }
        if (underlying == typeof(TimeOnly) ||
            underlying == typeof(TimeSpan))       { sqlType = "TIME"; return true; }
        if (underlying == typeof(DateTimeOffset)) { sqlType = "VARCHAR(64)"; return true; }
        if (underlying == typeof(Guid))
        {
            sqlType = size == 16 ? "CHAR(16) CHARACTER SET OCTETS" : "VARCHAR(36)";
            return true;
        }

        sqlType = string.Empty;
        return false;
    }

    private static string FormatDecimal(byte? precision, byte? scale)
    {
        int p = precision is > 0 ? Math.Min((int)precision.Value, 18) : 18;
        int s = scale.HasValue ? Math.Min((int)scale.Value, p) : 4;
        return string.Create(CultureInfo.InvariantCulture, $"DECIMAL({p}, {s})");
    }

    private static string FormatVarchar(int? size) =>
        size == -1
            ? "BLOB SUB_TYPE TEXT"
            : size is > 0 and <= 8191
                ? string.Create(CultureInfo.InvariantCulture, $"VARCHAR({size.Value})")
                : "VARCHAR(4000)";

    /// <inheritdoc />
    public override string RenderMultiRowInsertBody(
        IReadOnlyList<IReadOnlyList<(string ParameterName, Type ClrType)>> rows,
        ISqlContext context)
    {
        var sb = new StringBuilder(rows.Count * 64);
        var internalCtx = context as ISqlContextInternal;

        for (int r = 0; r < rows.Count; r++)
        {
            if (r > 0)
            {
                sb.Append(Environment.NewLine);
                sb.Append("UNION ALL");
                sb.Append(Environment.NewLine);
            }

            sb.Append("SELECT ");
            var row = rows[r];
            for (int c = 0; c < row.Count; c++)
            {
                if (c > 0) sb.Append(", ");
                var (paramName, clrType) = row[c];

                bool mapped = internalCtx is not null && internalCtx.TryGetParameter(paramName, out var qp)
                    ? TryGetSqlTypeName(in qp, out var fbType)
                    : TryGetSqlTypeName(clrType, null, null, null, out fbType);

                if (!mapped)
                {
                    throw new SqlDialectException(Kind.ToString(), "untyped multi-row INSERT parameter");
                }

                sb.Append("CAST(");
                sb.Append(paramName);
                sb.Append(" AS ");
                sb.Append(fbType);
                sb.Append(')');
            }

            sb.Append(" FROM RDB$DATABASE");
        }

        return sb.ToString();
    }

    /// <inheritdoc />
    public override string RenderFragment(ISqlFragment fragment, ISqlContext context)
    {
        if (fragment is SqlPagingFragment p) return $"OFFSET {p.Offset} ROWS FETCH NEXT {p.Limit} ROWS ONLY";
        if (fragment is SqlLockFragment) return string.Empty;

        if (fragment is SqlMultiTableUpdateFragment update && update.FromClause != null)
        {
            var target = update.Target.ToSql(context).Trim();
            var setClause = update.SetClause.ToSql(context).Trim();
            var fromClause = AsKeywordRegex().Replace(update.FromClause.ToSql(context).Trim(), "").Replace("  ", " ");
            var whereClause = update.WhereClause?.ToSql(context).Trim() ?? "1=1";

            return $"MERGE INTO {target}{Environment.NewLine}USING {fromClause}{Environment.NewLine}ON ({whereClause}){Environment.NewLine}WHEN MATCHED THEN UPDATE SET {setClause}";
        }

        if (fragment is SqlMultiTableDeleteFragment delete)
        {
            var targetDecl = delete.Target.ToSql(context).Trim();
            var fromClause = AsKeywordRegex().Replace(delete.FromClause.ToSql(context).Trim(), "").Replace("  ", " ");
            var whereClause = delete.WhereClause?.ToSql(context).Trim() ?? "1=1";
            var indent = new string(' ', context.Options.Value.IndentSize);

            return $"DELETE FROM {targetDecl}{Environment.NewLine}WHERE EXISTS ({Environment.NewLine}{indent}SELECT 1{Environment.NewLine}{indent}FROM {fromClause}{Environment.NewLine}{indent}WHERE {whereClause}{Environment.NewLine})";
        }

        return base.RenderFragment(fragment, context);
    }
}
