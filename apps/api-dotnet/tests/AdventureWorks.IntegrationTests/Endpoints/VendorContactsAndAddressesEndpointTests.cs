using AdventureWorks.Domain.Entities.Person;
using AdventureWorks.Domain.Entities.Purchasing;
using AdventureWorks.IntegrationTests.Setup;
using System.Net;
using System.Text.Json;

namespace AdventureWorks.IntegrationTests.Endpoints;

/// <summary>
/// Integration tests for GET /api/v1/vendors/{vendorId}/contacts and /addresses.
/// </summary>
/// <remarks>
/// The database is shared, so the IDs from 913000 to 913999 belong to this class alone.
/// </remarks>
[ExcludeFromCodeCoverage]
public sealed class VendorContactsAndAddressesEndpointTests(CustomWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task GetVendorContactsAsync_VendorWithContact_Returns200WithEveryField()
    {
        await SeedAsync(context =>
        {
            context.Vendors.Add(Vendor(913001));
            context.ContactTypes.Add(new ContactTypeEntity { ContactTypeId = 913101, Name = "Sales Associate" });
            context.Persons.Add(new PersonEntity
            {
                BusinessEntityId = 913201,
                PersonTypeId = 1,
                Title = "Ms.",
                FirstName = "Paula",
                MiddleName = "R.",
                LastName = "Moberly",
                Suffix = "Jr."
            });
            context.BusinessEntityContacts.Add(new BusinessEntityContactEntity
            {
                BusinessEntityId = 913001,
                PersonId = 913201,
                ContactTypeId = 913101
            });
            return Task.CompletedTask;
        });

        var rows = await GetRowsAsync("/api/v1.0/vendors/913001/contacts");

        rows.GetArrayLength().Should().Be(1);
        var contact = rows[0];
        contact.GetProperty("id").GetInt32().Should().Be(913201);
        contact.GetProperty("title").GetString().Should().Be("Ms.");
        contact.GetProperty("firstName").GetString().Should().Be("Paula");
        contact.GetProperty("middleName").GetString().Should().Be("R.");
        contact.GetProperty("lastName").GetString().Should().Be("Moberly");
        contact.GetProperty("suffix").GetString().Should().Be("Jr.");
        contact.GetProperty("contactTypeId").GetInt32().Should().Be(913101);
        contact.GetProperty("contactTypeName").GetString().Should().Be("Sales Associate");
        contact.GetProperty("vendorId").GetInt32().Should().Be(913001);
    }

    [Fact]
    public async Task GetVendorAddressesAsync_VendorWithAddress_Returns200WithEveryField()
    {
        await SeedAsync(context =>
        {
            context.Vendors.Add(Vendor(913002));
            context.CountryRegions.Add(new CountryRegionEntity { CountryRegionCode = "913", Name = "United States" });
            context.StateProvinces.Add(new StateProvinceEntity
            {
                StateProvinceId = 913301,
                StateProvinceCode = "WA ",
                CountryRegionCode = "913",
                Name = "Washington"
            });
            context.AddressTypes.Add(new AddressTypeEntity { AddressTypeId = 913401, Name = "Main Office" });
            context.Addresses.Add(new AddressEntity
            {
                AddressId = 913501,
                AddressLine1 = "28 San Marino Ct.",
                AddressLine2 = "Bay 4",
                City = "Bellingham",
                StateProvinceId = 913301,
                PostalCode = "98225"
            });
            context.BusinessEntityAddresses.Add(new BusinessEntityAddressEntity
            {
                BusinessEntityId = 913002,
                AddressId = 913501,
                AddressTypeId = 913401,
                ModifiedDate = new DateTime(2011, 4, 25)
            });
            return Task.CompletedTask;
        });

        var rows = await GetRowsAsync("/api/v1.0/vendors/913002/addresses");

        rows.GetArrayLength().Should().Be(1);
        var address = rows[0];
        address.GetProperty("id").GetInt32().Should().Be(913501);
        address.GetProperty("vendorId").GetInt32().Should().Be(913002);
        address.GetProperty("addressTypeId").GetInt32().Should().Be(913401);
        address.GetProperty("addressTypeName").GetString().Should().Be("Main Office");
        address.GetProperty("addressLine1").GetString().Should().Be("28 San Marino Ct.");
        address.GetProperty("addressLine2").GetString().Should().Be("Bay 4");
        address.GetProperty("city").GetString().Should().Be("Bellingham");
        address.GetProperty("stateProvinceCode").GetString().Should().Be("WA");
        address.GetProperty("stateProvinceName").GetString().Should().Be("Washington");
        address.GetProperty("countryRegionCode").GetString().Should().Be("913");
        address.GetProperty("countryRegionName").GetString().Should().Be("United States");
        address.GetProperty("postalCode").GetString().Should().Be("98225");
        address.GetProperty("modifiedDate").GetDateTime().Should().Be(new DateTime(2011, 4, 25));
    }

    [Theory]
    [InlineData(913003, "contacts")]
    [InlineData(913004, "addresses")]
    public async Task GetAsync_VendorWithoutRows_Returns200WithEmptyArray(int vendorId, string route)
    {
        await SeedAsync(context =>
        {
            context.Vendors.Add(Vendor(vendorId));
            return Task.CompletedTask;
        });

        var rows = await GetRowsAsync($"/api/v1.0/vendors/{vendorId}/{route}");

        rows.GetArrayLength().Should().Be(0);
    }

    [Theory]
    [InlineData(9999999, "contacts", HttpStatusCode.NotFound)]
    [InlineData(9999999, "addresses", HttpStatusCode.NotFound)]
    [InlineData(TestConstants.SeededStoreId, "contacts", HttpStatusCode.NotFound)]
    [InlineData(TestConstants.SeededStoreId, "addresses", HttpStatusCode.NotFound)]
    [InlineData(0, "contacts", HttpStatusCode.BadRequest)]
    [InlineData(0, "addresses", HttpStatusCode.BadRequest)]
    public async Task GetAsync_InvalidRequest_ReturnsError(int vendorId, string route, HttpStatusCode expected)
    {
        var response = await CreateAuthenticatedClient()
            .GetAsync($"/api/v1.0/vendors/{vendorId}/{route}", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(expected);
    }

    [Theory]
    [InlineData("contacts")]
    [InlineData("addresses")]
    public async Task GetAsync_WithoutAuth_Returns401(string route)
    {
        var response = await CreateAnonymousClient()
            .GetAsync($"/api/v1.0/vendors/913001/{route}", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private async Task<JsonElement> GetRowsAsync(string url)
    {
        var response = await CreateAuthenticatedClient().GetAsync(url, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private static Vendor Vendor(int id) => new()
    {
        BusinessEntityId = id,
        Name = $"Vendor Contacts Test {id}",
        AccountNumber = $"VC{id}",
        CreditRating = 1,
        PurchasingWebServiceUrl = string.Empty
    };
}
