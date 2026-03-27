using AdventureWorks.Common.Constants;
using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.Infrastructure.Persistence.DbContexts;
using AdventureWorks.IntegrationTests.Setup;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Text;
using System.Text.Json;

namespace AdventureWorks.IntegrationTests.Endpoints;

/// <summary>
/// Integration tests for POST /api/v1/sales-orders/quote.
/// </summary>
/// <remarks>
/// The database is shared, so the IDs from 922000 to 922999 belong to this class alone.
/// </remarks>
[ExcludeFromCodeCoverage]
public sealed class SalesOrderQuoteEndpointTests(CustomWebApplicationFactory factory)
    : IntegrationTestBase(factory), IAsyncLifetime
{
    private const string Url = "/api/v1.0/sales-orders/quote";

    private const int ProductId = 922001;
    private const int ProductWithResellerOffersId = 922002;
    private const int EndedProductId = 922003;

    private const int NoDiscountOfferId = 922101;
    private const int FivePercentOfferId = 922102;
    private const int TenPercentOfferId = 922103;
    private const int ExpiredOfferId = 922104;
    private const int FutureOfferId = 922105;

    private const int IndividualId = 922201;
    private const int StoreId = 922202;
    private const int StoreWithoutPersonId = 922203;

    public async ValueTask InitializeAsync() =>
        await SeedAsync(async context =>
        {
            if (await context.Products.AnyAsync(x => x.ProductId == ProductId))
            {
                return;
            }

            context.Products.AddRange(
                NewProduct(ProductId, null),
                NewProduct(ProductWithResellerOffersId, null),
                NewProduct(EndedProductId, new DateTime(2013, 5, 29)));

            context.AddRange(
                new CustomerEntity { CustomerId = IndividualId, PersonId = 922301, AccountNumber = "AW00922201" },
                new CustomerEntity
                {
                    CustomerId = StoreId,
                    PersonId = 922302,
                    StoreId = 922401,
                    AccountNumber = "AW00922202"
                },
                new CustomerEntity
                {
                    CustomerId = StoreWithoutPersonId,
                    StoreId = 922402,
                    AccountNumber = "AW00922203"
                });

            AddOffer(NoDiscountOfferId, 0m, SpecialOfferConstants.NoDiscountCategory, 2000, 9999,
                ProductId, ProductWithResellerOffersId, EndedProductId);
            AddOffer(FivePercentOfferId, 0.05m, SpecialOfferConstants.ResellerCategory, 2000, 9999,
                ProductWithResellerOffersId);
            AddOffer(TenPercentOfferId, 0.10m, SpecialOfferConstants.ResellerCategory, 2000, 9999,
                ProductWithResellerOffersId);
            AddOffer(ExpiredOfferId, 0.40m, SpecialOfferConstants.ResellerCategory, 2000, 2001,
                ProductWithResellerOffersId);
            AddOffer(FutureOfferId, 0.50m, SpecialOfferConstants.ResellerCategory, 9998, 9999,
                ProductWithResellerOffersId);

            void AddOffer(
                int offerId, decimal discount, string category, int startYear, int endYear, params int[] productIds)
            {
                context.Add(new SpecialOffer
                {
                    SpecialOfferId = offerId,
                    Description = offerId == NoDiscountOfferId ? "No Discount" : $"Quote Offer {offerId}",
                    DiscountPct = discount,
                    Type = "Volume Discount",
                    Category = category,
                    StartDate = new DateTime(startYear, 1, 1),
                    EndDate = new DateTime(endYear, 12, 31)
                });
                context.AddRange(productIds.Select(
                    productId => new SpecialOfferProduct { SpecialOfferId = offerId, ProductId = productId }));
            }
        });

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Quote_Individual_PaysListPriceWithNoDiscount()
    {
        var response = await QuoteAsync(IndividualId, ProductId, 1);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.Contains("X-Correlation-Id").Should().BeTrue();

        var quote = await ReadAsync(response);
        quote.GetProperty("customerId").GetInt32().Should().Be(IndividualId);
        quote.GetProperty("subTotal").GetDecimal().Should().Be(2294.99m);

        var line = quote.GetProperty("lines").EnumerateArray().Should().ContainSingle().Subject;
        line.GetProperty("productId").GetInt32().Should().Be(ProductId);
        line.GetProperty("quantity").GetInt32().Should().Be(1);
        line.GetProperty("unitPrice").GetDecimal().Should().Be(2294.99m);
        line.GetProperty("unitPriceDiscount").GetDecimal().Should().Be(0m);
        line.GetProperty("lineTotal").GetDecimal().Should().Be(2294.99m);
        line.GetProperty("specialOfferId").GetInt32().Should().Be(NoDiscountOfferId);
        line.GetProperty("specialOfferDescription").GetString().Should().Be("No Discount");
    }

    [Fact]
    public async Task Quote_Store_PaysTheDealerPrice()
    {
        var response = await QuoteAsync(StoreId, ProductId, 1);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var line = (await ReadAsync(response)).GetProperty("lines")[0];
        line.GetProperty("unitPrice").GetDecimal().Should().Be(1376.994m);
    }

    [Fact]
    public async Task Quote_Store_GetsTheBestOfferValidTodayAndNoOther()
    {
        var response = await QuoteAsync(StoreId, ProductWithResellerOffersId, 2);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var quote = await ReadAsync(response);
        var line = quote.GetProperty("lines")[0];
        line.GetProperty("specialOfferId").GetInt32().Should().Be(TenPercentOfferId);
        line.GetProperty("unitPriceDiscount").GetDecimal().Should().Be(0.10m);
        line.GetProperty("lineTotal").GetDecimal().Should().Be(2478.5892m);
        quote.GetProperty("subTotal").GetDecimal().Should().Be(2478.5892m);
    }

    [Fact]
    public async Task Quote_Individual_DoesNotGetAResellerOffer()
    {
        var response = await QuoteAsync(IndividualId, ProductWithResellerOffersId, 1);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var line = (await ReadAsync(response)).GetProperty("lines")[0];
        line.GetProperty("specialOfferId").GetInt32().Should().Be(NoDiscountOfferId);
        line.GetProperty("unitPrice").GetDecimal().Should().Be(2294.99m);
    }

    [Fact]
    public async Task Quote_ProductNoLongerSold_Returns400NamingTheProduct()
    {
        var response = await QuoteAsync(IndividualId, EndedProductId, 1);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var error = (await ReadAsync(response))[0];
        error.GetProperty("errorCode").GetString().Should().Be("Rule-10");
        error.GetProperty("propertyName").GetString().Should().Be("Lines[0].ProductId");
        error.GetProperty("errorMessage").GetString().Should().Contain($"Quote Product {EndedProductId}");
    }

    [Fact]
    public async Task Quote_StoreWithNoPerson_Returns400SayingTheCustomerCannotOrder()
    {
        var response = await QuoteAsync(StoreWithoutPersonId, ProductId, 1);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var error = (await ReadAsync(response))[0];
        error.GetProperty("errorCode").GetString().Should().Be("Rule-08");
        error.GetProperty("errorMessage").GetString().Should().Contain("cannot order");
    }

    [Fact]
    public async Task Quote_CallerSendsAPrice_ItIsIgnored()
    {
        var response = await PostAsync(
            $$"""{"customerId":{{IndividualId}},"lines":[{"productId":{{ProductId}},"quantity":1,"unitPrice":0.01}]}""");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ReadAsync(response)).GetProperty("subTotal").GetDecimal().Should().Be(2294.99m);
    }

    [Theory]
    [InlineData("""{"customerId":922201,"lines":[{"productId":922001,"quantity":0}]}""", "Rule-06")]
    [InlineData("""{"customerId":922201,"lines":[{"productId":922001,"quantity":32768}]}""", "Rule-06")]
    [InlineData("""{"customerId":922201,"lines":[{"productId":922001}]}""", "Rule-06")]
    [InlineData("""{"customerId":922201,"lines":[]}""", "Rule-02")]
    [InlineData("""{"customerId":922201}""", "Rule-02")]
    [InlineData("""{"customerId":922201,"lines":[null]}""", "Rule-04")]
    [InlineData("""{"lines":[{"productId":922001,"quantity":1}]}""", "Rule-01")]
    [InlineData("""{"customerId":922999,"lines":[{"productId":922001,"quantity":1}]}""", "Rule-07")]
    [InlineData("""{"customerId":922201,"lines":[{"productId":922999,"quantity":1}]}""", "Rule-09")]
    public async Task Quote_RequestThatBreaksARule_Returns400WithItsCode(string body, string errorCode)
    {
        var response = await PostAsync(body);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ReadAsync(response))[0].GetProperty("errorCode").GetString().Should().Be(errorCode);
    }

    [Theory]
    [InlineData("""{"customerId":922201,"lines":[{"productId":922001,"quantity":"abc"}]}""")]
    [InlineData("""{"customerId":922201,"lines":[{"productId":922001,"quantity":1.5}]}""")]
    [InlineData("""{"customerId":922201,"lines":[{"productId":922001,"quantity":null}]}""")]
    [InlineData("""{"customerId":922201,"lines":null}""")]
    [InlineData("""{"customerId":922201,"lines":""")]
    [InlineData("")]
    public async Task Quote_BodyThatCannotBeRead_Returns400(string body)
    {
        var response = await PostAsync(body);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))
            .Should().Contain("could not be read");
    }

    [Fact]
    public async Task Quote_WritesNothing()
    {
        var before = await CountOrderRowsAsync();

        var response = await QuoteAsync(IndividualId, ProductId, 3);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await CountOrderRowsAsync()).Should().Be(before);
    }

    [Fact]
    public async Task Quote_UserWithNoRole_Returns200()
    {
        var response = await CreateClientWithRoles().PostAsync(
            Url, Json(Body(IndividualId, ProductId, 1)), TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Quote_WithoutAuth_Returns401()
    {
        var response = await CreateAnonymousClient().PostAsync(
            Url, Json(Body(IndividualId, ProductId, 1)), TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private static Product NewProduct(int productId, DateTime? sellEndDate) =>
        new()
        {
            ProductId = productId,
            Name = $"Quote Product {productId}",
            ListPrice = 2294.99m,
            FinishedGoodsFlag = true,
            SellEndDate = sellEndDate
        };

    private Task<HttpResponseMessage> QuoteAsync(int customerId, int productId, int quantity) =>
        PostAsync(Body(customerId, productId, quantity));

    private Task<HttpResponseMessage> PostAsync(string body) =>
        CreateAuthenticatedClient().PostAsync(Url, Json(body), TestContext.Current.CancellationToken);

    private static string Body(int customerId, int productId, int quantity) =>
        $$"""{"customerId":{{customerId}},"lines":[{"productId":{{productId}},"quantity":{{quantity}}}]}""";

    private static StringContent Json(string body) => new(body, Encoding.UTF8, "application/json");

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return document.RootElement.Clone();
    }

    private async Task<int> CountOrderRowsAsync()
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AdventureWorksDbContext>();

        return await context.Set<SalesOrderHeader>().CountAsync(TestContext.Current.CancellationToken)
            + await context.Set<SalesOrderDetail>().CountAsync(TestContext.Current.CancellationToken);
    }
}
