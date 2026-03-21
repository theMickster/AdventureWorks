using AdventureWorks.Domain.Entities.HumanResources;
using AdventureWorks.Domain.Entities.Person;
using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.Infrastructure.Persistence.DbContexts;
using AdventureWorks.IntegrationTests.Setup;
using AdventureWorks.Models.Features.AddressManagement;
using AdventureWorks.Models.Slim;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NetTopologySuite.Geometries;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace AdventureWorks.IntegrationTests.Endpoints;

/// <summary>
/// Verifies the coordinates on store addresses, and that moving an address clears them.
/// </summary>
public sealed class StoreAddressCoordinatesEndpointTests(CustomWebApplicationFactory factory) : IntegrationTestBase(factory)
{
    private const double Latitude = 47.6062;
    private const double Longitude = -122.3321;
    private const string OriginalCity = "Seattle";
    private const string NewCity = "Tacoma";

    private static int _lastSeededId = 7_000_000;

    [Fact]
    public async Task GetStoreAddresses_AddressWithLocation_ReturnsTheStoredCoordinates()
    {
        var seeded = await SeedStoreAsync();

        var response = await CreateAuthenticatedClient().GetAsync(
            $"/api/v1.0/stores/{seeded.StoreId}/addresses", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.Contains("X-Correlation-Id").Should().BeTrue();
        var address = (await ReadJsonAsync(response))[0];
        address.GetProperty("latitude").GetDouble().Should().BeInRange(-90, 90).And.Be(Latitude);
        address.GetProperty("longitude").GetDouble().Should().BeInRange(-180, 180).And.Be(Longitude);
    }

    [Fact]
    public async Task GetStoreAddress_AddressWithLocation_ReturnsTheStoredCoordinates()
    {
        var seeded = await SeedStoreAsync();

        var response = await CreateAuthenticatedClient().GetAsync(
            $"/api/v1.0/stores/{seeded.StoreId}/addresses/{seeded.AddressId}/{seeded.AddressTypeId}",
            TestContext.Current.CancellationToken);

        var address = await ReadJsonAsync(response);
        address.GetProperty("latitude").GetDouble().Should().Be(Latitude);
        address.GetProperty("longitude").GetDouble().Should().Be(Longitude);
    }

    [Fact]
    public async Task GetStore_AddressWithLocation_ReturnsTheStoredCoordinates()
    {
        var seeded = await SeedStoreAsync();

        var response = await CreateAuthenticatedClient().GetAsync(
            $"/api/v1.0/stores/{seeded.StoreId}", TestContext.Current.CancellationToken);

        var address = (await ReadJsonAsync(response)).GetProperty("storeAddresses")[0];
        address.GetProperty("latitude").GetDouble().Should().Be(Latitude);
        address.GetProperty("longitude").GetDouble().Should().Be(Longitude);
    }

    [Fact]
    public async Task GetStoreAddresses_AddressCreatedThroughTheApi_ReturnsNullCoordinates()
    {
        var seeded = await SeedStoreAsync();
        var client = CreateAuthenticatedClient();
        var created = await client.PostAsJsonAsync(
            "/api/v1.0/addresses",
            new AddressCreateModel
            {
                AddressLine1 = "500 Pine Street",
                City = OriginalCity,
                PostalCode = "98101",
                StateProvince = new GenericSlimModel { Id = seeded.StateProvinceId }
            },
            TestContext.Current.CancellationToken);
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var addressId = (await ReadJsonAsync(created)).GetProperty("id").GetInt32();

        var linked = await client.PostAsJsonAsync(
            $"/api/v1.0/stores/{seeded.StoreId}/addresses",
            new { addressId, addressTypeId = seeded.AddressTypeId },
            TestContext.Current.CancellationToken);

        linked.StatusCode.Should().Be(HttpStatusCode.Created);
        var address = await ReadJsonAsync(linked);
        address.GetProperty("latitude").ValueKind.Should().Be(JsonValueKind.Null);
        address.GetProperty("longitude").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task PutAddress_CityChanges_ReturnsNullCoordinates()
    {
        var seeded = await SeedStoreAsync();
        var client = CreateAuthenticatedClient();

        var updated = await PutAddressAsync(client, seeded, NewCity);

        updated.StatusCode.Should().Be(HttpStatusCode.OK);
        var response = await client.GetAsync(
            $"/api/v1.0/stores/{seeded.StoreId}/addresses", TestContext.Current.CancellationToken);
        var address = (await ReadJsonAsync(response))[0];
        address.GetProperty("city").GetString().Should().Be(NewCity);
        address.GetProperty("latitude").ValueKind.Should().Be(JsonValueKind.Null);
        address.GetProperty("longitude").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task PutAddress_NothingMoves_KeepsTheCoordinates()
    {
        var seeded = await SeedStoreAsync();

        var updated = await PutAddressAsync(CreateAuthenticatedClient(), seeded, OriginalCity);

        updated.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ReadLocationAsync(seeded.AddressId)).Should().NotBeNull();
    }

    [Fact]
    public async Task PutEmployeeAddress_CityChanges_ClearsTheLocation()
    {
        var seeded = await SeedStoreAsync();

        var response = await CreateAuthenticatedClient().PutAsJsonAsync(
            $"/api/v1.0/employees/{seeded.EmployeeId}/addresses/{seeded.EmployeeAddressId}",
            new
            {
                addressId = seeded.EmployeeAddressId,
                addressLine1 = "1 Home Street",
                city = NewCity,
                stateProvinceId = seeded.StateProvinceId,
                postalCode = "98101"
            },
            TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await ReadLocationAsync(seeded.EmployeeAddressId)).Should().BeNull();
    }

    [Fact]
    public async Task PatchEmployeeAddress_CityChanges_ClearsTheLocation()
    {
        var seeded = await SeedStoreAsync();
        var patch = new StringContent(
            $$"""[{ "op": "replace", "path": "/city", "value": "{{NewCity}}" }]""",
            Encoding.UTF8,
            "application/json-patch+json");

        var response = await CreateAuthenticatedClient().PatchAsync(
            $"/api/v1.0/employees/{seeded.EmployeeId}/addresses/{seeded.EmployeeAddressId}",
            patch,
            TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await ReadLocationAsync(seeded.EmployeeAddressId)).Should().BeNull();
    }

    [Fact]
    public async Task GetStoreAddresses_UnknownStore_Returns404()
    {
        var response = await CreateAuthenticatedClient().GetAsync(
            "/api/v1.0/stores/9999999/addresses", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response.Headers.Contains("X-Correlation-Id").Should().BeTrue();
    }

    [Fact]
    public async Task GetStoreAddressRoutes_WithEmployeeId_Return404()
    {
        var seeded = await SeedStoreAsync();
        var client = CreateAuthenticatedClient();

        var list = await client.GetAsync(
            $"/api/v1.0/stores/{seeded.EmployeeId}/addresses", TestContext.Current.CancellationToken);
        var single = await client.GetAsync(
            $"/api/v1.0/stores/{seeded.EmployeeId}/addresses/{seeded.EmployeeAddressId}/{seeded.AddressTypeId}",
            TestContext.Current.CancellationToken);

        list.StatusCode.Should().Be(HttpStatusCode.NotFound);
        single.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private static Task<HttpResponseMessage> PutAddressAsync(HttpClient client, SeededStore seeded, string city) =>
        client.PutAsJsonAsync(
            $"/api/v1.0/addresses/{seeded.AddressId}",
            new AddressUpdateModel
            {
                Id = seeded.AddressId,
                AddressLine1 = "400 Broad Street",
                City = city,
                PostalCode = "98109",
                StateProvince = new GenericSlimModel { Id = seeded.StateProvinceId }
            },
            TestContext.Current.CancellationToken);

    private static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

    private async Task<Point?> ReadLocationAsync(int addressId)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AdventureWorksDbContext>();

        return await context.Addresses
            .AsNoTracking()
            .Where(x => x.AddressId == addressId)
            .Select(x => x.SpatialLocation)
            .SingleAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Seeds a store and an employee, each with one address that has a location.
    /// </summary>
    private async Task<SeededStore> SeedStoreAsync()
    {
        var id = Interlocked.Add(ref _lastSeededId, 10);
        var seeded = new SeededStore(
            StoreId: id,
            AddressId: id,
            EmployeeId: id + 1,
            EmployeeAddressId: id + 1,
            StateProvinceId: id,
            AddressTypeId: id);
        var countryCode = $"K{id}";
        var now = DateTime.UtcNow;

        await SeedAsync(context =>
        {
            context.CountryRegions.Add(new CountryRegionEntity
            {
                CountryRegionCode = countryCode,
                Name = $"Country {id}",
                ModifiedDate = now
            });

            context.SalesTerritories.Add(new SalesTerritoryEntity
            {
                TerritoryId = id,
                Name = $"Territory {id}",
                CountryRegionCode = countryCode,
                Group = "Test",
                ModifiedDate = now
            });

            context.StateProvinces.Add(new StateProvinceEntity
            {
                StateProvinceId = seeded.StateProvinceId,
                StateProvinceCode = "WA",
                CountryRegionCode = countryCode,
                Name = $"State {id}",
                TerritoryId = id,
                ModifiedDate = now
            });

            context.AddressTypes.Add(new AddressTypeEntity
            {
                AddressTypeId = seeded.AddressTypeId,
                Name = $"Type {id}",
                ModifiedDate = now
            });

            context.BusinessEntities.Add(new BusinessEntity { BusinessEntityId = seeded.StoreId, ModifiedDate = now });
            context.Stores.Add(new StoreEntity
            {
                BusinessEntityId = seeded.StoreId,
                Name = $"Store {id}",
                ModifiedDate = now
            });

            context.BusinessEntities.Add(new BusinessEntity { BusinessEntityId = seeded.EmployeeId, ModifiedDate = now });
            context.Persons.Add(new PersonEntity
            {
                BusinessEntityId = seeded.EmployeeId,
                FirstName = "Address",
                LastName = "Owner",
                ModifiedDate = now
            });
            context.Employees.Add(new EmployeeEntity
            {
                BusinessEntityId = seeded.EmployeeId,
                NationalIdnumber = $"NID{id}",
                LoginId = $"login{id}",
                JobTitle = "Engineer",
                MaritalStatus = "S",
                Gender = "F",
                CurrentFlag = true,
                ModifiedDate = now
            });

            foreach (var (businessEntityId, addressId) in new[]
            {
                (seeded.StoreId, seeded.AddressId),
                (seeded.EmployeeId, seeded.EmployeeAddressId)
            })
            {
                context.Addresses.Add(new AddressEntity
                {
                    AddressId = addressId,
                    AddressLine1 = "400 Broad Street",
                    City = OriginalCity,
                    StateProvinceId = seeded.StateProvinceId,
                    PostalCode = "98109",
                    SpatialLocation = new Point(Longitude, Latitude) { SRID = 4326 },
                    ModifiedDate = now
                });

                context.BusinessEntityAddresses.Add(new BusinessEntityAddressEntity
                {
                    BusinessEntityId = businessEntityId,
                    AddressId = addressId,
                    AddressTypeId = seeded.AddressTypeId,
                    ModifiedDate = now
                });
            }

            return Task.CompletedTask;
        });

        return seeded;
    }

    private sealed record SeededStore(
        int StoreId,
        int AddressId,
        int EmployeeId,
        int EmployeeAddressId,
        int StateProvinceId,
        int AddressTypeId);
}
