using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.Infrastructure.Persistence.Repositories.Production;
using AdventureWorks.UnitTests.Setup;
using Microsoft.EntityFrameworkCore;

namespace AdventureWorks.UnitTests.Persistence.Repositories.Production;

[ExcludeFromCodeCoverage]
public sealed class ProductRepositoryListByIdsTests : PersistenceUnitTestBase
{
    private readonly ProductRepository _sut;

    public ProductRepositoryListByIdsTests()
    {
        _sut = new ProductRepository(DbContext);
        DbContext.Products.AddRange(
            new Product { ProductId = 1, Name = "One" },
            new Product { ProductId = 2, Name = "Two" },
            new Product { ProductId = 3, Name = "Three" });
        DbContext.SaveChanges();
        DbContext.ChangeTracker.Clear();
    }

    [Fact]
    public async Task ListByIdsAsync_returns_only_the_products_that_exist_among_the_ids()
    {
        var result = await _sut.ListByIdsAsync([1, 3, 99], TestContext.Current.CancellationToken);

        result.Select(x => x.ProductId).Should().BeEquivalentTo([1, 3]);
    }

    [Fact]
    public async Task ListByIdsAsync_does_not_track_the_products()
    {
        await _sut.ListByIdsAsync([1, 2], TestContext.Current.CancellationToken);

        DbContext.ChangeTracker.Entries().Should().BeEmpty();
    }

    [Fact]
    public async Task ListByIdsAsync_rejects_null_ids()
    {
        var act = () => _sut.ListByIdsAsync(null!, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("productIds");
    }
}
