using System.Data;
using SqlInterpol.Configuration;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.Testing.Specifications;

[SqlTestSuite(typeof(IInsertTestSuite))]
public abstract partial class InsertTestSuite
{
    [SqlGeneratorIgnore]
    public abstract SqlBuilder CreateBuilder(SqlInterpolOptions? options = null);

    [SqlTest(nameof(IInsertTestSuite.InsertData))]
    public void Insert_WithImplicitSyntax(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        var newProduct = new { Name = "Test Product", CategoryId = 5, Price = 19.99m };

        testCase.Act(() =>
        {
            db.Entity<Product>(out var p);
            return db.Append($$"""
            INSERT INTO {{p}}
            {{newProduct}}
            """).Build();
        });

        testCase.Assert();
        db.AssertAotIntercepted();
    }

    [SqlTest(nameof(IInsertTestSuite.InsertData))]
    public void Insert_WithExplicitValuesKeyword(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        var newProduct = new { Name = "Test Product", CategoryId = 5, Price = 19.99m };

        testCase.Act(() =>
        {
            db.Entity<Product>(out var p);
            return db.Append($$"""
            INSERT INTO {{p}}
            VALUES {{newProduct}}
            """).Build();
        });

        testCase.Assert();
        db.AssertAotIntercepted();
    }

    [SqlTest(nameof(IInsertTestSuite.ManualInsertData))]
    public void Insert_PureManual(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        var status = "Manual";
        var total = 100.00m;

        testCase.Act(() =>
        {
            db.Entity<OrderModel>(out var o);
            return db.Append($$"""
            INSERT INTO {{o}}
            ({{o.Status}}, {{o.Total}})
            VALUES ({{status}}, {{total}})
            """).Build();
        });

        testCase.Assert();
        db.AssertAotIntercepted();
    }

    [SqlTest(nameof(IInsertTestSuite.BulkInsertData))]
    public void Insert_BulkImplicitSyntax(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        var products = new[]
        {
            new { Name = "Prod1", CategoryId = 1, Price = 10m },
            new { Name = "Prod2", CategoryId = 2, Price = 20m }
        };

        testCase.Act(() =>
        {
            db.Entity<Product>(out var p);
            return db.Append($$"""
            INSERT INTO {{p}} VALUES {{products}}
            """).Build();
        });

        testCase.Assert();
        db.AssertAotIntercepted();
    }

    [SqlTest(nameof(IInsertTestSuite.ReturningSingleData))]
    public void Insert_ReturningSingleColumn(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        var newProduct = new { Name = "Test Product", CategoryId = 5, Price = 19.99m };
        SqlQueryResult? result = null;

        testCase.Act(() =>
        {
            db.Entity<Product>(out var p);

#pragma warning disable SQLIG10 // RETURNING clause forces JIT fallback
            result = db.Append($$"""
            INSERT INTO {{p}} {{newProduct}}
            RETURNING {{p.Id}}
            """).Build();
            return result;
#pragma warning restore SQLIG10
        });

        testCase.Assert();

        if (result is not null)
        {
            if (db.Context.Dialect.SupportedFeatures.Contains(SqlFeature.ReturningInto))
            {
                Assert.Equal(4, result.Parameters.Count);
                ref readonly var outId = ref result.Parameters[3];
                Assert.Equal(ParameterDirection.Output, outId.Direction);
                Assert.Equal(typeof(int), outId.ClrType);
                Assert.Equal("Id", outId.SourceColumn);
                Assert.Null(outId.Size);
            }
            else
            {
                Assert.All(result.Parameters, p => Assert.False(p.IsOutput));
            }
        }
    }

    [SqlTest(nameof(IInsertTestSuite.ReturningMultipleData))]
    public void Insert_ReturningMultipleColumns(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        var newProduct = new { Name = "Test Product", CategoryId = 5, Price = 19.99m };
        SqlQueryResult? result = null;

        testCase.Act(() =>
        {
            db.Entity<Product>(out var p);

#pragma warning disable SQLIG10 // RETURNING clause forces JIT fallback
            result = db.Append($$"""
            INSERT INTO {{p}} {{newProduct}}
            RETURNING {{p.Id}}, {{p.Name}}
            """).Build();
            return result;
#pragma warning restore SQLIG10
        });

        testCase.Assert();

        if (result is not null)
        {
            if (db.Context.Dialect.SupportedFeatures.Contains(SqlFeature.ReturningInto))
            {
                Assert.Equal(5, result.Parameters.Count);

                ref readonly var outId = ref result.Parameters[3];
                Assert.Equal(ParameterDirection.Output, outId.Direction);
                Assert.Equal(typeof(int), outId.ClrType);
                Assert.Equal("Id", outId.SourceColumn);
                Assert.Null(outId.Size);

                ref readonly var outName = ref result.Parameters[4];
                Assert.Equal(ParameterDirection.Output, outName.Direction);
                Assert.Equal(typeof(string), outName.ClrType);
                Assert.Equal("PROD_NAME", outName.SourceColumn);
                Assert.Equal(4000, outName.Size);
            }
            else
            {
                Assert.All(result.Parameters, p => Assert.False(p.IsOutput));
            }
        }
    }

    [SqlTest(nameof(IInsertTestSuite.InsertWithIgnoreData))]
    public void Insert_WithIgnoredProperty(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        var product = new ProductWithIgnoreModel { Id = 1, Name = "Gadget", RuntimeCacheToken = "OmitThisColumn" };

        testCase.Act(() =>
        {
            db.Entity<ProductWithIgnoreModel>(out var p);
            return db.Append($$"""
            INSERT INTO {{p}} {{product}}
            """).Build();
        });

        testCase.Assert();
        db.AssertAotIntercepted();
    }

    [SqlTest(nameof(IInsertTestSuite.InsertComplexData))]
    public void Insert_RespectsEnumFormats_AndIgnoresComplexTypes(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        db.Context.Options.EnumFormat = SqlEnumFormat.Integer;

        var product = new ComplexProduct
        {
            Id = 42,
            Name = "Mechanical Keyboard",
            Status = ProductStatus.Available,
            Category = ProductCategoryType.Electronics,
            Supplier = new Supplier { Id = 99, Name = "TechCorp" }
        };

        testCase.Act(() =>
        {
            db.Entity<ComplexProduct>(out var p);
            return db.Append($$"""
            INSERT INTO {{p}}
            VALUES {{product}};
            """).Build();
        });

        testCase.Assert();
        db.AssertAotIntercepted();
    }
}
