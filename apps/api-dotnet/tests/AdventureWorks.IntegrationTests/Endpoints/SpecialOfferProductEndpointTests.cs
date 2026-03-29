using AdventureWorks.Common.Constants;
using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.Infrastructure.Persistence.DbContexts;
using AdventureWorks.IntegrationTests.Setup;
using AdventureWorks.Models.Features.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace AdventureWorks.IntegrationTests.Endpoints;

/// <summary>
/// Integration tests for assigning products to special offers and removing them.
/// </summary>
/// <remarks>
/// The database is shared, so the IDs from 924000 to 924999 belong to this class alone.
/// Each test seeds its own offer and products.
/// </remarks>
[ExcludeFromCodeCoverage]
public sealed class SpecialOfferProductEndpointTests(CustomWebApplicationFactory factory) : IntegrationTestBase(factory)
{
    private const int UnknownOfferId = 924199;
    private const int UnknownProductId = 924099;

    [Fact]
    public async Task PostProducts_TwoFinishedProducts_BothListTheOfferAsEligible()
    {
        const int offerId = 924101;
        int[] productIds = [924001, 924002];
        await SeedAsync(offerId, productIds);

        var response = await PostAsync(offerId, productIds);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        response.Headers.Contains("X-Correlation-Id").Should().BeTrue();
        foreach (var productId in productIds)
        {
            (await ReadEligibleOfferIdsAsync(productId)).Should().Equal(offerId);
        }
    }

    [Fact]
    public async Task PostProducts_ProductAlreadyAssigned_Returns204AndKeepsOnePair()
    {
        const int offerId = 924102;
        const int productId = 924003;
        await SeedAsync(offerId, [productId]);
        (await PostAsync(offerId, productId)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        var response = await PostAsync(offerId, productId);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await ReadAssignedAsync(offerId)).Should().Equal(productId);
    }

