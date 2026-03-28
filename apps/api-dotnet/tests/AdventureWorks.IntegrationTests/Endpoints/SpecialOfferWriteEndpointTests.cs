using AdventureWorks.Common.Constants;
using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.Infrastructure.Persistence.DbContexts;
using AdventureWorks.IntegrationTests.Setup;
using AdventureWorks.Models.Features.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using System.Text;

namespace AdventureWorks.IntegrationTests.Endpoints;

/// <summary>
/// Integration tests for POST and PUT /api/v1/special-offers.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class SpecialOfferWriteEndpointTests(CustomWebApplicationFactory factory) : IntegrationTestBase(factory)
{
    private const string Url = "/api/v1.0/special-offers";

    private const int UpdatedOfferId = 923101;
    private const int UnknownOfferId = 923199;
    private const int ProductId = 923001;
    private const int SalesOrderId = 923201;
    private const int SalesOrderDetailId = 923301;

    [Fact]
    public async Task PostSpecialOffer_SalesRole_Returns201AndGetReturnsTheSameValues()
    {
        var request = CreateRequest("AB1086 Created");
        var client = SalesClient();

        var response = await client.PostAsJsonAsync(Url, request, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Contains("X-Correlation-Id").Should().BeTrue();
        var created = await DeserializeAsync<SpecialOfferModel>(response);
        created!.SpecialOfferId.Should().BeGreaterThan(SpecialOfferConstants.NoDiscount);
        response.Headers.Location!.AbsolutePath.Should().EndWith($"/special-offers/{created.SpecialOfferId}");

        var read = await client.GetFromJsonAsync<SpecialOfferModel>(
            $"{Url}/{created.SpecialOfferId}", TestContext.Current.CancellationToken);

        read.Should().BeEquivalentTo(request);
    }

    [Fact]
    public async Task PutSpecialOffer_NewEndDate_IsSavedAndExistingOrderLinesKeepTheirDiscount()
    {
        await SeedOfferWithOrderLineAsync();
        var request = UpdateRequest(UpdatedOfferId, "AB1086 Extended");
        request.DiscountPct = 0.25m;
        request.EndDate = new DateTime(2027, 12, 31);

        var response = await SalesClient().PutAsJsonAsync(
            $"{Url}/{UpdatedOfferId}", request, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await DeserializeAsync<SpecialOfferModel>(response);
        updated!.EndDate.Should().Be(new DateTime(2027, 12, 31));
        updated.DiscountPct.Should().Be(0.25m);

        await using var scope = Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AdventureWorksDbContext>();
        var line = await context.Set<SalesOrderDetail>()
            .AsNoTracking()
            .SingleAsync(x => x.SalesOrderId == SalesOrderId, TestContext.Current.CancellationToken);

        line.UnitPriceDiscount.Should().Be(0.1m);
    }

    [Fact]
    public async Task PostSpecialOffer_EndDateBeforeStartDate_Returns400AndSavesNothing()
    {
        var request = CreateRequest("AB1086 Reversed");
        request.EndDate = request.StartDate.AddDays(-1);

        var response = await SalesClient().PostAsJsonAsync(Url, request, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))
            .Should().Contain("Rule-09");
        (await CountOffersAsync(request.Description)).Should().Be(0);
    }

    [Fact]
    public async Task PostSpecialOffer_MissingFields_Returns400()
    {
        using var body = new StringContent("{}", Encoding.UTF8, "application/json");

        var response = await SalesClient().PostAsync(Url, body, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))
            .Should().ContainAll("Rule-01", "Rule-05", "Rule-07", "Rule-08");
    }

    [Fact]
    public async Task PutSpecialOffer_NoDiscountOffer_Returns409AndLeavesTheOffer()
    {
        var before = await ReadOfferAsync(SpecialOfferConstants.NoDiscount);
        var request = UpdateRequest(SpecialOfferConstants.NoDiscount, "AB1086 Renamed No Discount");
        request.Category = SpecialOfferConstants.NoDiscountCategory;

        var response = await SalesClient().PutAsJsonAsync(
            $"{Url}/{SpecialOfferConstants.NoDiscount}", request, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ReadOfferAsync(SpecialOfferConstants.NoDiscount)).Should().BeEquivalentTo(before);
    }

    [Fact]
    public async Task PutSpecialOffer_UnknownId_Returns404()
    {
        var response = await SalesClient().PutAsJsonAsync(
            $"{Url}/{UnknownOfferId}",
            UpdateRequest(UnknownOfferId, "AB1086 Unknown"),
            TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task PostSpecialOffer_UserWithoutSalesOrAdminRole_Returns403AndSavesNothing()
    {
        var request = CreateRequest("AB1086 Forbidden");

        var response = await CreateClientWithRoles(AuthorizationConstants.BuyerRole)
            .PostAsJsonAsync(Url, request, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await CountOffersAsync(request.Description)).Should().Be(0);
    }

    private HttpClient SalesClient() => CreateClientWithRoles(AuthorizationConstants.SalesRole);

    private static SpecialOfferCreateModel CreateRequest(string description) => new()
    {
        Description = description,
        DiscountPct = 0.125m,
        Type = "Seasonal Discount",
        Category = SpecialOfferConstants.CustomerCategory,
        StartDate = new DateTime(2027, 3, 1),
        EndDate = new DateTime(2027, 3, 31),
        MinQty = 2,
        MaxQty = 10
    };

    private static SpecialOfferUpdateModel UpdateRequest(int id, string description) => new()
    {
        Id = id,
        Description = description,
        DiscountPct = 0.1m,
        Type = "Seasonal Discount",
        Category = SpecialOfferConstants.ResellerCategory,
        StartDate = new DateTime(2027, 3, 1),
        EndDate = new DateTime(2027, 3, 31)
    };

    private Task SeedOfferWithOrderLineAsync() => SeedAsync(context =>
    {
        context.Add(new SpecialOffer
        {
            SpecialOfferId = UpdatedOfferId,
            Description = "AB1086 Seeded",
            DiscountPct = 0.1m,
            Type = "Seasonal Discount",
            Category = SpecialOfferConstants.ResellerCategory,
            StartDate = new DateTime(2027, 3, 1),
            EndDate = new DateTime(2027, 3, 31)
        });
        context.Add(new SpecialOfferProduct { SpecialOfferId = UpdatedOfferId, ProductId = ProductId });
        context.Add(new SalesOrderDetail
        {
            SalesOrderId = SalesOrderId,
            SalesOrderDetailId = SalesOrderDetailId,
            OrderQty = 1,
            ProductId = ProductId,
            SpecialOfferId = UpdatedOfferId,
            UnitPrice = 100m,
            UnitPriceDiscount = 0.1m,
            LineTotal = 90m
        });

        return Task.CompletedTask;
    });

    private async Task<SpecialOffer> ReadOfferAsync(int id)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AdventureWorksDbContext>();

        return await context.Set<SpecialOffer>()
            .AsNoTracking()
            .SingleAsync(x => x.SpecialOfferId == id, TestContext.Current.CancellationToken);
    }

    private async Task<int> CountOffersAsync(string description)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AdventureWorksDbContext>();

        return await context.Set<SpecialOffer>()
            .CountAsync(x => x.Description == description, TestContext.Current.CancellationToken);
    }
}
