using AdventureWorks.Common.Constants;
using AdventureWorks.Domain.Entities.HumanResources;
using AdventureWorks.Domain.Entities.Person;
using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.Infrastructure.Persistence.DbContexts;
using AdventureWorks.IntegrationTests.Setup;
using AdventureWorks.Models.Features.AddressManagement;
using AdventureWorks.Models.Slim;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;

namespace AdventureWorks.IntegrationTests.Endpoints;

/// <summary>
/// Verifies that only callers with the HR or Admin role can change an employee's address.
/// </summary>
public sealed class AddressWriteAuthorizationTests(CustomWebApplicationFactory factory) : IntegrationTestBase(factory)
{
    private const string OriginalLine1 = "1 Original Street";
    private const string UpdatedLine1 = "2 Updated Street";

    [Fact]
    public async Task PutAddress_SalesOnEmployeeAddress_Returns403AndChangesNothing()
    {
        var seeded = await SeedAddressesAsync();
        var client = CreateClientWithRoles(AuthorizationConstants.SalesRole);

        var response = await PutAddressAsync(client, seeded.EmployeeAddressId, seeded.StateProvinceId);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        response.Headers.Contains("X-Correlation-Id").Should().BeTrue();
        (await ReadAddressLine1Async(seeded.EmployeeAddressId)).Should().Be(OriginalLine1);
    }

    [Theory]
    [InlineData(AuthorizationConstants.HrRole)]
    [InlineData(AuthorizationConstants.AdminRole)]
    public async Task PutAddress_HrOrAdminOnEmployeeAddress_UpdatesAddress(string role)
    {
        var seeded = await SeedAddressesAsync();
        var client = CreateClientWithRoles(role);

        var response = await PutAddressAsync(client, seeded.EmployeeAddressId, seeded.StateProvinceId);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ReadAddressLine1Async(seeded.EmployeeAddressId)).Should().Be(UpdatedLine1);
    }

    [Fact]
    public async Task PutAddress_SalesOnStoreAddress_UpdatesAddress()
    {
        var seeded = await SeedAddressesAsync();
        var client = CreateClientWithRoles(AuthorizationConstants.SalesRole);

        var response = await PutAddressAsync(client, seeded.StoreAddressId, seeded.StateProvinceId);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ReadAddressLine1Async(seeded.StoreAddressId)).Should().Be(UpdatedLine1);
    }

    [Fact]
    public async Task DeleteStoreAddress_WithEmployeeId_Returns404AndKeepsLink()
    {
        var seeded = await SeedAddressesAsync();
        var client = CreateClientWithRoles(AuthorizationConstants.SalesRole);

        var response = await client.DeleteAsync(EmployeeLinkRoute(seeded), TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ReadAddressTypeIdsAsync(seeded.EmployeeId)).Should().Equal(seeded.AddressTypeId);
    }

    [Fact]
    public async Task PatchStoreAddress_WithEmployeeId_Returns404AndKeepsLink()
    {
        var seeded = await SeedAddressesAsync();
        var client = CreateClientWithRoles(AuthorizationConstants.SalesRole);

        var response = await client.PatchAsJsonAsync(
            EmployeeLinkRoute(seeded),
            new { addressTypeId = seeded.OtherAddressTypeId },
            TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ReadAddressTypeIdsAsync(seeded.EmployeeId)).Should().Equal(seeded.AddressTypeId);
    }

    private static string EmployeeLinkRoute(SeededAddresses seeded) =>
        $"/api/v1.0/stores/{seeded.EmployeeId}/addresses/{seeded.EmployeeAddressId}/{seeded.AddressTypeId}";

    private static Task<HttpResponseMessage> PutAddressAsync(HttpClient client, int addressId, int stateProvinceId) =>
        client.PutAsJsonAsync(
            $"/api/v1.0/addresses/{addressId}",
            new AddressUpdateModel
            {
                Id = addressId,
                AddressLine1 = UpdatedLine1,
                City = "Phoenix",
                PostalCode = "85001",
                StateProvince = new GenericSlimModel { Id = stateProvinceId }
            },
            TestContext.Current.CancellationToken);

    private async Task<string> ReadAddressLine1Async(int addressId)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AdventureWorksDbContext>();

        return await context.Addresses
            .Where(x => x.AddressId == addressId)
            .Select(x => x.AddressLine1)
            .SingleAsync(TestContext.Current.CancellationToken);
    }

    private async Task<List<int>> ReadAddressTypeIdsAsync(int businessEntityId)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AdventureWorksDbContext>();

        return await context.BusinessEntityAddresses
            .Where(x => x.BusinessEntityId == businessEntityId)
            .Select(x => x.AddressTypeId)
            .ToListAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Seeds one address linked to an employee and one linked to a business entity that is not an employee.
    /// </summary>
    private async Task<SeededAddresses> SeedAddressesAsync()
    {
        var id = Random.Shared.Next(1_000_000, 2_000_000) * 2;
        var seeded = new SeededAddresses(
            EmployeeId: id,
            EmployeeAddressId: id,
            StoreAddressId: id + 1,
            StateProvinceId: id,
            AddressTypeId: id,
            OtherAddressTypeId: id + 1);
        var countryCode = $"C{id}";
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
                StateProvinceCode = "TS",
                CountryRegionCode = countryCode,
                Name = $"State {id}",
                TerritoryId = id,
                ModifiedDate = now
            });

            foreach (var addressTypeId in new[] { seeded.AddressTypeId, seeded.OtherAddressTypeId })
            {
                context.AddressTypes.Add(new AddressTypeEntity
                {
                    AddressTypeId = addressTypeId,
                    Name = $"Type {addressTypeId}",
                    ModifiedDate = now
                });
            }

            foreach (var addressId in new[] { seeded.EmployeeAddressId, seeded.StoreAddressId })
            {
                context.Addresses.Add(new AddressEntity
                {
                    AddressId = addressId,
                    AddressLine1 = OriginalLine1,
                    AddressLine2 = string.Empty,
                    City = "Phoenix",
                    StateProvinceId = seeded.StateProvinceId,
                    PostalCode = "85001",
                    ModifiedDate = now
                });
            }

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

            context.BusinessEntityAddresses.Add(new BusinessEntityAddressEntity
            {
                BusinessEntityId = seeded.EmployeeId,
                AddressId = seeded.EmployeeAddressId,
                AddressTypeId = seeded.AddressTypeId,
                ModifiedDate = now
            });

            context.BusinessEntityAddresses.Add(new BusinessEntityAddressEntity
            {
                BusinessEntityId = id + 1,
                AddressId = seeded.StoreAddressId,
                AddressTypeId = seeded.AddressTypeId,
                ModifiedDate = now
            });

            return Task.CompletedTask;
        });

        return seeded;
    }

    private sealed record SeededAddresses(
        int EmployeeId,
        int EmployeeAddressId,
        int StoreAddressId,
        int StateProvinceId,
        int AddressTypeId,
        int OtherAddressTypeId);
}
