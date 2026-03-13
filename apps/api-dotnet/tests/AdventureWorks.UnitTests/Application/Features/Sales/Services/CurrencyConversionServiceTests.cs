using AdventureWorks.Application.Features.Sales.Services;
using AdventureWorks.Application.PersistenceContracts.Repositories.Sales;
using AdventureWorks.Domain.Entities.Sales;

namespace AdventureWorks.UnitTests.Application.Features.Sales.Services;

[ExcludeFromCodeCoverage]
public sealed class CurrencyConversionServiceTests : UnitTestBase
{
    private static readonly DateOnly RequestedDate = new(2026, 1, 1);
    private static readonly DateTime RateDate = new(2014, 5, 31);

    private readonly Mock<ICurrencyRateRepository> _mockRepository = new(MockBehavior.Strict);
    private readonly CurrencyConversionService _sut;

    public CurrencyConversionServiceTests()
    {
        _sut = new CurrencyConversionService(_mockRepository.Object);
    }

    [Fact]
    public async Task ConvertAsync_from_usd_multiplies_and_reports_the_rate_used()
    {
        SetupRate("EUR", 0.9962m);

        var result = await _sut.ConvertAsync(100m, "USD", "EUR", RequestedDate, TestContext.Current.CancellationToken);

        result.Should().BeEquivalentTo(new
        {
            Amount = 100m,
            From = "USD",
            To = "EUR",
            ConvertedAmount = 99.62m,
            Rate = 0.9962m,
            RateId = 12430,
            RateDate
        });
    }

    [Fact]
    public async Task ConvertAsync_to_usd_divides_by_the_rate_from_usd()
    {
        SetupRate("EUR", 0.8m);

        var result = await _sut.ConvertAsync(100m, "EUR", "USD", RequestedDate, TestContext.Current.CancellationToken);

        result!.ConvertedAmount.Should().Be(125m);
        result.Rate.Should().Be(0.8m);
    }

    [Theory]
    [InlineData("1.005", "1.01")]
    [InlineData("-1.005", "-1.01")]
    [InlineData("1.0049", "1.00")]
    public async Task ConvertAsync_rounds_half_away_from_zero(string amount, string expected)
    {
        SetupRate("EUR", 1m);

        var result = await _sut.ConvertAsync(
            decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture),
            "USD",
            "EUR",
            RequestedDate,
            TestContext.Current.CancellationToken);

        result!.ConvertedAmount.Should().Be(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData("USD")]
    [InlineData("EUR")]
    public async Task ConvertAsync_same_currency_converts_at_one_without_reading_a_rate(string code)
    {
        var result = await _sut.ConvertAsync(10.005m, code, code, RequestedDate, TestContext.Current.CancellationToken);

        result.Should().BeEquivalentTo(new
        {
            ConvertedAmount = 10.01m,
            Rate = 1m,
            RateId = (int?)null,
            RateDate = new DateTime(2026, 1, 1)
        });
    }

    [Fact]
    public async Task ConvertAsync_returns_null_when_no_rate_is_that_early()
    {
        _mockRepository
            .Setup(x => x.GetLatestRateAsync("USD", "EUR", RequestedDate, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CurrencyRate?)null);

        var result = await _sut.ConvertAsync(100m, "USD", "EUR", RequestedDate, TestContext.Current.CancellationToken);

        result.Should().BeNull();
    }

    [Fact]
    public async Task ConvertAsync_throws_when_neither_currency_is_usd()
    {
        var act = () => _sut.ConvertAsync(100m, "EUR", "GBP", RequestedDate, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    private void SetupRate(string toCurrencyCode, decimal endOfDayRate) =>
        _mockRepository
            .Setup(x => x.GetLatestRateAsync("USD", toCurrencyCode, RequestedDate, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CurrencyRate
            {
                CurrencyRateId = 12430,
                CurrencyRateDate = RateDate,
                EndOfDayRate = endOfDayRate
            });
}
