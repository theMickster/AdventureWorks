using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.IntegrationTests.Setup;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Net;
using System.Text.Json;

namespace AdventureWorks.IntegrationTests.Endpoints;

/// <summary>
/// Integration tests for GET /api/v1/products/{id}/eligible-offers.
/// </summary>
/// <remarks>
/// The database is shared, so the IDs from 921000 to 921999 belong to this class alone.
/// </remarks>
[ExcludeFromCodeCoverage]
public sealed class ProductEligibleOffersEndpointTests(CustomWebApplicationFactory factory)
    : IntegrationTestBase(factory), IAsyncLifetime
{
    private const int ProductId = 921001;
    private const int ProductWithoutOffersId = 921002;
    private const int ProductWithCurrentOfferId = 921003;

    private const int NoDiscountOfferId = 921101;
    private const int VolumeOfferId = 921102;
    private const int HelmetOfferId = 921103;
    private const int CurrentOfferId = 921104;
    private const int CurrentBulkOfferId = 921105;
    private const int ExpiredOfferId = 921106;

    public async ValueTask InitializeAsync() =>
        await SeedAsync(async context =>
        {
            if (await context.Products.AnyAsync(x => x.ProductId == ProductId))
            {
                return;
            }

            context.Products.AddRange(
                new[] { ProductId, ProductWithoutOffersId, ProductWithCurrentOfferId }
                    .Select(id => new Product { ProductId = id, Name = $"Eligible Offer Test {id}" }));

            AddOffer(NoDiscountOfferId, ProductId, 0m, 0, null, "2011-05-01", "2014-11-30");
            AddOffer(VolumeOfferId, ProductId, 0.02m, 11, 14, "2011-05-31", "2014-05-30");
            AddOffer(HelmetOfferId, ProductId, 0.15m, 0, null, "2013-05-30", "2013-06-29");
            AddOffer(CurrentOfferId, ProductWithCurrentOfferId, 0.05m, 1, 1, "2000-01-01", "9999-12-31");
            AddOffer(CurrentBulkOfferId, ProductWithCurrentOfferId, 0.10m, 2, null, "2000-01-01", "9999-12-31");
            AddOffer(ExpiredOfferId, ProductWithCurrentOfferId, 0.20m, 1, null, "2000-01-01", "2001-01-01");

            void AddOffer(
                int offerId, int productId, decimal discount, int minQty, int? maxQty, string start, string end)
            {
                context.Add(new SpecialOffer
                {
                    SpecialOfferId = offerId,
                    Description = $"Eligible Offer {offerId}",
                    DiscountPct = discount,
                    Type = "Volume Discount",
                    Category = "Reseller",
                    MinQty = minQty,
                    MaxQty = maxQty,
                    StartDate = DateTime.Parse(start, CultureInfo.InvariantCulture),
                    EndDate = DateTime.Parse(end, CultureInfo.InvariantCulture)
                });
                context.Add(new SpecialOfferProduct { SpecialOfferId = offerId, ProductId = productId });
            }
        });

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task GetEligibleOffers_QuantityInRange_ReturnsTheVolumeDiscountInDiscountOrder()
    {
        var response = await GetAsync($"{ProductId}/eligible-offers?asOf=2013-06-15&quantity=12");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.Contains("X-Correlation-Id").Should().BeTrue();
        var offers = await ReadArrayAsync(response);
        OfferIds(offers).Should().Equal(HelmetOfferId, VolumeOfferId, NoDiscountOfferId);

        var volume = offers[1];
        volume.GetProperty("description").GetString().Should().Be($"Eligible Offer {VolumeOfferId}");
        volume.GetProperty("type").GetString().Should().Be("Volume Discount");
        volume.GetProperty("category").GetString().Should().Be("Reseller");
        volume.GetProperty("discountPct").GetDecimal().Should().Be(0.02m);
        volume.GetProperty("minQty").GetInt32().Should().Be(11);
        volume.GetProperty("maxQty").GetInt32().Should().Be(14);
        volume.GetProperty("startDate").GetDateTime().Should().Be(new DateTime(2011, 5, 31));
        volume.GetProperty("endDate").GetDateTime().Should().Be(new DateTime(2014, 5, 30));
        offers[0].GetProperty("maxQty").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task GetEligibleOffers_QuantityBelowMinimum_LeavesOutTheVolumeDiscount()
    {
        var response = await GetAsync($"{ProductId}/eligible-offers?asOf=2013-06-15&quantity=5");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        OfferIds(await ReadArrayAsync(response)).Should().Equal(HelmetOfferId, NoDiscountOfferId);
    }

    [Theory]
    [InlineData("921001/eligible-offers?asOf=2010-01-01")]
    [InlineData("921001/eligible-offers")]
    [InlineData("921002/eligible-offers?asOf=2013-06-15")]
    public async Task GetEligibleOffers_NoOfferApplies_Returns200WithEmptyList(string path)
    {
        var response = await GetAsync(path);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ReadArrayAsync(response)).Should().BeEmpty();
    }

    [Theory]
    [InlineData("921003/eligible-offers")]
    [InlineData("921003/eligible-offers?asOf=")]
    public async Task GetEligibleOffers_NoParameters_UsesTodayAndAQuantityOfOne(string path)
    {
        var response = await GetAsync(path);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        OfferIds(await ReadArrayAsync(response)).Should().Equal(CurrentOfferId);
    }

    [Theory]
    [InlineData("921001/eligible-offers?quantity=0", "Quantity must be greater than 0.")]
    [InlineData("921001/eligible-offers?quantity=-1", "Quantity must be greater than 0.")]
    [InlineData("0/eligible-offers", "ProductId must be greater than 0.")]
    [InlineData("921001/eligible-offers?quantity=abc", "A value could not be read.")]
    [InlineData("921001/eligible-offers?quantity=", "A value could not be read.")]
    [InlineData("921001/eligible-offers?quantity=2147483648", "A value could not be read.")]
    [InlineData("921001/eligible-offers?asOf=06/15/2013", "A value could not be read.")]
    [InlineData("921001/eligible-offers?asOf=2013-06-15T10:00:00", "A value could not be read.")]
    public async Task GetEligibleOffers_InvalidRequest_Returns400(string path, string message)
    {
        var response = await GetAsync(path);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).Should().Contain(message);
    }

    [Fact]
    public async Task GetEligibleOffers_UnknownProduct_Returns404()
    {
        var response = await GetAsync("9999999/eligible-offers");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetEligibleOffers_UserWithNoRole_Returns200()
    {
        var response = await CreateClientWithRoles()
            .GetAsync(Url($"{ProductId}/eligible-offers"), TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetEligibleOffers_WithoutAuth_Returns401()
    {
        var response = await CreateAnonymousClient()
            .GetAsync(Url($"{ProductId}/eligible-offers"), TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private static string Url(string path) => $"/api/v1.0/products/{path}";

    private Task<HttpResponseMessage> GetAsync(string path) =>
        CreateAuthenticatedClient().GetAsync(Url(path), TestContext.Current.CancellationToken);

    private static async Task<JsonElement[]> ReadArrayAsync(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return [.. document.RootElement.Clone().EnumerateArray()];
    }

    private static IEnumerable<int> OfferIds(IEnumerable<JsonElement> offers) =>
        offers.Select(x => x.GetProperty("specialOfferId").GetInt32());
}
