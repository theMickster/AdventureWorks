using AdventureWorks.Domain.Entities.Person;
using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.IntegrationTests.Setup;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Text.Json;

namespace AdventureWorks.IntegrationTests.Endpoints;

/// <summary>
/// Integration tests for GET /api/v1/states/{id}/tax-rates.
/// </summary>
/// <remarks>
/// The database is shared, so the IDs from 919000 to 919999 belong to this class alone.
/// </remarks>
[ExcludeFromCodeCoverage]
public sealed class StateTaxRateEndpointTests(CustomWebApplicationFactory factory) : IntegrationTestBase(factory)
{
    private const int TaxedStateId = 919001;
    private const int UntaxedStateId = 919002;

    [Fact]
    public async Task GetTaxRates_StateWithRates_ReturnsThemWithTypeLabels()
    {
        var body = await GetJsonAsync(Url(TaxedStateId));

        body.GetProperty("stateProvinceId").GetInt32().Should().Be(TaxedStateId);
        body.GetProperty("isTaxConfigured").GetBoolean().Should().BeTrue();
        var rates = body.GetProperty("taxRates").EnumerateArray().ToList();
        rates.Select(x => x.GetProperty("taxType").GetInt32()).Should().Equal(1, 2);
        rates.Select(x => x.GetProperty("typeLabel").GetString()).Should().Equal("Retail", "Wholesale");
        rates.Select(x => x.GetProperty("taxRate").GetDecimal()).Should().Equal(14.25m, 7m);
        rates[0].GetProperty("name").GetString().Should().Be("Canadian GST + Ontario Provincial Tax");
    }

    [Fact]
    public async Task GetTaxRates_StateWithoutRates_Returns200WithEmptyList()
    {
        var body = await GetJsonAsync(Url(UntaxedStateId));

        body.GetProperty("isTaxConfigured").GetBoolean().Should().BeFalse();
        body.GetProperty("taxRates").GetArrayLength().Should().Be(0);
    }

    [Theory]
    [InlineData(9999999, HttpStatusCode.NotFound)]
    [InlineData(0, HttpStatusCode.BadRequest)]
    public async Task GetTaxRates_UnusableId_ReturnsTheError(int id, HttpStatusCode expected)
    {
        var response = await CreateAuthenticatedClient().GetAsync(Url(id), TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(expected);
    }

    [Fact]
    public async Task GetTaxRates_WithoutAuth_Returns401()
    {
        var response = await CreateAnonymousClient()
            .GetAsync(Url(TaxedStateId), TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private static string Url(int id) => $"/api/v1.0/states/{id}/tax-rates";

    private async Task<JsonElement> GetJsonAsync(string url)
    {
        await SeedStatesAsync();

        var response = await CreateAuthenticatedClient().GetAsync(url, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return document.RootElement.Clone();
    }

    private async Task SeedStatesAsync()
    {
        await SeedAsync(async context =>
        {
            if (await context.StateProvinces.AnyAsync(x => x.StateProvinceId == TaxedStateId))
            {
                return;
            }

            // The state lookup includes its country and territory, and InMemory drops a state that lacks them.
            context.CountryRegions.Add(new CountryRegionEntity { CountryRegionCode = "919", Name = "Canada" });
            context.SalesTerritories.Add(new SalesTerritoryEntity
            {
                TerritoryId = 919101,
                Name = "Tax Rate Test",
                CountryRegionCode = "919",
                Group = "North America"
            });
            context.StateProvinces.AddRange(State(TaxedStateId), State(UntaxedStateId));
            context.SalesTaxRates.AddRange(
                Rate(919201, 2, 7m, "Canadian GST"),
                Rate(919202, 1, 14.25m, "Canadian GST + Ontario Provincial Tax"));
        });
    }

    private static StateProvinceEntity State(int id) => new()
    {
        StateProvinceId = id,
        StateProvinceCode = "ON ",
        CountryRegionCode = "919",
        TerritoryId = 919101,
        Name = $"Tax Rate Test {id}"
    };

    private static SalesTaxRateEntity Rate(int id, byte taxType, decimal rate, string name) => new()
    {
        SalesTaxRateId = id,
        StateProvinceId = TaxedStateId,
        TaxType = taxType,
        TaxRate = rate,
        Name = name
    };
}
