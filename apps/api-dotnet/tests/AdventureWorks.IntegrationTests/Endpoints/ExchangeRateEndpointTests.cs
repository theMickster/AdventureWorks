using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.IntegrationTests.Setup;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Text.Json;

namespace AdventureWorks.IntegrationTests.Endpoints;

/// <summary>
/// Integration tests for GET /api/v1/exchange-rates and GET /api/v1/exchange-rates/convert.
/// </summary>
/// <remarks>
/// The database is shared, so the rate IDs from 918000 to 918199 belong to this class alone, as do
/// the currencies it seeds.
/// </remarks>
[ExcludeFromCodeCoverage]
public sealed class ExchangeRateEndpointTests(CustomWebApplicationFactory factory) : IntegrationTestBase(factory)
{
    private const string Url = "/api/v1.0/exchange-rates";

    [Fact]
    public async Task GetHistory_ReturnsThePairNewestFirst()
    {
        var body = await GetJsonAsync($"{Url}?from=USD&to=EUR");

        body.GetProperty("totalRecords").GetInt32().Should().Be(3);
        body.GetProperty("pageSize").GetInt32().Should().Be(25);
        var rates = body.GetProperty("results").EnumerateArray().ToList();
        rates.Select(x => x.GetProperty("rateId").GetInt32()).Should().Equal(918003, 918002, 918001);
        rates[0].GetProperty("rateDate").GetDateTime().Should().Be(new DateTime(2014, 5, 31));
        rates[0].GetProperty("averageRate").GetDecimal().Should().Be(0.9958m);
        rates[0].GetProperty("endOfDayRate").GetDecimal().Should().Be(0.9962m);
    }

    [Fact]
    public async Task GetHistory_DateRange_ReturnsOnlyRatesInsideIt()
    {
        var body = await GetJsonAsync($"{Url}?from=usd&to=eur&startDate=2013-03-01&endDate=2013-03-31");

        body.GetProperty("results").EnumerateArray().Should().ContainSingle()
            .Which.GetProperty("rateId").GetInt32().Should().Be(918001);
    }

    [Fact]
    public async Task GetHistory_PairWithoutRates_Returns200WithEmptyList()
    {
        var body = await GetJsonAsync($"{Url}?from=EUR&to=USD");

        body.GetProperty("totalRecords").GetInt32().Should().Be(0);
        body.GetProperty("results").GetArrayLength().Should().Be(0);
    }

    [Theory]
    [InlineData("from=USD&to=XXX", "\"propertyName\":\"to\"")]
    [InlineData("to=EUR", "\"propertyName\":\"from\"")]
    [InlineData("from=USD&to=EUR&startDate=2014-01-02&endDate=2014-01-01", "StartDate must be on or before EndDate")]
    [InlineData("from=USD&to=EUR&startDate=01/01/2014", "yyyy-MM-dd")]
    [InlineData("from=USD&to=EUR&pageNumber=abc", "could not be read")]
    public async Task GetHistory_InvalidRequest_Returns400(string query, string expected) =>
        await AssertBadRequestAsync($"{Url}?{query}", expected);

    [Theory]
    [InlineData("2014-05-31")]
    [InlineData("2026-01-01")]
    public async Task Convert_FromUsd_UsesTheLatestRateOnOrBeforeTheDate(string date)
    {
        var body = await GetJsonAsync($"{Url}/convert?amount=100&from=USD&to=EUR&date={date}");

        body.GetProperty("convertedAmount").GetDecimal().Should().Be(99.62m);
        body.GetProperty("rate").GetDecimal().Should().Be(0.9962m);
        body.GetProperty("rateId").GetInt32().Should().Be(918003);
        body.GetProperty("rateDate").GetDateTime().Should().Be(new DateTime(2014, 5, 31));
    }

    [Fact]
    public async Task Convert_WithoutADate_UsesToday()
    {
        var body = await GetJsonAsync($"{Url}/convert?amount=100&from=USD&to=EUR");

        body.GetProperty("rateId").GetInt32().Should().Be(918003);
    }

