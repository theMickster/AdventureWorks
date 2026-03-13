using AdventureWorks.Common.Filtering;
using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.Infrastructure.Persistence.Repositories.Sales;

namespace AdventureWorks.UnitTests.Persistence.Repositories.Sales;

[ExcludeFromCodeCoverage]
public sealed class CurrencyRateRepositoryTests : PersistenceUnitTestBase
{
    private readonly CurrencyRateRepository _sut;

    public CurrencyRateRepositoryTests()
    {
        _sut = new CurrencyRateRepository(DbContext);

        DbContext.CurrencyRates.AddRange(
            Rate(1, "EUR", new DateTime(2014, 1, 1)),
            Rate(2, "EUR", new DateTime(2014, 1, 2)),
            Rate(3, "EUR", new DateTime(2014, 1, 3)),
            Rate(4, "GBP", new DateTime(2014, 1, 4)));
        DbContext.SaveChanges();
    }

    [Fact]
    public async Task SearchRatesAsync_returns_the_pair_newest_first()
    {
        var (results, totalCount) = await _sut.SearchRatesAsync(
            new ExchangeRateParameter { From = "USD", To = "EUR" }, TestContext.Current.CancellationToken);

        totalCount.Should().Be(3);
        results.Select(x => x.RateId).Should().Equal(3, 2, 1);
        results[0].Should().BeEquivalentTo(new
        {
            RateId = 3,
            RateDate = new DateTime(2014, 1, 3),
            AverageRate = 0.9m,
            EndOfDayRate = 0.8m
        });
    }

    [Fact]
    public async Task SearchRatesAsync_includes_both_ends_of_the_date_range()
    {
        var parameters = new ExchangeRateParameter
        {
            From = "USD",
            To = "EUR",
            StartDate = new DateOnly(2014, 1, 2),
            EndDate = new DateOnly(2014, 1, 3)
        };

        var (results, totalCount) = await _sut.SearchRatesAsync(parameters, TestContext.Current.CancellationToken);

        totalCount.Should().Be(2);
        results.Select(x => x.RateId).Should().Equal(3, 2);
    }

    [Fact]
    public async Task SearchRatesAsync_returns_the_requested_page_and_the_total()
    {
        var parameters = new ExchangeRateParameter { From = "USD", To = "EUR", PageNumber = 2, PageSize = 2 };

        var (results, totalCount) = await _sut.SearchRatesAsync(parameters, TestContext.Current.CancellationToken);

        totalCount.Should().Be(3);
        results.Select(x => x.RateId).Should().Equal(1);
    }

    [Theory]
    [InlineData(2, 2)]
    [InlineData(30, 3)]
    public async Task GetLatestRateAsync_returns_the_latest_rate_on_or_before_the_date(int day, int expectedId)
    {
        var rate = await _sut.GetLatestRateAsync(
            "USD", "EUR", new DateOnly(2014, 1, day), TestContext.Current.CancellationToken);

        rate!.CurrencyRateId.Should().Be(expectedId);
    }

    [Fact]
    public async Task GetLatestRateAsync_returns_null_before_the_first_rate()
    {
        var rate = await _sut.GetLatestRateAsync(
            "USD", "EUR", new DateOnly(2013, 12, 31), TestContext.Current.CancellationToken);

        rate.Should().BeNull();
    }

    private static CurrencyRate Rate(int id, string to, DateTime date) => new()
    {
        CurrencyRateId = id,
        FromCurrencyCode = "USD",
        ToCurrencyCode = to,
        CurrencyRateDate = date,
        AverageRate = 0.9m,
        EndOfDayRate = 0.8m
    };
}
