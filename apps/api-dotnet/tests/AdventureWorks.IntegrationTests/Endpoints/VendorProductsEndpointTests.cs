using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.Domain.Entities.Purchasing;
using AdventureWorks.IntegrationTests.Setup;
using FluentAssertions;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Text.Json;

namespace AdventureWorks.IntegrationTests.Endpoints;

/// <summary>
/// Integration tests for GET /api/v1/vendors/{id}/products.
/// </summary>
/// <remarks>
/// The database is shared, so the IDs from 914000 to 914999 belong to this class alone.
/// </remarks>
[ExcludeFromCodeCoverage]
public sealed class VendorProductsEndpointTests(CustomWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task GetAsync_SecondPage_ReturnsTheSameTermsAsTheProductVendorsRoute()
    {
        await SeedAsync(context =>
        {
            context.Vendors.Add(Vendor(914101));
            context.Products.AddRange(
                new Product { ProductId = 914001, Name = "Vendor Products Test B", ProductNumber = "VP-914001" },
                new Product { ProductId = 914002, Name = "Vendor Products Test A", ProductNumber = "VP-914002" });
            context.ProductVendors.AddRange(Supply(914001, 914101), Supply(914002, 914101));
            return Task.CompletedTask;
        });

        var page = await GetJsonAsync("/api/v1.0/vendors/914101/products?pageNumber=2&pageSize=1");
        var productVendors = await GetJsonAsync("/api/v1.0/products/914001/vendors");

        page.GetProperty("pageNumber").GetInt32().Should().Be(2);
        page.GetProperty("pageSize").GetInt32().Should().Be(1);
        page.GetProperty("totalRecords").GetInt32().Should().Be(2);

        var row = page.GetProperty("results").EnumerateArray().Should().ContainSingle().Subject;
        row.GetProperty("productId").GetInt32().Should().Be(914001);
        row.GetProperty("productName").GetString().Should().Be("Vendor Products Test B");
        row.GetProperty("productNumber").GetString().Should().Be("VP-914001");

        string[] sharedTerms =
        [
            "standardPrice", "lastReceiptCost", "lastReceiptDate", "averageLeadTime",
            "minOrderQty", "maxOrderQty", "unitMeasureCode"
        ];
        sharedTerms.Select(term => row.GetProperty(term).GetRawText())
            .Should().Equal(sharedTerms.Select(term => productVendors[0].GetProperty(term).GetRawText()));
    }

    [Fact]
    public async Task GetAsync_VendorWithoutProducts_Returns200WithEmptyPage()
    {
        await SeedAsync(context =>
        {
            context.Vendors.Add(Vendor(914102));
            return Task.CompletedTask;
        });

        var page = await GetJsonAsync("/api/v1.0/vendors/914102/products");

        page.GetProperty("results").GetArrayLength().Should().Be(0);
        page.GetProperty("totalRecords").GetInt32().Should().Be(0);
        page.GetProperty("pageSize").GetInt32().Should().Be(25);
    }

    [Theory]
    [InlineData(9999999, HttpStatusCode.NotFound)]
    [InlineData(TestConstants.SeededStoreId, HttpStatusCode.NotFound)] // a store, not a vendor
    [InlineData(0, HttpStatusCode.BadRequest)]
    public async Task GetAsync_InvalidVendor_ReturnsError(int vendorId, HttpStatusCode expected)
    {
        var response = await CreateAuthenticatedClient()
            .GetAsync($"/api/v1.0/vendors/{vendorId}/products", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(expected);
    }

    [Fact]
    public async Task GetAsync_WithoutAuth_Returns401()
    {
        var response = await CreateAnonymousClient()
            .GetAsync("/api/v1.0/vendors/914101/products", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private async Task<JsonElement> GetJsonAsync(string url)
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
        Name = $"Vendor Products Test {id}",
        AccountNumber = $"VP{id}",
        CreditRating = 1,
        PurchasingWebServiceUrl = string.Empty
    };

    private static ProductVendor Supply(int productId, int vendorId) => new()
    {
        ProductId = productId,
        BusinessEntityId = vendorId,
        StandardPrice = 46.27m,
        LastReceiptCost = 48.58m,
        LastReceiptDate = new DateTime(2011, 8, 29),
        AverageLeadTime = 19,
        MinOrderQty = 100,
        MaxOrderQty = 1000,
        UnitMeasureCode = "EA "
    };
}