    [Fact]
    public async Task Convert_ToUsd_DividesByTheRate()
    {
        var body = await GetJsonAsync($"{Url}/convert?amount=99.62&from=EUR&to=USD&date=2014-05-31");

        body.GetProperty("convertedAmount").GetDecimal().Should().Be(100m);
        body.GetProperty("rate").GetDecimal().Should().Be(0.9962m);
    }

    [Fact]
    public async Task Convert_SameCurrency_ReturnsRateOneAndNoRateId()
    {
        var body = await GetJsonAsync($"{Url}/convert?amount=12.34&from=EUR&to=EUR&date=2010-01-01");

        body.GetProperty("convertedAmount").GetDecimal().Should().Be(12.34m);
        body.GetProperty("rate").GetDecimal().Should().Be(1m);
        body.GetProperty("rateId").ValueKind.Should().Be(JsonValueKind.Null);
        body.GetProperty("rateDate").GetDateTime().Should().Be(new DateTime(2010, 1, 1));
    }

    [Fact]
    public async Task Convert_BeforeTheFirstRate_Returns404()
    {
        await SeedRatesAsync();

        var response = await CreateAuthenticatedClient().GetAsync(
            $"{Url}/convert?amount=100&from=USD&to=EUR&date=2010-01-01", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        body.Should().Contain("No rate was found");
    }

    [Theory]
    [InlineData("amount=100&from=EUR&to=GBP", "One of the currencies must be USD")]
    [InlineData("amount=-1&from=USD&to=EUR", "Amount must be between")]
    [InlineData("amount=1000000000000000&from=USD&to=EUR", "Amount must be between")]
    [InlineData("from=USD&to=EUR", "Amount is required")]
    [InlineData("amount=abc&from=USD&to=EUR", "could not be read")]
    [InlineData("amount=100&from=USD&to=EUR&date=2014-05-31T00:00:00", "yyyy-MM-dd")]
    public async Task Convert_InvalidRequest_Returns400(string query, string expected) =>
        await AssertBadRequestAsync($"{Url}/convert?{query}", expected);

    [Theory]
    [InlineData(Url + "?from=USD&to=EUR")]
    [InlineData(Url + "/convert?amount=100&from=USD&to=EUR")]
    public async Task Get_WithoutAuth_Returns401(string url)
    {
        var response = await CreateAnonymousClient().GetAsync(url, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private async Task<JsonElement> GetJsonAsync(string url)
    {
        await SeedRatesAsync();

        var response = await CreateAuthenticatedClient().GetAsync(url, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return document.RootElement.Clone();
    }

    private async Task AssertBadRequestAsync(string url, string expected)
    {
        await SeedRatesAsync();

        var response = await CreateAuthenticatedClient().GetAsync(url, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        body.Should().Contain(expected);
    }

    private async Task SeedRatesAsync()
    {
        await SeedAsync(async context =>
        {
            if (await context.CurrencyRates.AnyAsync(x => x.CurrencyRateId == 918001))
            {
                return;
            }

            context.AddRange(
                new Currency { CurrencyCode = "USD", Name = "US Dollar" },
                new Currency { CurrencyCode = "EUR", Name = "EURO" },
                new Currency { CurrencyCode = "GBP", Name = "United Kingdom Pound" });
            context.CurrencyRates.AddRange(
                Rate(918001, new DateTime(2013, 3, 15), 0.7700m, 0.7710m),
                Rate(918002, new DateTime(2014, 5, 30), 0.9933m, 0.9932m),
                Rate(918003, new DateTime(2014, 5, 31), 0.9958m, 0.9962m));
        });
    }

    private static CurrencyRate Rate(int id, DateTime date, decimal average, decimal endOfDay) => new()
    {
        CurrencyRateId = id,
        CurrencyRateDate = date,
        FromCurrencyCode = "USD",
        ToCurrencyCode = "EUR",
        AverageRate = average,
        EndOfDayRate = endOfDay
    };
}
