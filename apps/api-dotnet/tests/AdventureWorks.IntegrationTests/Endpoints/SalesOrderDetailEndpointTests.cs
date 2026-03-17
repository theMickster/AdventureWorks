using AdventureWorks.Domain.Entities.Person;
using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.IntegrationTests.Setup;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Text.Json;

namespace AdventureWorks.IntegrationTests.Endpoints;

/// <summary>
/// Integration tests for the sales order detail endpoint (GET /api/v1/sales-orders/{id}).
/// Verifies the product, offer and tracking fields on each line, plus the 404, 400 and 401 responses.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class SalesOrderDetailEndpointTests(CustomWebApplicationFactory factory) : IntegrationTestBase(factory)
{
    // Unique test-only ids, so the seed does not collide with other tests in the collection.
    private const int SeededSalesOrderId = 90301;
    private const int SeededAddressId = 90302;
    private const int SeededDiscountedProductId = 90303;
    private const int SeededUndiscountedProductId = 90304;
    private const int SeededTrackedLineId = 90305;
    private const int SeededUntrackedLineId = 90306;
    private const int SeededStateProvinceId = 90307;
    private const int SeededCustomerId = 90308;
    private const int NoDiscountOfferId = 90309;
    private const int VolumeDiscountOfferId = 90310;
    private const string TrackingNumber = "4911-403C-98";

    /// <summary>
    /// Seeds one order with two lines. Every required navigation on the query is seeded, because the
    /// EF Core InMemory provider drops a row whose required foreign key does not resolve.
    /// </summary>
    private async Task SeedSalesOrderAsync()
    {
        await SeedAsync(context =>
        {
            context.Add(new StateProvinceEntity
            {
                StateProvinceId = SeededStateProvinceId,
                StateProvinceCode = "ZZ",
                CountryRegionCode = "US",
                Name = "Integration State",
                Rowguid = Guid.NewGuid(),
                ModifiedDate = DateTime.UtcNow
            });

            context.Add(new AddressEntity
            {
                AddressId = SeededAddressId,
                AddressLine1 = "1 Integration Way",
                City = "Seattle",
                PostalCode = "98101",
                StateProvinceId = SeededStateProvinceId,
                Rowguid = Guid.NewGuid(),
                ModifiedDate = DateTime.UtcNow
            });

            context.Add(new CustomerEntity
            {
                CustomerId = SeededCustomerId,
                AccountNumber = "AW00090308",
                Rowguid = Guid.NewGuid(),
                ModifiedDate = DateTime.UtcNow
            });

            AddLineDependencies(context, SeededDiscountedProductId, "BK-TEST-01", VolumeDiscountOfferId, "Volume Discount 11 to 14");
            AddLineDependencies(context, SeededUndiscountedProductId, "BK-TEST-02", NoDiscountOfferId, "No Discount");

            context.SalesOrderHeaders.Add(new SalesOrderHeader
            {
                SalesOrderId = SeededSalesOrderId,
                SalesOrderNumber = "SO90301",
                OrderDate = new DateTime(2014, 1, 1),
                DueDate = new DateTime(2014, 1, 13),
                Status = 5,
                CustomerId = SeededCustomerId,
                BillToAddressId = SeededAddressId,
                ShipToAddressId = SeededAddressId,
                ShipMethodId = 1,
                Rowguid = Guid.NewGuid(),
                ModifiedDate = DateTime.UtcNow
            });

            context.Add(new SalesOrderDetail
            {
                SalesOrderId = SeededSalesOrderId,
                SalesOrderDetailId = SeededTrackedLineId,
                CarrierTrackingNumber = TrackingNumber,
                OrderQty = 11,
                ProductId = SeededDiscountedProductId,
                SpecialOfferId = VolumeDiscountOfferId,
                UnitPrice = 100m,
                UnitPriceDiscount = 0.02m,
                LineTotal = 1078m,
                Rowguid = Guid.NewGuid(),
                ModifiedDate = DateTime.UtcNow
            });

            context.Add(new SalesOrderDetail
            {
                SalesOrderId = SeededSalesOrderId,
                SalesOrderDetailId = SeededUntrackedLineId,
                CarrierTrackingNumber = null,
                OrderQty = 1,
                ProductId = SeededUndiscountedProductId,
                SpecialOfferId = NoDiscountOfferId,
                UnitPrice = 50m,
                LineTotal = 50m,
                Rowguid = Guid.NewGuid(),
                ModifiedDate = DateTime.UtcNow
            });

            return Task.CompletedTask;
        });
    }

    private static void AddLineDependencies(
        DbContext context,
        int productId,
        string productNumber,
        int specialOfferId,
        string specialOfferDescription)
    {
        context.Add(new Product
        {
            ProductId = productId,
            Name = $"Integration Product {productId}",
            ProductNumber = productNumber,
            SellStartDate = new DateTime(2012, 1, 1),
            Rowguid = Guid.NewGuid(),
            ModifiedDate = DateTime.UtcNow
        });

        context.Add(new SpecialOffer
        {
            SpecialOfferId = specialOfferId,
            Description = specialOfferDescription,
            Type = specialOfferDescription,
            Category = "Reseller",
            StartDate = new DateTime(2012, 1, 1),
            EndDate = new DateTime(2015, 1, 1),
            Rowguid = Guid.NewGuid(),
            ModifiedDate = DateTime.UtcNow
        });

        context.Add(new SpecialOfferProduct
        {
            SpecialOfferId = specialOfferId,
            ProductId = productId,
            Rowguid = Guid.NewGuid(),
            ModifiedDate = DateTime.UtcNow
        });
    }

    [Fact]
    public async Task GetDetailAsync_WithAuth_ExistingOrder_ReturnsProductOfferAndTrackingOnEachLine()
    {
        await SeedSalesOrderAsync();
        var client = CreateAuthenticatedClient();

        var response = await client.GetAsync($"/api/v1.0/sales-orders/{SeededSalesOrderId}", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var document = JsonDocument.Parse(json);
        var lines = document.RootElement.GetProperty("lineItems")
            .EnumerateArray()
            .ToDictionary(line => line.GetProperty("salesOrderDetailId").GetInt32());

        lines.Should().HaveCount(2);

        var tracked = lines[SeededTrackedLineId];
        tracked.GetProperty("productId").GetInt32().Should().Be(SeededDiscountedProductId);
        tracked.GetProperty("productNumber").GetString().Should().Be("BK-TEST-01");
        tracked.GetProperty("specialOfferId").GetInt32().Should().Be(VolumeDiscountOfferId);
        tracked.GetProperty("specialOfferDescription").GetString().Should().Be("Volume Discount 11 to 14");
        tracked.GetProperty("unitPriceDiscount").GetDecimal().Should().Be(0.02m);
        tracked.GetProperty("carrierTrackingNumber").GetString().Should().Be(TrackingNumber);

        var untracked = lines[SeededUntrackedLineId];
        untracked.GetProperty("specialOfferId").GetInt32().Should().Be(NoDiscountOfferId);
        untracked.GetProperty("unitPriceDiscount").GetDecimal().Should().Be(0m);
        untracked.GetProperty("carrierTrackingNumber").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task GetDetailAsync_UnknownOrder_Returns404WithoutLines()
    {
        var client = CreateAuthenticatedClient();

        var response = await client.GetAsync("/api/v1.0/sales-orders/9999999", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        body.Should().NotContain("lineItems");
    }

    [Fact]
    public async Task GetDetailAsync_InvalidId_Returns400()
    {
        var client = CreateAuthenticatedClient();

        var response = await client.GetAsync("/api/v1.0/sales-orders/0", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetDetailAsync_WithoutAuth_Returns401()
    {
        var client = CreateAnonymousClient();

        var response = await client.GetAsync($"/api/v1.0/sales-orders/{SeededSalesOrderId}", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
