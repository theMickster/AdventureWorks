using AdventureWorks.Common.Constants;
using AdventureWorks.Domain.Entities.Person;
using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.IntegrationTests.Setup;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace AdventureWorks.IntegrationTests.Endpoints;

/// <summary>
/// Integration tests for GET /api/v1/stores/nearby.
/// </summary>
/// <remarks>
/// The database is shared, so the IDs from 8000000 to 8000099 belong to this class alone. InMemory
/// measures in degrees, so <c>StoreRepositoryNearbySqlTests</c> tests the radius on SQL Server.
/// </remarks>
[ExcludeFromCodeCoverage]
public sealed class NearbyStoreEndpointTests(CustomWebApplicationFactory factory) : IntegrationTestBase(factory)
{
    private const string Url = "/api/v1.0/stores/nearby";
    private const int NearStoreId = 8_000_001;
    private const int FarStoreId = 8_000_002;
    private const double Latitude = 47.6062;
    private const double Longitude = -122.3321;

    [Fact]
    public async Task GetNearby_ReturnsStoresNearestFirst()
    {
        await SeedStoresAsync();

        var response = await CreateClientWithRoles().GetAsync(
            $"{Url}?latitude={Latitude}&longitude={Longitude}&radiusKm=100", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.Contains("X-Correlation-Id").Should().BeTrue();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        body.GetProperty("totalRecords").GetInt32().Should().Be(2);
        var stores = body.GetProperty("results").EnumerateArray().ToList();
        stores.Select(x => x.GetProperty("storeId").GetInt32()).Should().Equal(NearStoreId, FarStoreId);
        stores[0].GetProperty("latitude").GetDouble().Should().Be(Latitude);
        stores[0].GetProperty("longitude").GetDouble().Should().Be(Longitude);
        stores[0].GetProperty("distanceKm").GetDouble().Should().Be(0);
    }

    [Theory]
    [InlineData("latitude=91&longitude=0", "\"propertyName\":\"latitude\"")]
    [InlineData("longitude=0", "\"propertyName\":\"latitude\"")]
    [InlineData("latitude=NaN&longitude=0", "\"propertyName\":\"latitude\"")]
    [InlineData("latitude=0&longitude=181", "\"propertyName\":\"longitude\"")]
    [InlineData("latitude=0&longitude=0&radiusKm=501", "\"propertyName\":\"radiusKm\"")]
    [InlineData("latitude=abc&longitude=0", "could not be read")]
    [InlineData("latitude=0&longitude=0&radiusKm=abc", "could not be read")]
    public async Task GetNearby_InvalidRequest_Returns400(string query, string expected)
    {
        var response = await CreateAuthenticatedClient().GetAsync(
            $"{Url}?{query}", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        body.Should().Contain(expected);
    }

    [Fact]
    public async Task GetNearby_WithoutAuth_Returns401()
    {
        var response = await CreateAnonymousClient().GetAsync(
            $"{Url}?latitude=0&longitude=0", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private Task SeedStoresAsync() =>
        SeedAsync(async context =>
        {
            if (await context.Stores.AnyAsync(x => x.BusinessEntityId == NearStoreId))
            {
                return;
            }

            context.CountryRegions.Add(new CountryRegionEntity { CountryRegionCode = "K8000001", Name = "Nearby Country" });
            context.StateProvinces.Add(new StateProvinceEntity
            {
                StateProvinceId = NearStoreId,
                StateProvinceCode = "NB",
                CountryRegionCode = "K8000001",
                Name = "Nearby State"
            });

            foreach (var (id, latitude) in new[] { (FarStoreId, Latitude + 1), (NearStoreId, Latitude) })
            {
                context.BusinessEntities.Add(new BusinessEntity { BusinessEntityId = id });
                context.Stores.Add(new StoreEntity { BusinessEntityId = id, Name = $"Store {id}" });
                context.Addresses.Add(new AddressEntity
                {
                    AddressId = id,
                    AddressLine1 = "400 Broad Street",
                    City = "Seattle",
                    StateProvinceId = NearStoreId,
                    PostalCode = "98109",
                    SpatialLocation = new Point(Longitude, latitude) { SRID = 4326 }
                });
                context.BusinessEntityAddresses.Add(new BusinessEntityAddressEntity
                {
                    BusinessEntityId = id,
                    AddressId = id,
                    AddressTypeId = AddressTypeConstants.MainOffice
                });
            }
        });
}
