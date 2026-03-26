using AdventureWorks.Application.Features.Sales.Services;
using AdventureWorks.Application.PersistenceContracts.Repositories;
using AdventureWorks.Application.PersistenceContracts.Repositories.Production;
using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.Models.Features.Sales;

namespace AdventureWorks.UnitTests.Application.Features.Sales.Services;

[ExcludeFromCodeCoverage]
public sealed class SpecialOfferEligibilityServiceTests : UnitTestBase
{
    private const int ProductId = 707;
    private const int Quantity = 12;

    private static readonly DateOnly AsOf = new(2013, 6, 15);

    private readonly Mock<ISpecialOfferRepository> _mockOfferRepository = new();
    private readonly Mock<IProductRepository> _mockProductRepository = new();
    private readonly SpecialOfferEligibilityService _sut;

    public SpecialOfferEligibilityServiceTests()
    {
        _sut = new SpecialOfferEligibilityService(
            SharedMapper, _mockOfferRepository.Object, _mockProductRepository.Object);
    }

    [Fact]
    public void Constructor_rejects_null_dependencies()
    {
        using (new AssertionScope())
        {
            ((Action)(() => _ = new SpecialOfferEligibilityService(
                    null!, _mockOfferRepository.Object, _mockProductRepository.Object)))
                .Should().Throw<ArgumentNullException>().WithParameterName("mapper");
            ((Action)(() => _ = new SpecialOfferEligibilityService(
                    SharedMapper, null!, _mockProductRepository.Object)))
                .Should().Throw<ArgumentNullException>().WithParameterName("specialOfferRepository");
            ((Action)(() => _ = new SpecialOfferEligibilityService(
                    SharedMapper, _mockOfferRepository.Object, null!)))
                .Should().Throw<ArgumentNullException>().WithParameterName("productRepository");
        }
    }

    [Fact]
    public async Task ListEligibleOffersAsync_maps_the_offers_in_repository_order()
    {
        var volume = new SpecialOffer
        {
            SpecialOfferId = 2,
            Description = "Volume Discount 11 to 14",
            DiscountPct = 0.02m,
            Type = "Volume Discount",
            Category = "Reseller",
            MinQty = 11,
            MaxQty = 14,
            StartDate = new DateTime(2011, 5, 31),
            EndDate = new DateTime(2014, 5, 30)
        };
        SetupOffers(new SpecialOffer { SpecialOfferId = 11, DiscountPct = 0.15m }, volume);

        var result = await ListAsync();

        using (new AssertionScope())
        {
            result!.Select(x => x.SpecialOfferId).Should().Equal(11, 2);
            result![1].Should().BeEquivalentTo(new
            {
                SpecialOfferId = 2,
                Description = "Volume Discount 11 to 14",
                DiscountPct = 0.02m,
                Type = "Volume Discount",
                Category = "Reseller",
                MinQty = 11,
                MaxQty = (int?)14,
                StartDate = new DateTime(2011, 5, 31),
                EndDate = new DateTime(2014, 5, 30)
            });
        }

        _mockProductRepository.Verify(
            x => x.ExistsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ListEligibleOffersAsync_returns_an_empty_list_when_no_offer_applies()
    {
        SetupOffers();
        _mockProductRepository
            .Setup(x => x.ExistsAsync(ProductId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await ListAsync();

        result.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public async Task ListEligibleOffersAsync_returns_null_for_an_unknown_product()
    {
        SetupOffers();

        var result = await ListAsync();

        result.Should().BeNull();
    }

    private Task<IReadOnlyList<EligibleOfferModel>?> ListAsync() =>
        _sut.ListEligibleOffersAsync(ProductId, Quantity, AsOf, TestContext.Current.CancellationToken);

    private void SetupOffers(params SpecialOffer[] offers) =>
        _mockOfferRepository
            .Setup(x => x.ListEligibleAsync(ProductId, Quantity, AsOf, It.IsAny<CancellationToken>()))
            .ReturnsAsync(offers);
}
