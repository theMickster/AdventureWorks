using AdventureWorks.Domain.Entities.Purchasing;
using AdventureWorks.IntegrationTests.Setup;
using FluentAssertions;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Text.Json;

namespace AdventureWorks.IntegrationTests.Endpoints;

/// <summary>
/// Integration tests for GET /api/v1/purchase-orders.
/// </summary>
/// <remarks>
/// The database is shared, so the IDs from 917000 to 917999 belong to this class alone.
/// </remarks>
[ExcludeFromCodeCoverage]
public sealed class PurchaseOrderSearchEndpointTests(CustomWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    private const string Url = "/api/v1.0/purchase-orders";

    [Fact]
    public async Task GetAsync_VendorAndStatus_ReturnsOnlyMatchingRowsWithVendorAndQuantities()
    {
        await SeedAsync(context =>
        {
            context.Vendors.AddRange(Vendor(917101), Vendor(917102));
            context.PurchaseOrderHeaders.AddRange(
                Order(917001, 917101, status: 1),
                Order(917002, 917101, status: 4),
                Order(917003, 917102, status: 1));
            context.Add(new PurchaseOrderDetail
            {
                PurchaseOrderId = 917001,
                PurchaseOrderDetailId = 917001,
                OrderQty = 10,
                ReceivedQty = 8,
                RejectedQty = 2,
                DueDate = new DateTime(2014, 2, 1)
            });
            return Task.CompletedTask;
        });

        var response = await CreateAuthenticatedClient()
            .GetAsync($"{Url}?vendorId=917101&status=1", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        document.RootElement.GetProperty("totalRecords").GetInt32().Should().Be(1);

        var row = document.RootElement.GetProperty("results").EnumerateArray().Should().ContainSingle().Subject;
        row.GetProperty("purchaseOrderId").GetInt32().Should().Be(917001);
        row.GetProperty("vendorId").GetInt32().Should().Be(917101);
        row.GetProperty("vendorName").GetString().Should().Be("Purchase Order Search Test 917101");
        row.GetProperty("orderQty").GetInt32().Should().Be(10);
        row.GetProperty("receivedQty").GetDecimal().Should().Be(8);
        row.GetProperty("rejectedQty").GetDecimal().Should().Be(2);
        row.GetProperty("shortQty").GetDecimal().Should().Be(2);
    }

    [Fact]
    public async Task GetAsync_DateRangeAndPaging_ReturnsTheRequestedPage()
    {
        await SeedAsync(context =>
        {
            context.Vendors.Add(Vendor(917103));
            context.PurchaseOrderHeaders.AddRange(
                Order(917004, 917103, status: 1, new DateTime(2014, 3, 1)),
                Order(917005, 917103, status: 1, new DateTime(2014, 3, 2)),
                Order(917006, 917103, status: 1, new DateTime(2014, 4, 1)),
                Order(917007, 917103, status: 1, new DateTime(2014, 2, 28)));
            return Task.CompletedTask;
        });

        var response = await CreateAuthenticatedClient().GetAsync(
            $"{Url}?vendorId=917103&startDate=2014-03-01&endDate=2014-03-31&pageNumber=2&pageSize=1",
            TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        document.RootElement.GetProperty("totalRecords").GetInt32().Should().Be(2);
        document.RootElement.GetProperty("results").EnumerateArray().Should().ContainSingle()
            .Which.GetProperty("purchaseOrderId").GetInt32().Should().Be(917004);
    }

    [Fact]
    public async Task GetAsync_UnknownVendor_Returns200WithEmptyPage()
    {
        var response = await CreateAuthenticatedClient()
            .GetAsync($"{Url}?vendorId=9999999", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        document.RootElement.GetProperty("results").GetArrayLength().Should().Be(0);
        document.RootElement.GetProperty("pageSize").GetInt32().Should().Be(25);
    }

    [Theory]
    [InlineData("status=9", "Status must be between 1 and 4")]
    [InlineData("status=abc", "could not be read")]
    [InlineData("status=999", "could not be read")]
    [InlineData("receiptStatus=unknown", "ReceiptStatus must be none, partial or complete")]
    [InlineData("startDate=abc", "yyyy-MM-dd")]
    [InlineData("startDate=2014-01-01T10:00:00", "yyyy-MM-dd")]
    [InlineData("endDate=06/30/2014", "yyyy-MM-dd")]
    public async Task GetAsync_InvalidRequest_Returns400(string query, string expectedMessage)
    {
        var response = await CreateAuthenticatedClient()
            .GetAsync($"{Url}?{query}", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        body.Should().Contain(expectedMessage);
    }

    [Fact]
    public async Task GetAsync_WithoutAuth_Returns401()
    {
        var response = await CreateAnonymousClient().GetAsync(Url, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private static Vendor Vendor(int id) => new()
    {
        BusinessEntityId = id,
        Name = $"Purchase Order Search Test {id}",
        AccountNumber = $"PS{id}",
        CreditRating = 1,
        PurchasingWebServiceUrl = string.Empty
    };

    private static PurchaseOrderHeader Order(int id, int vendorId, byte status, DateTime? orderDate = null) => new()
    {
        PurchaseOrderId = id,
        VendorId = vendorId,
        Status = status,
        EmployeeId = 1,
        ShipMethodId = 1,
        OrderDate = orderDate ?? new DateTime(2014, 1, 1)
    };
}
