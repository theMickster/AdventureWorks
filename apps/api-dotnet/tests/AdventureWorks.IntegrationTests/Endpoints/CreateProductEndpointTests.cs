using AdventureWorks.Common.Constants;
using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.Infrastructure.Persistence.DbContexts;
using AdventureWorks.IntegrationTests.Setup;
using AdventureWorks.Models.Features.Production;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;

namespace AdventureWorks.IntegrationTests.Endpoints;

/// <summary>
/// Integration tests for POST /api/v1/products.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class CreateProductEndpointTests(CustomWebApplicationFactory factory) : IntegrationTestBase(factory)
{
    private const string ProductsUrl = "/api/v1.0/products";

    [Fact]
    public async Task PostProduct_ValidRequest_Returns201AndGivesTheProductTheNoDiscountOffer()
    {
        var response = await PostAsync(Request("CP-1076-OK", listPrice: 25m));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Contains("X-Correlation-Id").Should().BeTrue();
        var created = await DeserializeAsync<ProductDetailModel>(response);

        await using var scope = Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AdventureWorksDbContext>();
        var offers = await context.Set<SpecialOfferProduct>()
            .AsNoTracking()
            .Where(x => x.ProductId == created!.Id)
            .ToListAsync(TestContext.Current.CancellationToken);

        offers.Should().ContainSingle().Which.SpecialOfferId.Should().Be(SpecialOfferConstants.NoDiscount);
    }

    [Fact]
    public async Task PostProduct_NegativeListPrice_Returns400AndSavesNoProduct()
    {
        const string productNumber = "CP-1076-BAD";

        var response = await PostAsync(Request(productNumber, listPrice: -1m));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        await using var scope = Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AdventureWorksDbContext>();
        var saved = await context.Products
            .AnyAsync(x => x.ProductNumber == productNumber, TestContext.Current.CancellationToken);

        saved.Should().BeFalse();
    }

    private Task<HttpResponseMessage> PostAsync(ProductCreateModel model) =>
        CreateAuthenticatedClient().PostAsJsonAsync(ProductsUrl, model, TestContext.Current.CancellationToken);

    private static ProductCreateModel Request(string productNumber, decimal listPrice) => new()
    {
        Name = $"Create Product Test {productNumber}",
        ProductNumber = productNumber,
        SafetyStockLevel = 100,
        ReorderPoint = 75,
        StandardCost = 10m,
        ListPrice = listPrice,
        SellStartDate = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
    };
}
