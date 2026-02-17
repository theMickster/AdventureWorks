using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.Domain.Entities.Purchasing;
using AdventureWorks.IntegrationTests.Setup;
using FluentAssertions;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Text.Json;

namespace AdventureWorks.IntegrationTests.Endpoints;

/// <summary>
/// Integration tests for GET /api/v1/products/{id}/vendors.
/// </summary>
/// <remarks>
/// The database is shared, so the IDs from 912000 to 912999 belong to this class alone.
/// </remarks>
[ExcludeFromCodeCoverage]
public sealed class ProductVendorsEndpointTests(CustomWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task GetAsync_ProductWithVendors_Returns200WithPreferredFirstThenByPrice()
    {
        await SeedProductsAsync(912001);
        await SeedAsync(context =>
        {
            context.Vendors.AddRange(
                Vendor(912101, preferred: true, active: true),
                Vendor(912102, preferred: false, active: false),
                Vendor(912103, preferred: false, active: true));
            context.ProductVendors.AddRange(
                Supply(912001, 912101, 44.21m),
                Supply(912001, 912102, 43.87m),
                Supply(912001, 912103, 46.27m));
            return Task.CompletedTask;
        });

        var rows = await GetRowsAsync("/api/v1.0/products/912001/vendors");

        rows.EnumerateArray().Select(x => x.GetProperty("vendorId").GetInt32())
            .Should().Equal(912101, 912102, 912103);
        rows[1].GetProperty("activeFlag").GetBoolean().Should().BeFalse();

        var first = rows[0];
        first.GetProperty("vendorName").GetString().Should().Be("Product Vendors Test 912101");
        first.GetProperty("standardPrice").GetDecimal().Should().Be(44.21m);
        first.GetProperty("lastReceiptCost").GetDecimal().Should().Be(46.42m);
        first.GetProperty("lastReceiptDate").GetDateTime().Should().Be(new DateTime(2011, 8, 29));
        first.GetProperty("averageLeadTime").GetInt32().Should().Be(19);
        first.GetProperty("minOrderQty").GetInt32().Should().Be(100);
        first.GetProperty("maxOrderQty").GetInt32().Should().Be(1000);
        first.GetProperty("unitMeasureCode").GetString().Should().Be("EA");
        first.GetProperty("preferredVendorStatus").GetBoolean().Should().BeTrue();
    }

    [Fact]
    public async Task GetAsync_ProductWithoutVendors_Returns200WithEmptyArray()
    {
        await SeedProductsAsync(912011);

        var rows = await GetRowsAsync("/api/v1.0/products/912011/vendors");

        rows.GetArrayLength().Should().Be(0);
    }

    [Theory]
    [InlineData("9999999/vendors", HttpStatusCode.NotFound)]
    [InlineData("0/vendors", HttpStatusCode.BadRequest)]
    public async Task GetAsync_InvalidRequest_ReturnsError(string path, HttpStatusCode expected)
    {
        var response = await CreateAuthenticatedClient()
            .GetAsync($"/api/v1.0/products/{path}", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(expected);
    }

    [Fact]
    public async Task GetAsync_WithoutAuth_Returns401()
    {
        var response = await CreateAnonymousClient()
            .GetAsync("/api/v1.0/products/912001/vendors", TestContext.Current.CancellationToken);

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

    private Task SeedProductsAsync(params int[] productIds) => SeedAsync(context =>
    {
        context.Products.AddRange(productIds.Select(id => new Product { ProductId = id, Name = $"Product Vendors Test {id}" }));
        return Task.CompletedTask;
    });

    private static Vendor Vendor(int id, bool preferred, bool active) => new()
    {
        BusinessEntityId = id,
        Name = $"Product Vendors Test {id}",
        AccountNumber = $"PV{id}",
        CreditRating = 1,
        PreferredVendorStatus = preferred,
        ActiveFlag = active,
        PurchasingWebServiceUrl = string.Empty
    };

    private static ProductVendor Supply(int productId, int vendorId, decimal standardPrice) => new()
    {
        ProductId = productId,
        BusinessEntityId = vendorId,
        StandardPrice = standardPrice,
        LastReceiptCost = 46.42m,
        LastReceiptDate = new DateTime(2011, 8, 29),
        AverageLeadTime = 19,
        MinOrderQty = 100,
        MaxOrderQty = 1000,
        UnitMeasureCode = "EA "
    };
}
