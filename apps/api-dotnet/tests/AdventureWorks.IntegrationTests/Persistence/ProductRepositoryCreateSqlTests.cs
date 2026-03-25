using AdventureWorks.Common.Constants;
using AdventureWorks.Connections;
using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.Infrastructure.Persistence.DbContexts;
using AdventureWorks.Infrastructure.Persistence.Repositories.Production;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace AdventureWorks.IntegrationTests.Persistence;

/// <summary>
/// Checks that SQL Server saves a new product and its offer row together, or neither. The InMemory provider
/// enforces no foreign keys and no transactions, so only SQL Server can show this.
/// Writes to the integration database and deletes its own rows afterwards.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class ProductRepositoryCreateSqlTests : IAsyncLifetime
{
    private const string SkipReason = "ConnectionStrings:AdventureWorks_Integration is not set.";
    private const int ForeignKeyViolationErrorNumber = 547;
    private const int MissingOfferId = int.MaxValue;

    private static readonly string? ConnectionString = new ConfigurationBuilder()
        .AddUserSecrets(typeof(ProductRepositoryCreateSqlTests).Assembly, optional: true)
        .AddEnvironmentVariables()
        .Build()
        .GetConnectionString(ConnectionNames.AdventureWorks_Integration);

    // Marks this test's rows, so it reads and deletes no others. Product.ProductNumber holds 25 characters.
    private readonly string _productNumber = $"T1076-{Guid.NewGuid():N}"[..25];

    public static bool IsConfigured => !string.IsNullOrWhiteSpace(ConnectionString);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public async ValueTask DisposeAsync()
    {
        if (!IsConfigured)
        {
            return;
        }

        await using var context = CreateContext();
        await context.Set<SpecialOfferProduct>()
            .Where(x => x.Product.ProductNumber == _productNumber)
            .ExecuteDeleteAsync(CancellationToken.None);
        await context.Products
            .Where(x => x.ProductNumber == _productNumber)
            .ExecuteDeleteAsync(CancellationToken.None);
    }

    [Fact(Skip = SkipReason, SkipUnless = nameof(IsConfigured))]
    public async Task AddAsync_saves_the_offer_row_with_the_generated_product_id()
    {
        var product = await AddProductAsync(SpecialOfferConstants.NoDiscount);

        await using var context = CreateContext();
        var offers = await context.Set<SpecialOfferProduct>()
            .AsNoTracking()
            .Where(x => x.Product.ProductNumber == _productNumber)
            .ToListAsync(TestContext.Current.CancellationToken);

        product.ProductId.Should().BePositive();
        var offer = offers.Should().ContainSingle().Subject;
        offer.ProductId.Should().Be(product.ProductId);
        offer.SpecialOfferId.Should().Be(SpecialOfferConstants.NoDiscount);
    }

    [Fact(Skip = SkipReason, SkipUnless = nameof(IsConfigured))]
    public async Task AddAsync_saves_no_product_when_the_offer_row_fails()
    {
        var act = () => AddProductAsync(MissingOfferId);

        (await act.Should().ThrowAsync<DbUpdateException>())
            .Which.InnerException.Should().BeOfType<SqlException>()
            .Which.Number.Should().Be(ForeignKeyViolationErrorNumber);

        await using var context = CreateContext();
        var saved = await context.Products
            .AnyAsync(x => x.ProductNumber == _productNumber, TestContext.Current.CancellationToken);

        saved.Should().BeFalse();
    }

    private async Task<Product> AddProductAsync(int specialOfferId)
    {
        var modifiedDate = new DateTime(2026, 1, 1);
        var product = new Product
        {
            Name = $"Story 1076 {_productNumber}",
            ProductNumber = _productNumber,
            SafetyStockLevel = 100,
            ReorderPoint = 75,
            StandardCost = 10m,
            ListPrice = 25m,
            SellStartDate = modifiedDate,
            Rowguid = Guid.NewGuid(),
            ModifiedDate = modifiedDate,
            SpecialOfferProducts =
            [
                new SpecialOfferProduct
                {
                    SpecialOfferId = specialOfferId,
                    Rowguid = Guid.NewGuid(),
                    ModifiedDate = modifiedDate
                }
            ]
        };

        await using var context = CreateContext();

        return await new ProductRepository(context).AddAsync(product, TestContext.Current.CancellationToken);
    }

    private static AdventureWorksDbContext CreateContext() => new(
        new DbContextOptionsBuilder<AdventureWorksDbContext>()
            .UseSqlServer(ConnectionString, sqlOptions => sqlOptions.UseNetTopologySuite())
            .Options);
}
