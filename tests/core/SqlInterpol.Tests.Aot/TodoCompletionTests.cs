using SqlInterpol.Configuration;
using SqlInterpol.Dialects;
using SqlInterpol.Schema;
using Xunit;

namespace SqlInterpol.Tests;

public class TodoCompletionTests
{
    [SqlTable("TodoOrders", "dbo")]
    public sealed class TodoOrder
    {
        public int Id { get; set; }
        public int TenantId { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    public sealed class TodoOrderUpdateDto
    {
        public int Id { get; set; }
        public int TenantId { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    public sealed class TodoOrderKeyDto
    {
        public int Id { get; set; }
        public int TenantId { get; set; }
    }

    private static readonly ISqlTemplate DirectReturnTemplate = CompileDirectReturnTemplate();

    private static ISqlTemplate CompileDirectReturnTemplate()
    {
        var db = SqlBuilder.PostgreSql();
        db.Entity<TodoOrder>(out var o);
#pragma warning disable SQLIG10
        return db.Template($"SELECT {o.Id}, {o.Name} FROM {o} WHERE {o.TenantId} = {7} AND {o.Name} = {Sql.Arg("Name")}");
#pragma warning restore SQLIG10
    }

    private bool ExpectAotInterception =>
        GetType().Assembly.GetName().Name!.EndsWith(".Aot", StringComparison.Ordinal);

    public static TheoryData<string> AllSixDialects =>
    [
        "SqlServer",
        "PostgreSql",
        "MySql",
        "SqLite",
        "Oracle",
        "Firebird"
    ];

    private static SqlBuilder CreateDialectBuilder(string dialectName) => dialectName switch
    {
        "SqlServer"  => SqlBuilder.SqlServer(),
        "PostgreSql" => SqlBuilder.PostgreSql(),
        "MySql"      => SqlBuilder.MySql(),
        "SqLite"     => SqlBuilder.SqLite(),
        "Oracle"     => SqlBuilder.Oracle(),
        "Firebird"   => SqlBuilder.Firebird(),
        _ => throw new ArgumentOutOfRangeException(nameof(dialectName), dialectName, null)
    };

    [Theory]
    [MemberData(nameof(AllSixDialects))]
    public void Upsert_HonorsCrossDialectSqlTranspilation_Toggle(string dialectName)
    {
        int id = 1;
        int tenantId = 10;
        string name = "Gadget";

        // 1. CrossDialectSqlTranspilation = false -> preserves ON CONFLICT ... DO UPDATE SET verbatim
        var dbDisabled = CreateDialectBuilder(dialectName);
        dbDisabled.Context.Options.CrossDialectSqlTranspilation = false;
        dbDisabled.Entity<TodoOrder>(out var oOff);

#pragma warning disable SQLIG10
        var disabledResult = dbDisabled.Append($$"""
            INSERT INTO {{oOff}} ({{oOff.Id}}, {{oOff.TenantId}}, {{oOff.Name}})
            VALUES ({{id}}, {{tenantId}}, {{name}})
            ON CONFLICT ({{oOff.Id}})
            DO UPDATE SET {{oOff.Name}} = {{name}}
            """).Build();
#pragma warning restore SQLIG10

        Assert.Contains("ON CONFLICT", disabledResult.Sql);
        Assert.Contains("DO UPDATE SET", disabledResult.Sql);
        Assert.DoesNotContain("MERGE", disabledResult.Sql);
        Assert.DoesNotContain("ON DUPLICATE KEY", disabledResult.Sql);
        Assert.Equal(4, disabledResult.Parameters.Count);

        // 2. CrossDialectSqlTranspilation = true -> transpiles to dialect-native UPSERT
        var dbEnabled = CreateDialectBuilder(dialectName);
        dbEnabled.Context.Options.CrossDialectSqlTranspilation = true;
        dbEnabled.Entity<TodoOrder>(out var oOn);

#pragma warning disable SQLIG10
        var enabledResult = dbEnabled.Append($$"""
            INSERT INTO {{oOn}} ({{oOn.Id}}, {{oOn.TenantId}}, {{oOn.Name}})
            VALUES ({{id}}, {{tenantId}}, {{name}})
            ON CONFLICT ({{oOn.Id}})
            DO UPDATE SET {{oOn.Name}} = {{name}}
            """).Build();
#pragma warning restore SQLIG10

        if (dialectName is "SqlServer" or "Oracle" or "Firebird")
        {
            Assert.Contains("MERGE INTO", enabledResult.Sql);
            Assert.DoesNotContain("ON CONFLICT", enabledResult.Sql);
        }
        else if (dialectName == "MySql")
        {
            Assert.Contains("ON DUPLICATE KEY UPDATE", enabledResult.Sql);
            Assert.DoesNotContain("ON CONFLICT", enabledResult.Sql);
        }
        else
        {
            Assert.Contains("ON CONFLICT", enabledResult.Sql);
            Assert.Contains("DO UPDATE SET", enabledResult.Sql);
        }
    }

    [Fact]
    public void NativeOperators_HonorCrossDialectSqlTranspilation_InAotAndJit()
    {
        var dbOff = SqlBuilder.SqlServer();
        dbOff.Context.Options.CrossDialectSqlTranspilation = false;
        dbOff.Entity<TodoOrder>(out var o1);
        var qOff = dbOff.Append($"SELECT {o1.Name} || '!' FROM {o1} WHERE {o1.Id} = {1} AND TRUE = FALSE").Build();

        Assert.Equal(ExpectAotInterception, dbOff.LastBuildWasAotIntercepted);
        Assert.Contains("||", qOff.Sql);
        Assert.Contains("TRUE = FALSE", qOff.Sql);

        var dbOn = SqlBuilder.SqlServer();
        dbOn.Context.Options.CrossDialectSqlTranspilation = true;
        dbOn.Entity<TodoOrder>(out var o2);
        var qOn = dbOn.Append($"SELECT {o2.Name} || '!' FROM {o2} WHERE {o2.Id} = {1} AND TRUE = FALSE").Build();

        Assert.Equal(ExpectAotInterception, dbOn.LastBuildWasAotIntercepted);
        Assert.DoesNotContain("||", qOn.Sql);
        Assert.Contains("1 = 0", qOn.Sql);
    }

    [Fact]
    public void Template_DirectReturnOverload_AppendLine_AndMissingArgGuard()
    {
        var db = SqlBuilder.PostgreSql();
        var result = db.AppendLine(DirectReturnTemplate, new { Name = "Anchor" }).Build();

        Assert.EndsWith(Environment.NewLine, result.Sql);
        Assert.Equal(2, result.Parameters.Count);
        Assert.Equal(7, result.Parameters[0].Value);
        Assert.Equal("Anchor", result.Parameters[1].Value);

        var badDb = SqlBuilder.PostgreSql();
        Assert.Throws<ArgumentException>(() =>
            badDb.Append(DirectReturnTemplate, new { WrongArg = "Anchor" }).Build());
    }

    [Fact]
    public void AppendCrud_EnumerableInsert_CompositeKeyUpdateAndDelete_WorkCleanly()
    {
        IEnumerable<TodoOrder> items = new List<TodoOrder>
        {
            new() { Id = 1, TenantId = 100, Name = "Alpha" },
            new() { Id = 2, TenantId = 100, Name = "Beta" }
        }.Select(static x => x);

        var insertDb = SqlBuilder.PostgreSql(new SqlInterpolOptions { CollectionLayout = SqlCollectionLayout.Vertical });
        insertDb.Entity<TodoOrder>(out var oi);
        var insertRes = insertDb.AppendInsert(oi, items).Build();
        Assert.Contains("INSERT INTO \"dbo\".\"TodoOrders\"", insertRes.Sql);
        Assert.Equal(6, insertRes.Parameters.Count);

        // Tuple composite key selector
        var updateDb = SqlBuilder.PostgreSql();
        updateDb.Entity<TodoOrder>(out var ou);
        var updateRes = updateDb.AppendUpdate(
            ou,
            (ou.Id, ou.TenantId),
            new TodoOrderUpdateDto { Id = 1, TenantId = 100, Name = "Updated" }).Build();
        Assert.Contains("SET \"Name\" = @p0", updateRes.Sql);
        Assert.Contains("WHERE \"Id\" = @p1 AND \"TenantId\" = @p2", updateRes.Sql);
        Assert.Equal(3, updateRes.Parameters.Count);

        // Anonymous-type composite key selector
        var deleteDb = SqlBuilder.SqlServer();
        deleteDb.Entity<TodoOrder>(out var od);
        var deleteRes = deleteDb.AppendDelete(
            od,
            new { od.Id, od.TenantId },
            new TodoOrderKeyDto { Id = 2, TenantId = 100 }).Build();
        Assert.Contains("DELETE FROM [dbo].[TodoOrders] WHERE [Id] = @p0 AND [TenantId] = @p1", deleteRes.Sql);
        Assert.Equal(2, deleteRes.Parameters.Count);
    }

    [Theory]
    [MemberData(nameof(AllSixDialects))]
    public void AppendUpsert_BatchedPayloads_RendersDialectSpecificBatch(string dialectName)
    {
        var db = CreateDialectBuilder(dialectName);
        db.Entity<TodoOrder>(out var o);

        var payloads = new[]
        {
            new TodoOrder { Id = 1, TenantId = 10, Name = "One" },
            new TodoOrder { Id = 2, TenantId = 20, Name = "Two" }
        };

        var result = db.AppendUpsert(o, o.Id, payloads).Build();

        Assert.False(string.IsNullOrWhiteSpace(result.Sql));
        Assert.True(result.Parameters.Count >= 6);

        if (dialectName == "Oracle")
        {
            Assert.Contains("BEGIN", result.Sql);
            Assert.Contains("MERGE INTO", result.Sql);
        }
        else if (dialectName == "Firebird")
        {
            Assert.Contains("EXECUTE BLOCK", result.Sql);
            Assert.Contains("MERGE INTO", result.Sql);
        }
        else if (dialectName == "SqlServer")
        {
            Assert.Contains("MERGE INTO", result.Sql);
        }
        else if (dialectName == "MySql")
        {
            Assert.Contains("ON DUPLICATE KEY UPDATE", result.Sql);
        }
        else
        {
            Assert.Contains("ON CONFLICT", result.Sql);
        }
    }

    [Fact]
    public void AppendUpsert_ThrowsSqlDialectException_WhenOnConflictUnsupported()
    {
        var db = new SqlBuilder(new AnsiDialect());
        db.Entity<TodoOrder>(out var o);

        Assert.Throws<SqlDialectException>(() =>
            db.AppendUpsert(o, o.Id, new TodoOrder { Id = 1, TenantId = 10, Name = "Unsupported" }).Build());
    }

    private static SqlQueryResult HelperBindOutputOnce(SqlBuilder db, SqlQueryOutputParameter<int> handle) =>
        db.Append($"SELECT {handle}").Build();

    [Fact]
    public void OutputParameter_RuntimeGuard_FailsFastOnCrossMethodReuse_AndAllowsTransientRetryOfBuiltQuery()
    {
        var db = SqlBuilder.PostgreSql();
        var outHandle = db.ParameterOut<int>();

        _ = HelperBindOutputOnce(db, outHandle);
        Assert.Throws<InvalidOperationException>(() => HelperBindOutputOnce(db, outHandle));

        var tplOut = db.ParameterOut<int>();
#pragma warning disable SQLIA07, SQLIA08
        Assert.Throws<InvalidOperationException>(() => db.Template($"SELECT {tplOut}"));
#pragma warning restore SQLIA07, SQLIA08

        // Already-built SqlQueryResult remains safe to re-execute on transient database retries
        var retryDb = SqlBuilder.SqlServer();
        var inOutAmount = retryDb.ParameterInOut(100.00m, precision: 18, scale: 2);
        var retryQuery = retryDb.Append($"CALL adjust_balance({inOutAmount})").Build();

        Assert.Single(retryQuery.Parameters);
        Assert.Equal(100.00m, retryQuery.Parameters[0].Value);

        retryQuery.Parameters[0].SetOutputValue(125.50m);
        Assert.Equal(125.50m, inOutAmount.Value);
        Assert.Equal(100.00m, retryQuery.Parameters[0].Value);
    }

    [SqlInterpol.Schema.SqlTable("Products")]
    private sealed class ProjectionProduct
    {
        public int Id { get; set; }

        [SqlInterpol.Schema.SqlColumn("PROD_NAME")]
        public string Name { get; set; } = string.Empty;

        public decimal Price { get; set; }
    }

    private sealed class ProjectionSummaryDto
    {
        public int ProductId { get; set; }
        public string DisplayName { get; set; } = string.Empty;
    }

    [Fact]
    public void ContextAwareAsAliasing_AndRenderModifiers_RenderValidSql()
    {
        var db = SqlBuilder.PostgreSql();
        db.Entity<ProjectionProduct>(out var p)
          .Entity<ProjectionSummaryDto>(out var dto);

        var query = db.Append($"""
            SELECT {p.Id} AS {dto.ProductId}, {p.Name} AS {p.Name}, {p.Name} AS {dto.DisplayName}
            FROM {p}
            """).Build();

        Assert.Contains("\"Products\".\"Id\" AS \"ProductId\"", query.Sql, StringComparison.Ordinal);
        Assert.Contains("\"Products\".\"PROD_NAME\" AS \"Name\"", query.Sql, StringComparison.Ordinal);
        Assert.Contains("\"Products\".\"PROD_NAME\" AS \"DisplayName\"", query.Sql, StringComparison.Ordinal);
        Assert.DoesNotContain("AS \"Products\".", query.Sql, StringComparison.Ordinal);

        db.Clear();
        var update = db.Append($"UPDATE {p} SET {p.Price:col} = {19.99m} WHERE {p.Id} = {1}").Build();
        Assert.Contains("SET \"Price\" = @p0", update.Sql, StringComparison.Ordinal);

        db.Clear();
        var fluentUpdate = db.Append($"UPDATE {p} SET {p.Price.AsColumn()} = {29.99m} WHERE {p.Id} = {1}").Build();
        Assert.Contains("SET \"Price\" = @p0", fluentUpdate.Sql, StringComparison.Ordinal);
    }

    // --- BEGIN README EXAMPLES TEST ---
    [SqlInterpol.Schema.SqlTable("Products")]
    private sealed class ReadmeProduct
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int CategoryId { get; set; }
        public bool IsActive { get; set; }
    }

    [SqlInterpol.Schema.SqlTable("Categories")]
    private sealed class ReadmeCategory
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    private sealed class ReadmeProductDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string CategoryName { get; set; } = string.Empty;
    }

    private sealed class CreateProductDto
    {
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
    }

    [Fact]
    public void ReadmeExamples_RenderExpectedPostgreSql()
    {
        decimal minPrice = 50m;
        var db = SqlBuilder.PostgreSql();

        db.Entity<ReadmeProduct>(out var p)
          .Entity<ReadmeCategory>(out var c)
          .Entity<ReadmeProductDto>(out var dto);

        var quickStart = db.Append($"""
            -- We can use standard SQL comments anywhere!
            SELECT
                {p.Id},
                {p.Name},
                {p.Price},
                {c.Name} AS {dto.CategoryName}
            FROM {p} AS prod
            JOIN {c} AS cat
                ON {p.CategoryId} = {c.Id}
            WHERE {p.IsActive} = {true}
                AND {p.Price} > {minPrice} /* minPrice is parameterized */
            ORDER BY {p.Name}
            """).Build();

        Assert.Equal("-- We can use standard SQL comments anywhere!\nSELECT\n    \"prod\".\"Id\",\n    \"prod\".\"Name\",\n    \"prod\".\"Price\",\n    \"cat\".\"Name\" AS \"CategoryName\"\nFROM \"Products\" AS \"prod\"\nJOIN \"Categories\" AS \"cat\"\n    ON \"prod\".\"CategoryId\" = \"cat\".\"Id\"\nWHERE \"prod\".\"IsActive\" = @p0\n    AND \"prod\".\"Price\" > @p1 /* minPrice is parameterized */\nORDER BY \"prod\".\"Name\"", quickStart.Sql.Replace("\r\n", "\n").Trim());
        Assert.Equal(2, quickStart.Parameters.Count);

        var insertDb = SqlBuilder.PostgreSql();
        insertDb.Entity<ReadmeProduct>(out var pIns);
        var newProduct = new CreateProductDto { Name = "Mechanical Keyboard", Price = 120m };
        var insertQuery = insertDb.AppendInsert(pIns, newProduct).Build();

        Assert.Equal("INSERT INTO \"Products\" (\"Name\", \"Price\")\nVALUES (@p0, @p1)", insertQuery.Sql.Replace("\r\n", "\n").Trim());
        Assert.Equal(2, insertQuery.Parameters.Count);
    }
    // --- END README EXAMPLES TEST ---
}
