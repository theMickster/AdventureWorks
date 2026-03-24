using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.IntegrationTests.Setup;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Text.Json;

namespace AdventureWorks.IntegrationTests.Endpoints;

/// <summary>
/// Integration tests for GET /api/v1/product-models/{id}/descriptions.
/// </summary>
/// <remarks>
/// The database is shared, so the IDs from 921000 to 921999 belong to this class alone.
/// </remarks>
[ExcludeFromCodeCoverage]
public sealed class ProductModelDescriptionsEndpointTests(CustomWebApplicationFactory factory)
    : IntegrationTestBase(factory), IAsyncLifetime
{
    private const int DescribedModelId = 921001;
    private const int UndescribedModelId = 921002;

    private const string DescriptionsUrl = "/api/v1.0/product-models/921001/descriptions";

    private static readonly string[] Cultures = ["ar", "en", "fr", "he", "th", "zh-cht"];

    public async ValueTask InitializeAsync() =>
        await SeedAsync(async context =>
        {
            if (await context.ProductModels.AnyAsync(x => x.ProductModelId == DescribedModelId))
            {
                return;
            }

            context.ProductModels.AddRange(Model(DescribedModelId), Model(UndescribedModelId));
            context.Set<ProductModelProductDescriptionCulture>().AddRange(Cultures.Select((culture, index) =>
                new ProductModelProductDescriptionCulture
                {
                    ProductModelId = DescribedModelId,
                    // Padded as nchar(6) is on SQL Server.
                    CultureId = culture.PadRight(6),
                    ProductDescription = new ProductDescription
                    {
                        ProductDescriptionId = 921101 + index,
                        Description = $"Description in {culture}"
                    }
                }));
        });

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Theory]
    [InlineData("")]
    [InlineData("?culture=")]
    [InlineData("?culture=%20%20")]
    public async Task GetDescriptions_NoCulture_Returns200WithAllSixCultures(string query)
    {
        var body = await GetJsonAsync(DescriptionsUrl + query);

        body.EnumerateArray().Select(x => x.GetProperty("culture").GetString())
            .Should().Equal(Cultures);
    }

    [Theory]
    [InlineData("fr", "fr")]
    [InlineData("FR", "fr")]
    [InlineData("fr%20%20%20%20", "fr")]
    [InlineData("zh-CHT", "zh-cht")]
    public async Task GetDescriptions_OneCulture_Returns200WithThatDescription(string culture, string expected)
    {
        var body = await GetJsonAsync($"{DescriptionsUrl}?culture={culture}");

        body.GetArrayLength().Should().Be(1);
        body[0].GetProperty("culture").GetString().Should().Be(expected);
        body[0].GetProperty("description").GetString().Should().Be($"Description in {expected}");
        body[0].EnumerateObject().Select(x => x.Name).Should().BeEquivalentTo("culture", "description");
    }

    [Theory]
    [InlineData("es")]
    [InlineData("fr-FR")]
    [InlineData("%25")]
    public async Task GetDescriptions_CultureWithoutText_Returns200WithEmptyList(string culture)
    {
        var body = await GetJsonAsync($"{DescriptionsUrl}?culture={culture}");

        body.GetArrayLength().Should().Be(0);
    }

    [Fact]
    public async Task GetDescriptions_ModelWithoutDescriptions_Returns200WithEmptyList()
    {
        var body = await GetJsonAsync($"/api/v1.0/product-models/{UndescribedModelId}/descriptions");

        body.GetArrayLength().Should().Be(0);
    }

    [Theory]
    [InlineData(9999999, HttpStatusCode.NotFound, "Product model with ID 9999999 not found.")]
    [InlineData(0, HttpStatusCode.BadRequest, "A valid product model id must be specified.")]
    public async Task GetDescriptions_UnusableId_ReturnsTheError(int id, HttpStatusCode expected, string message)
    {
        var response = await CreateAuthenticatedClient().GetAsync(
            $"/api/v1.0/product-models/{id}/descriptions", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(expected);
        response.Headers.Contains("X-Correlation-Id").Should().BeTrue();
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).Should().Contain(message);
    }

    [Fact]
    public async Task GetDescriptions_UserWithNoRole_Returns200()
    {
        var response = await CreateClientWithRoles().GetAsync(DescriptionsUrl, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetDescriptions_WithoutAuth_Returns401()
    {
        var response = await CreateAnonymousClient().GetAsync(DescriptionsUrl, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private static ProductModel Model(int id) => new() { ProductModelId = id, Name = $"Description Test {id}" };

    private async Task<JsonElement> GetJsonAsync(string url)
    {
        var response = await CreateAuthenticatedClient().GetAsync(url, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.Contains("X-Correlation-Id").Should().BeTrue();
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return document.RootElement.Clone();
    }
}
