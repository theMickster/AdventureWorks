using AdventureWorks.API.Controllers.v1.Products;
using AdventureWorks.Application.Features.Sales.Queries;
using AdventureWorks.Models.Features.Sales;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace AdventureWorks.UnitTests.API.Controllers.v1.Products;

[ExcludeFromCodeCoverage]
public sealed class ReadProductEligibleOffersControllerTests
{
    private readonly Mock<IMediator> _mockMediator = new();
    private readonly ReadProductEligibleOffersController _sut;

    public ReadProductEligibleOffersControllerTests()
    {
        _sut = new ReadProductEligibleOffersController(_mockMediator.Object);
    }

    [Fact]
    public void Constructor_rejects_a_null_mediator()
    {
        var act = () => new ReadProductEligibleOffersController(null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("mediator");
    }

    [Fact]
    public async Task GetEligibleOffersAsync_sends_the_parsed_values_and_returns_the_offers()
    {
        IReadOnlyList<EligibleOfferModel> expected = [new() { SpecialOfferId = 2 }];
        _mockMediator
            .Setup(x => x.Send(
                It.Is<ReadEligibleOfferListQuery>(q =>
                    q.ProductId == 707 && q.AsOf == new DateOnly(2013, 6, 15) && q.Quantity == 12),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var result = await _sut.GetEligibleOffersAsync(707, "2013-06-15", 12, TestContext.Current.CancellationToken);

        result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeSameAs(expected);
    }

    [Fact]
    public async Task GetEligibleOffersAsync_leaves_the_date_empty_and_the_quantity_one_when_omitted()
    {
        await _sut.GetEligibleOffersAsync(707, null, cancellationToken: TestContext.Current.CancellationToken);

        _mockMediator.Verify(x => x.Send(
            It.Is<ReadEligibleOfferListQuery>(q => q.AsOf == null && q.Quantity == 1),
            It.IsAny<CancellationToken>()));
    }

    [Theory]
    [InlineData("06/15/2013")]
    [InlineData("2013-06-15T10:00:00")]
    [InlineData("2013-02-30")]
    public async Task GetEligibleOffersAsync_unreadable_date_returns_bad_request(string asOf)
    {
        var result = await _sut.GetEligibleOffersAsync(
            707, asOf, cancellationToken: TestContext.Current.CancellationToken);

        result.Should().BeOfType<BadRequestObjectResult>();
        _mockMediator.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetEligibleOffersAsync_invalid_model_state_returns_bad_request()
    {
        _sut.ModelState.AddModelError("quantity", "The value 'abc' is not valid.");

        var result = await _sut.GetEligibleOffersAsync(
            707, null, cancellationToken: TestContext.Current.CancellationToken);

        result.Should().BeOfType<BadRequestObjectResult>();
        _mockMediator.VerifyNoOtherCalls();
    }
}
