using System.Collections.Generic;
using SqlInterpol.Configuration;
using SqlInterpol.Pipeline;
using SqlInterpol.Segments;

namespace SqlInterpol.Dialects.PostgreSql;

/// <summary>
/// A structural rewriter for PostgreSQL that handles standard ON CONFLICT upsert syntax
/// and safely repositions deferred locking hints (FOR UPDATE / FOR SHARE).
/// </summary>
public class PostgreSqlSyntaxRewriter : SqlSyntaxRewriterBase
{
    /// <inheritdoc />
    protected override bool TryRewriteLock(SqlLockFragment lockFrag, IReadOnlyList<SqlSegment> segments, List<SqlSegment> rewritten, ref int i, ref SqlLockMode? deferredLock)
    {
        TrimTrailingLockWhitespace(rewritten);
        deferredLock = lockFrag.Mode;
        return true; 
    }

    /// <inheritdoc />
    protected override bool TryRewriteUpsert(SqlSegment segment, IReadOnlyList<SqlSegment> segments, List<SqlSegment> rewritten, ref int i)
    {
        return TryRewriteStandardOnConflict(segment, segments, rewritten, ref i);
    }

    /// <inheritdoc />
    protected override void ApplyDeferredTransforms(List<SqlSegment> rewritten, ISqlContext context, SqlLockMode? deferredLock)
    {
        if (deferredLock == SqlLockMode.Update) rewritten.Add(new SqlSegment(SqlSegmentType.Literal, "\nFOR UPDATE"));
        else if (deferredLock == SqlLockMode.Share) rewritten.Add(new SqlSegment(SqlSegmentType.Literal, "\nFOR SHARE"));
        
        base.ApplyDeferredTransforms(rewritten, context, deferredLock);
    }
}