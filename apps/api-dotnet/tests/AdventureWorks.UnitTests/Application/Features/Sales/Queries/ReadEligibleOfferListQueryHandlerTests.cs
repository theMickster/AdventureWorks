using AdventureWorks.Application.Features.Sales.Queries;
using AdventureWorks.Application.Features.Sales.Services;
using AdventureWorks.Application.Features.Sales.Validators;
using AdventureWorks.Models.Features.Sales;
using FluentValidation;

namespace AdventureWorks.UnitTests.Application.Features.Sales.Queries;

[ExcludeFromCodeCoverage]
public sealed class ReadEligibleOfferListQueryHandlerTests
{
    private readonly Mock<ISpecialOfferEligibilityService> _mockService = new();
    private readonly ReadEligibleOfferListQueryHandler _sut;

    public ReadEligibleOfferListQueryHandlerTests()
    {
        _sut = new ReadEligibleOfferListQueryHandler(_mockService.Object, new ReadEligibleOfferListQueryValidator());
    }

    [Fact]
    public void Constructor_rejects_null_dependencies()
    {
        using (new AssertionScope())
        {
            ((Action)(() => _ = new ReadEligibleOfferListQueryHandler(null!, new ReadEligibleOfferListQueryValidator())))
                .Should().Throw<ArgumentNullException>().WithParameterName("eligibilityService");
            ((Action)(() => _ = new ReadEligibleOfferListQueryHandler(_mockService.Object, null!)))
                .Should().Throw<ArgumentNullException>().WithParameterName("validator");
        }
    }

    [Fact]
    public async Task Handle_returns_the_offers_for_the_requested_date_and_quantity()
    {
        var asOf = new DateOnly(2013, 6, 15);
        IReadOnlyList<EligibleOfferModel> expected = [new() { SpecialOfferId = 2 }];
        _mockService
            .Setup(x => x.ListEligibleOffersAsync(707, 12, asOf, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var result = await _sut.Handle(
            new ReadEligibleOfferListQuery { ProductId = 707, AsOf = asOf, Quantity = 12 },
            TestContext.Current.CancellationToken);

        result.Should().BeSameAs(expected);
    }

    [Fact]
    public async Task Handle_uses_today_in_utc_and_a_quantity_of_one_by_default()
    {
        _mockService
            .Setup(x => x.ListEligibleOffersAsync(
                It.IsAny<int>(), It.IsAny<int>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        var before = DateOnly.FromDateTime(DateTime.UtcNow);

        await _sut.Handle(
            new ReadEligibleOfferListQuery { ProductId = 707 }, TestContext.Current.CancellationToken);

        var after = DateOnly.FromDateTime(DateTime.UtcNow);
        _mockService.Verify(x => x.ListEligibleOffersAsync(
            707,
            1,
            It.Is<DateOnly>(date => date == before || date == after),
            It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task Handle_throws_not_found_for_an_unknown_product()
    {
        var act = () => _sut.Handle(
            new ReadEligibleOfferListQuery { ProductId = 9999999 }, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<KeyNotFoundException>().WithMessage("*9999999*");
    }

    [Fact]
    public async Task Handle_rejects_an_invalid_query_before_reading()
    {
        var act = () => _sut.Handle(
            new ReadEligibleOfferListQuery { ProductId = 707, Quantity = 0 },
            TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<ValidationException>();
        _mockService.VerifyNoOtherCalls();
    }
}
