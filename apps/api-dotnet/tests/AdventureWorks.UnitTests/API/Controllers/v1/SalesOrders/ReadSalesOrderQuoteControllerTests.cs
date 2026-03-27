using AdventureWorks.API.Controllers.v1.SalesOrders;
using AdventureWorks.Application.Features.Sales.Queries;
using AdventureWorks.Models.Features.Sales;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace AdventureWorks.UnitTests.API.Controllers.v1.SalesOrders;

[ExcludeFromCodeCoverage]
public sealed class ReadSalesOrderQuoteControllerTests
{
    private readonly Mock<IMediator> _mockMediator = new();
    private readonly ReadSalesOrderQuoteController _sut;

    public ReadSalesOrderQuoteControllerTests()
    {
        _sut = new ReadSalesOrderQuoteController(_mockMediator.Object);
    }

    [Fact]
    public void Constructor_rejects_a_null_mediator()
    {
        var act = () => new ReadSalesOrderQuoteController(null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("mediator");
    }

    [Fact]
    public async Task QuoteAsync_sends_the_request_and_returns_the_quote()
    {
        var request = new SalesOrderQuoteRequestModel { CustomerId = 11000 };
        var expected = new SalesOrderQuoteModel { CustomerId = 11000 };
        _mockMediator
            .Setup(x => x.Send(
                It.Is<ReadSalesOrderQuoteQuery>(q => q.Model == request), TestContext.Current.CancellationToken))
            .ReturnsAsync(expected);

        var result = await _sut.QuoteAsync(request, TestContext.Current.CancellationToken);

        result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeSameAs(expected);
    }

    [Fact]
    public async Task QuoteAsync_missing_body_returns_bad_request()
    {
        var result = await _sut.QuoteAsync(null, TestContext.Current.CancellationToken);

        result.Should().BeOfType<BadRequestObjectResult>();
        _mockMediator.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task QuoteAsync_invalid_model_state_returns_bad_request()
    {
        _sut.ModelState.AddModelError("lines[0].quantity", "Could not convert string to integer: abc.");

        var result = await _sut.QuoteAsync(
            new SalesOrderQuoteRequestModel { CustomerId = 11000 }, TestContext.Current.CancellationToken);

        result.Should().BeOfType<BadRequestObjectResult>();
        _mockMediator.VerifyNoOtherCalls();
    }
}