    [Fact]
    public async Task PostProducts_OneUnknownProduct_Returns400NamingItAndAddsNoPair()
    {
        const int offerId = 924103;
        const int productId = 924004;
        await SeedAsync(offerId, [productId]);

        var response = await PostAsync(offerId, productId, UnknownProductId);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))
            .Should().ContainAll("Rule-03", $"Product {UnknownProductId} does not exist.");
        (await ReadAssignedAsync(offerId)).Should().BeEmpty();
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"productIds":[]}""")]
    [InlineData("""{"productIds":null}""")]
    [InlineData("""{"productIds":["abc"]}""")]
    [InlineData("null")]
    public async Task PostProducts_NoUsableList_Returns400(string json)
    {
        using var body = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await SalesClient().PostAsync(Url(UnknownOfferId), body, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task PostProducts_OfferIdZero_Returns400()
    {
        var response = await PostAsync(0, UnknownProductId);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task PostProducts_UnknownOffer_Returns404()
    {
        const int productId = 924005;
        await SeedAsync(924104, [productId]);

        var response = await PostAsync(UnknownOfferId, productId);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task PostProducts_UserWithoutSalesOrAdminRole_Returns403AndAddsNoPair()
    {
        const int offerId = 924105;
        const int productId = 924006;
        await SeedAsync(offerId, [productId]);

        var response = await CreateClientWithRoles(AuthorizationConstants.BuyerRole).PostAsJsonAsync(
            Url(offerId),
            new SpecialOfferProductCreateModel { ProductIds = [productId] },
            TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await ReadAssignedAsync(offerId)).Should().BeEmpty();
    }

    [Fact]
    public async Task DeleteProduct_PairThatNoOrderLineUses_Returns204AndRemovesOnlyThatPair()
    {
        const int offerId = 924106;
        int[] productIds = [924007, 924008];
        await SeedAsync(offerId, productIds);
        (await PostAsync(offerId, productIds)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        var response = await DeleteAsync(offerId, productIds[0]);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        response.Headers.Contains("X-Correlation-Id").Should().BeTrue();
        (await ReadAssignedAsync(offerId)).Should().Equal(productIds[1]);
    }

    [Fact]
    public async Task DeleteProduct_PairThatAnOrderLineUses_Returns409AndKeepsThePair()
    {
        const int offerId = 924107;
        const int productId = 924009;
        await SeedAsync(offerId, [productId]);
        await SeedAsync(context =>
        {
            context.Add(new SpecialOfferProduct { SpecialOfferId = offerId, ProductId = productId });
            context.Add(new SalesOrderDetail
            {
                SalesOrderId = 924201,
                SalesOrderDetailId = 924301,
                OrderQty = 1,
                ProductId = productId,
                SpecialOfferId = offerId,
                UnitPrice = 100m,
                UnitPriceDiscount = 0.1m,
                LineTotal = 90m
            });

            return Task.CompletedTask;
        });

        var response = await DeleteAsync(offerId, productId);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ReadAssignedAsync(offerId)).Should().Equal(productId);
    }

    [Fact]
    public async Task DeleteProduct_NoDiscountOffer_Returns409AndKeepsThePair()
    {
        const int productId = 924010;
        await SeedAsync(924108, [productId]);
        (await PostAsync(SpecialOfferConstants.NoDiscount, productId)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        var response = await DeleteAsync(SpecialOfferConstants.NoDiscount, productId);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ReadAssignedAsync(SpecialOfferConstants.NoDiscount)).Should().Contain(productId);
    }

    [Fact]
    public async Task DeleteProduct_PairNotAssigned_Returns404()
    {
        const int offerId = 924109;
        const int productId = 924011;
        await SeedAsync(offerId, [productId]);

        var response = await DeleteAsync(offerId, productId);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData(0, UnknownProductId)]
    [InlineData(UnknownOfferId, 0)]
    public async Task DeleteProduct_IdZero_Returns400(int offerId, int productId)
    {
        var response = await DeleteAsync(offerId, productId);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task DeleteProduct_UserWithoutSalesOrAdminRole_Returns403AndKeepsThePair()
    {
        const int offerId = 924110;
        const int productId = 924012;
        await SeedAsync(offerId, [productId]);
        (await PostAsync(offerId, productId)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        var response = await CreateClientWithRoles(AuthorizationConstants.BuyerRole)
            .DeleteAsync($"{Url(offerId)}/{productId}", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await ReadAssignedAsync(offerId)).Should().Equal(productId);
    }

    private HttpClient SalesClient() => CreateClientWithRoles(AuthorizationConstants.SalesRole);

    private static string Url(int offerId) => $"/api/v1.0/special-offers/{offerId}/products";

    private Task<HttpResponseMessage> PostAsync(int offerId, params int[] productIds) =>
        SalesClient().PostAsJsonAsync(
            Url(offerId),
            new SpecialOfferProductCreateModel { ProductIds = [.. productIds] },
            TestContext.Current.CancellationToken);

    private Task<HttpResponseMessage> DeleteAsync(int offerId, int productId) =>
        SalesClient().DeleteAsync($"{Url(offerId)}/{productId}", TestContext.Current.CancellationToken);

    private Task SeedAsync(int offerId, int[] productIds) => SeedAsync(context =>
    {
        context.Products.AddRange(productIds.Select(id => new Product
        {
            ProductId = id,
            Name = $"Offer Product Test {id}",
            FinishedGoodsFlag = true
        }));
        context.Add(new SpecialOffer
        {
            SpecialOfferId = offerId,
            Description = $"Offer Product Test {offerId}",
            DiscountPct = 0.1m,
            Type = "Seasonal Discount",
            Category = SpecialOfferConstants.CustomerCategory,
            StartDate = new DateTime(2027, 3, 1),
            EndDate = new DateTime(2027, 3, 31),
            MinQty = 2,
            MaxQty = 10
        });

        return Task.CompletedTask;
    });

    private async Task<int[]> ReadEligibleOfferIdsAsync(int productId)
    {
        var offers = await CreateAuthenticatedClient().GetFromJsonAsync<JsonElement[]>(
            $"/api/v1.0/products/{productId}/eligible-offers?asOf=2027-03-15&quantity=5",
            TestContext.Current.CancellationToken);

        return [.. offers!.Select(x => x.GetProperty("specialOfferId").GetInt32())];
    }

    private async Task<int[]> ReadAssignedAsync(int offerId)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AdventureWorksDbContext>();

        return await context.Set<SpecialOfferProduct>()
            .Where(x => x.SpecialOfferId == offerId)
            .Select(x => x.ProductId)
            .ToArrayAsync(TestContext.Current.CancellationToken);
    }
}
