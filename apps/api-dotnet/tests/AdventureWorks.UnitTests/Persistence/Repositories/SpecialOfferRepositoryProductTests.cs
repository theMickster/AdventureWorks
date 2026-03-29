using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace AdventureWorks.UnitTests.Persistence.Repositories;

[ExcludeFromCodeCoverage]
public sealed class SpecialOfferRepositoryProductTests : PersistenceUnitTestBase
{
    private const int OfferId = 7;
    private const int OtherOfferId = 8;
    private const int ProductId = 707;
    private const int OtherProductId = 708;
    private const int UnassignedProductId = 709;

    private readonly SpecialOfferRepository _sut;

    public SpecialOfferRepositoryProductTests()
    {
        _sut = new SpecialOfferRepository(DbContext);

        DbContext.Set<SpecialOfferProduct>().AddRange(
            new SpecialOfferProduct { SpecialOfferId = OfferId, ProductId = ProductId },
            new SpecialOfferProduct { SpecialOfferId = OtherOfferId, ProductId = OtherProductId });
        DbContext.Set<SalesOrderDetail>().Add(
            new SalesOrderDetail
            {
                SalesOrderId = 1,
                SalesOrderDetailId = 1,
                SpecialOfferId = OfferId,
                ProductId = ProductId
            });
        DbContext.SaveChanges();
        DbContext.ChangeTracker.Clear();
    }

    [Fact]
    public async Task ListAssignedProductIdsAsync_returns_only_the_products_assigned_to_the_offer()
    {
        var result = await _sut.ListAssignedProductIdsAsync(
            OfferId, [ProductId, OtherProductId, UnassignedProductId], TestContext.Current.CancellationToken);

        result.Should().Equal(ProductId);
    }

    [Fact]
    public async Task GetProductAsync_returns_the_pair()
    {
        var result = await _sut.GetProductAsync(OfferId, ProductId, TestContext.Current.CancellationToken);

        result.Should().NotBeNull();
        result!.SpecialOfferId.Should().Be(OfferId);
        result.ProductId.Should().Be(ProductId);
    }

    [Theory]
    [InlineData(OfferId, OtherProductId)]
    [InlineData(OtherOfferId, ProductId)]
    public async Task GetProductAsync_pair_not_assigned_returns_null(int specialOfferId, int productId)
    {
        var result = await _sut.GetProductAsync(specialOfferId, productId, TestContext.Current.CancellationToken);

        result.Should().BeNull();
    }

    [Theory]
    [InlineData(OfferId, ProductId, true)]
    [InlineData(OfferId, OtherProductId, false)]
    [InlineData(OtherOfferId, ProductId, false)]
    public async Task HasOrderLinesAsync_matches_both_the_offer_and_the_product(
        int specialOfferId,
        int productId,
        bool expected)
    {
        var result = await _sut.HasOrderLinesAsync(specialOfferId, productId, TestContext.Current.CancellationToken);

        result.Should().Be(expected);
    }

    [Fact]
    public async Task AddProductsAsync_saves_every_pair()
    {
        await _sut.AddProductsAsync(
            [
                new SpecialOfferProduct { SpecialOfferId = OfferId, ProductId = OtherProductId },
                new SpecialOfferProduct { SpecialOfferId = OfferId, ProductId = UnassignedProductId }
            ],
            TestContext.Current.CancellationToken);

        var assigned = await _sut.ListAssignedProductIdsAsync(
            OfferId, [ProductId, OtherProductId, UnassignedProductId], TestContext.Current.CancellationToken);
        assigned.Should().BeEquivalentTo([ProductId, OtherProductId, UnassignedProductId]);
    }

    [Fact]
    public async Task RemoveProductAsync_removes_only_that_pair()
    {
        var pair = await _sut.GetProductAsync(OfferId, ProductId, TestContext.Current.CancellationToken);

        await _sut.RemoveProductAsync(pair!, TestContext.Current.CancellationToken);

        var remaining = await DbContext.Set<SpecialOfferProduct>()
            .AsNoTracking()
            .ToListAsync(TestContext.Current.CancellationToken);
        remaining.Should().ContainSingle().Which.SpecialOfferId.Should().Be(OtherOfferId);
    }
}
