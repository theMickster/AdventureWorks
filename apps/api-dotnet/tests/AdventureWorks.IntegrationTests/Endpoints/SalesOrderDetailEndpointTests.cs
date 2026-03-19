using AdventureWorks.Domain.Entities.Person;
using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.Domain.Entities.Purchasing;
using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.IntegrationTests.Setup;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Text.Json;

namespace AdventureWorks.IntegrationTests.Endpoints;

/// <summary>
/// Integration tests for the sales order detail endpoint (GET /api/v1/sales-orders/{id}).
/// Verifies the shipping, payment, currency and sales reason fields on the header and the product,
/// offer and tracking fields on each line, plus the 404, 400 and 401 responses.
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
    private const int SeededShipMethodId = 90311;
    private const int SeededCreditCardId = 90312;
    private const int SeededCurrencyRateId = 90313;
    private const int SeededFirstSalesReasonId = 90314;
    private const int SeededSecondSalesReasonId = 90315;
    private const int BareSalesOrderId = 90316;
    private const string TrackingNumber = "4911-403C-98";
    private const string CardNumber = "88887777664321";
    private static readonly DateTime RateDate = new(2011, 5, 31);
    private static readonly DateTime ReasonModifiedDate = new(2011, 4, 30);

    /// <summary>
    /// Seeds one order with two lines, a card, a currency rate and two sales reasons, and one order
    /// with none of those. Every required navigation on the query is seeded, because the EF Core
    /// InMemory provider drops a row whose required foreign key does not resolve.
    /// </summary>
    private async Task SeedSalesOrderAsync()
    {
        await SeedAsync(async context =>
        {
            if (await context.SalesOrderHeaders.AnyAsync(o => o.SalesOrderId == SeededSalesOrderId))
            {
                return;
            }

            context.Add(new ShipMethod
            {
                ShipMethodId = SeededShipMethodId,
                Name = "INTEGRATION CARGO",
                Rowguid = Guid.NewGuid(),
                ModifiedDate = DateTime.UtcNow
            });

            context.Add(new CreditCard
            {
                CreditCardId = SeededCreditCardId,
                CardType = "Vista",
                CardNumber = CardNumber,
                ModifiedDate = DateTime.UtcNow
            });

            context.Add(new CurrencyRate
            {
                CurrencyRateId = SeededCurrencyRateId,
                FromCurrencyCode = "USD",
                ToCurrencyCode = "CAD",
                AverageRate = 1.4641m,
                EndOfDayRate = 1.4683m,
                CurrencyRateDate = RateDate,
                ModifiedDate = DateTime.UtcNow
            });

            AddSalesReason(context, SeededFirstSalesReasonId, "Price", "Other");
            AddSalesReason(context, SeededSecondSalesReasonId, "On Promotion", "Promotion");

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
                ShipMethodId = SeededShipMethodId,
                CreditCardId = SeededCreditCardId,
                CurrencyRateId = SeededCurrencyRateId,
                Rowguid = Guid.NewGuid(),
                ModifiedDate = DateTime.UtcNow
            });

            context.SalesOrderHeaders.Add(new SalesOrderHeader
            {
                SalesOrderId = BareSalesOrderId,
                SalesOrderNumber = "SO90316",
                OrderDate = new DateTime(2014, 1, 1),
                DueDate = new DateTime(2014, 1, 13),
                Status = 5,
                OnlineOrderFlag = true,
                CustomerId = SeededCustomerId,
                BillToAddressId = SeededAddressId,
                ShipToAddressId = SeededAddressId,
                ShipMethodId = SeededShipMethodId,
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
        });
    }

    private static void AddSalesReason(DbContext context, int salesReasonId, string name, string reasonType)
    {
        context.Add(new SalesReason
        {
            SalesReasonId = salesReasonId,
            Name = name,
            ReasonType = reasonType,
            ModifiedDate = ReasonModifiedDate
        });

        context.Add(new SalesOrderHeaderSalesReason
        {
            SalesOrderId = SeededSalesOrderId,
            SalesReasonId = salesReasonId,
            ModifiedDate = ReasonModifiedDate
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
    public async Task GetDetailAsync_CardOrder_ReturnsCardTypeAndOnlyTheLastFourDigits()
    {
        await SeedSalesOrderAsync();
        var client = CreateAuthenticatedClient();

        var response = await client.GetAsync($"/api/v1.0/sales-orders/{SeededSalesOrderId}", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        json.Should().NotContain(CardNumber);
        json.Should().NotContain(CardNumber[^5..]);

        using var document = JsonDocument.Parse(json);
        document.RootElement.GetProperty("cardType").GetString().Should().Be("Vista");
        document.RootElement.GetProperty("cardLastFourDigits").GetString().Should().Be(CardNumber[^4..]);
    }

    [Fact]
    public async Task GetDetailAsync_ForeignCurrencyOrder_ReturnsRateShipMethodAndSalesReasons()
    {
        await SeedSalesOrderAsync();
        var client = CreateAuthenticatedClient();

        var response = await client.GetAsync($"/api/v1.0/sales-orders/{SeededSalesOrderId}", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var document = JsonDocument.Parse(json);
        var order = document.RootElement;

        order.GetProperty("currencyCode").GetString().Should().Be("CAD");
        order.GetProperty("exchangeRate").GetDecimal().Should().Be(1.4683m);
        order.GetProperty("exchangeRateDate").GetDateTime().Should().Be(RateDate);
        order.GetProperty("shipMethodId").GetInt32().Should().Be(SeededShipMethodId);
        order.GetProperty("shipMethodName").GetString().Should().Be("INTEGRATION CARGO");
        order.GetProperty("onlineOrderFlag").GetBoolean().Should().BeFalse();
        order.GetProperty("salesReasons").EnumerateArray()
            .Select(reason => reason.GetProperty("name").GetString())
            .Should().BeEquivalentTo("Price", "On Promotion");
    }

    [Fact]
    public async Task GetDetailAsync_OrderWithoutOptionalData_ReturnsUsdNullCardAndNoReasons()
    {
        await SeedSalesOrderAsync();
        var client = CreateAuthenticatedClient();

        var response = await client.GetAsync($"/api/v1.0/sales-orders/{BareSalesOrderId}", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var document = JsonDocument.Parse(json);
        var order = document.RootElement;

        order.GetProperty("cardType").ValueKind.Should().Be(JsonValueKind.Null);
        order.GetProperty("cardLastFourDigits").ValueKind.Should().Be(JsonValueKind.Null);
        order.GetProperty("currencyCode").GetString().Should().Be("USD");
        order.GetProperty("exchangeRate").ValueKind.Should().Be(JsonValueKind.Null);
        order.GetProperty("exchangeRateDate").ValueKind.Should().Be(JsonValueKind.Null);
        order.GetProperty("salesReasons").GetArrayLength().Should().Be(0);
        order.GetProperty("onlineOrderFlag").GetBoolean().Should().BeTrue();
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
