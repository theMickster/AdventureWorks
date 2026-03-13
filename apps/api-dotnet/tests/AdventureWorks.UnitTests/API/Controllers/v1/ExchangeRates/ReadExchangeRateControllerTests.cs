using AdventureWorks.API.Controllers.v1.ExchangeRates;
using AdventureWorks.Application.Features.Sales.Queries;
using AdventureWorks.Models.Features.Sales;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace AdventureWorks.UnitTests.API.Controllers.v1.ExchangeRates;

[ExcludeFromCodeCoverage]
public sealed class ReadExchangeRateControllerTests
{
    private readonly Mock<IMediator> _mockMediator = new();
    private readonly ReadExchangeRateController _sut;

    public ReadExchangeRateControllerTests()
    {
        _sut = new ReadExchangeRateController(_mockMediator.Object);
    }

    [Fact]
    public async Task GetHistoryAsync_sends_normalized_codes_and_parsed_dates()
    {
        ReadExchangeRateListQuery? sent = null;
        _mockMediator
            .Setup(x => x.Send(It.IsAny<ReadExchangeRateListQuery>(), It.IsAny<CancellationToken>()))
            .Callback<IRequest<ExchangeRateSearchResultModel>, CancellationToken>(
                (query, _) => sent = (ReadExchangeRateListQuery)query)
            .ReturnsAsync(new ExchangeRateSearchResultModel());

        var result = await _sut.GetHistoryAsync(" usd ", "eur", "2013-01-01", "2013-01-31", 2, 10,
            TestContext.Current.CancellationToken);

        result.Should().BeOfType<OkObjectResult>();
        sent!.Parameters.Should().BeEquivalentTo(new
        {
            From = "USD",
            To = "EUR",
            StartDate = new DateOnly(2013, 1, 1),
            EndDate = new DateOnly(2013, 1, 31),
            PageNumber = 2,
            PageSize = 10
        });
    }

    [Fact]
    public async Task GetHistoryAsync_unreadable_date_returns_bad_request()
    {
        var result = await _sut.GetHistoryAsync("USD", "EUR", "01/01/2013", null,
            cancellationToken: TestContext.Current.CancellationToken);

        result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task GetConversionAsync_sends_normalized_codes_and_the_parsed_date()
    {
        ConvertCurrencyQuery? sent = null;
        _mockMediator
            .Setup(x => x.Send(It.IsAny<ConvertCurrencyQuery>(), It.IsAny<CancellationToken>()))
            .Callback<IRequest<CurrencyConversionModel>, CancellationToken>(
                (query, _) => sent = (ConvertCurrencyQuery)query)
            .ReturnsAsync(new CurrencyConversionModel());

        var result = await _sut.GetConversionAsync(100m, "usd", "eur ", "2014-05-31",
            TestContext.Current.CancellationToken);

        result.Should().BeOfType<OkObjectResult>();
        sent.Should().BeEquivalentTo(new
        {
            Amount = 100m,
            From = "USD",
            To = "EUR",
            Date = new DateOnly(2014, 5, 31)
        });
    }

    [Fact]
    public async Task GetConversionAsync_unreadable_date_returns_bad_request()
    {
        var result = await _sut.GetConversionAsync(100m, "USD", "EUR", "2014-05-31T10:00:00",
            TestContext.Current.CancellationToken);

        result.Should().BeOfType<BadRequestObjectResult>();
    }
}
