using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.IntegrationTests.Setup;
using FluentAssertions;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Text.Json;

namespace AdventureWorks.IntegrationTests.Endpoints;

/// <summary>
/// Integration tests for GET /api/v1/products/{id}/transactions.
/// </summary>
/// <remarks>
/// The database is shared, so the product and transaction IDs from 915000 to 915999 belong to this class alone.
/// </remarks>
[ExcludeFromCodeCoverage]
public sealed class ProductTransactionsEndpointTests(CustomWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task GetAsync_FollowingNextCursor_ReturnsEveryLiveAndArchivedRowOnce()
    {
        await SeedProductAsync(915001, live: [915502, 915503], archive: [915101, 915102, 915103]);
        var seen = new List<int>();
        int? cursor = null;

        do
        {
            // Two per page, so the live rows exactly fill the first one.
            var page = await GetPageAsync(915001, $"pageSize=2&cursor={cursor}");
            seen.AddRange(Ids(page));
            var next = page.GetProperty("nextCursor");
            cursor = next.ValueKind == JsonValueKind.Null ? null : next.GetInt32();
        }
        while (cursor is not null && seen.Count <= 5);

        seen.Should().Equal(915503, 915502, 915103, 915102, 915101);
    }

    [Fact]
    public async Task GetAsync_RowWrittenAfterTheFirstPage_DoesNotRepeatARow()
    {
        await SeedProductAsync(915002, live: [915511, 915512, 915513], archive: []);
        var first = await GetPageAsync(915002, "pageSize=2");

        await SeedAsync(context =>
        {
            context.TransactionHistories.Add(Live(915514, 915002));
            return Task.CompletedTask;
        });
        var second = await GetPageAsync(915002, $"pageSize=2&cursor={first.GetProperty("nextCursor").GetInt32()}");

        Ids(first).Should().Equal(915513, 915512);
        Ids(second).Should().Equal(915511);
    }

    [Fact]
    public async Task GetAsync_ProductWithoutTransactions_Returns200WithEmptyPage()
    {
        await SeedProductAsync(915003, live: [], archive: []);

        var page = await GetPageAsync(915003, string.Empty);

        page.GetProperty("items").GetArrayLength().Should().Be(0);
        page.GetProperty("nextCursor").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Theory]
    [InlineData("9999999/transactions", HttpStatusCode.NotFound)]
    [InlineData("0/transactions", HttpStatusCode.BadRequest)]
    [InlineData("915001/transactions?cursor=abc", HttpStatusCode.BadRequest)]
    [InlineData("915001/transactions?cursor=0", HttpStatusCode.BadRequest)]
    [InlineData("915001/transactions?cursor=99999999999", HttpStatusCode.BadRequest)]
    [InlineData("915001/transactions?pageSize=abc", HttpStatusCode.BadRequest)]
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
            .GetAsync("/api/v1.0/products/915001/transactions", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private async Task<JsonElement> GetPageAsync(int productId, string query)
    {
        var response = await CreateAuthenticatedClient().GetAsync(
            $"/api/v1.0/products/{productId}/transactions?{query}", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private static IEnumerable<int> Ids(JsonElement page) =>
        page.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("transactionId").GetInt32()).ToList();

    private Task SeedProductAsync(int productId, int[] live, int[] archive) => SeedAsync(context =>
    {
        context.Products.Add(new Product { ProductId = productId, Name = $"Product Transactions Test {productId}" });
        context.TransactionHistories.AddRange(live.Select(id => Live(id, productId)));
        context.TransactionHistoryArchives.AddRange(archive.Select(id => new TransactionHistoryArchive
        {
            TransactionId = id,
            ProductId = productId,
            TransactionType = "S"
        }));
        return Task.CompletedTask;
    });

    private static TransactionHistory Live(int transactionId, int productId) => new()
    {
        TransactionId = transactionId,
        ProductId = productId,
        TransactionType = "S"
    };
}
