using SqlInterpol.Configuration;
using SqlInterpol.Dialects;

namespace SqlInterpol.Extensibility.Dialects;

[SqlDialect(
    OpenQuote = _openQuote,
    CloseQuote = _closeQuote,
    SupportedFeatures = [
        SqlFeature.MultiTableDelete, SqlFeature.UpdatableInlineViews, SqlFeature.Schemas,
        SqlFeature.TrailingStatementSemicolon, SqlFeature.UntypedSelectParameters, SqlFeature.MultiRowInsertValues,
        SqlFeature.Intersect, SqlFeature.Except
    ])]
public class CustomDbSqlDialect : SqlDialectBase
{
    private const string _openQuote = "<<";
    private const string _closeQuote = ">>";

    public override string ParameterPrefix => "!!"; 
    public override string OpenQuote => _openQuote; 
    public override string CloseQuote => _closeQuote;
    
    public override SqlInterpol.Dialects.SqlDialectKind Kind => 
#if CSHARP14_EXTENSION_TYPES
        SqlDialectKind.CustomDb;
#else
        Dialects.SqlDialectKind.CustomDb;
#endif

    public override IReadOnlySet<SqlFeature> SupportedFeatures { get; } = new HashSet<SqlFeature>
    {
        SqlFeature.MultiTableDelete,
        SqlFeature.UpdatableInlineViews,
        SqlFeature.Schemas,
        SqlFeature.TrailingStatementSemicolon,
        SqlFeature.UntypedSelectParameters,
        SqlFeature.MultiRowInsertValues,
        SqlFeature.Intersect,
        SqlFeature.Except
    };

    public override SqlInterpolOptions GetDefaultOptions() => new() { ParameterIndexStart = 100 };
}