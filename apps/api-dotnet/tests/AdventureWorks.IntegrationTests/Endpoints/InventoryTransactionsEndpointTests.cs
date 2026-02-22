using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.Infrastructure.Persistence.DbContexts;
using AdventureWorks.IntegrationTests.Setup;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Text.Json;

namespace AdventureWorks.IntegrationTests.Endpoints;

/// <summary>
/// Integration tests for GET /api/v1/inventory/transactions.
/// </summary>
/// <remarks>
/// The database is shared, so the product and transaction IDs from 916000 to 916999 and transaction dates in 2001
/// belong to this class alone. The ledger needs every archive ID below every live ID, across test classes too,
/// so archive rows here use 9152xx and live rows 9156xx.
/// </remarks>
[ExcludeFromCodeCoverage]
public sealed class InventoryTransactionsEndpointTests(CustomWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    private const string Url = "/api/v1.0/inventory/transactions";

    [Fact]
    public async Task GetAsync_FollowingNextCursorWithoutFilters_ReturnsEveryLiveAndArchivedRowOnce()
    {
        await SeedRowsAsync(916001, liveId: 915601, archiveId: 915201, new DateTime(2001, 1, 10), "S");
        var expected = await ReadAllTransactionIdsAsync();
        var seen = new List<int>();
        int? cursor = null;

        do
        {
            var page = await GetPageAsync($"pageSize=3&cursor={cursor}");
            seen.AddRange(Ids(page));
            var next = page.GetProperty("nextCursor");
            cursor = next.ValueKind == JsonValueKind.Null ? null : next.GetInt32();
        }
        while (cursor is not null && seen.Count <= expected.Count);

        seen.Should().Equal(expected);
    }

    [Fact]
    public async Task GetAsync_TypeAndDateRange_ReturnsOnlyMatchingRowsWithTheirProduct()
    {
        await SeedRowsAsync(916002, liveId: 915611, archiveId: 915211, new DateTime(2001, 3, 31, 23, 59, 0), "W");
        await SeedRowsAsync(916003, liveId: 915612, archiveId: 915212, new DateTime(2001, 3, 15), "S");
        await SeedRowsAsync(916004, liveId: 915613, archiveId: 915213, new DateTime(2001, 4, 1), "W");

        var page = await GetPageAsync("type=W&startDate=2001-03-01&endDate=2001-03-31");

        Ids(page).Should().Equal(915611, 915211);
        page.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("productId").GetInt32())
            .Should().Equal(916002, 916002);
    }

    [Fact]
    public async Task GetAsync_LatestPossibleEndDate_Returns200()
    {
        var page = await GetPageAsync("endDate=9999-12-31");

        page.GetProperty("items").ValueKind.Should().Be(JsonValueKind.Array);
    }

    [Theory]
    [InlineData("type=X", "P (purchase order), S (sales order) or W (work order)")]
    [InlineData("startDate=2001-02-02&endDate=2001-02-01", "StartDate must be less than or equal to EndDate")]
    [InlineData("productId=0", "ProductId must be greater than 0")]
    [InlineData("cursor=0", "Cursor must be greater than 0")]
    [InlineData("productId=abc", "must be whole numbers")]
    [InlineData("cursor=abc", "must be whole numbers")]
    [InlineData("pageSize=abc", "must be whole numbers")]
    [InlineData("startDate=abc", "yyyy-MM-dd")]
    [InlineData("endDate=2001-02-01T10:00:00", "yyyy-MM-dd")]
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

    private async Task<JsonElement> GetPageAsync(string query)
    {
        var response = await CreateAuthenticatedClient()
            .GetAsync($"{Url}?{query}", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private static IEnumerable<int> Ids(JsonElement page) =>
        page.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("transactionId").GetInt32()).ToList();

    private async Task<List<int>> ReadAllTransactionIdsAsync()
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AdventureWorksDbContext>();
        var live = await context.TransactionHistories.Select(x => x.TransactionId)
            .ToListAsync(TestContext.Current.CancellationToken);
        var archive = await context.TransactionHistoryArchives.Select(x => x.TransactionId)
            .ToListAsync(TestContext.Current.CancellationToken);

        return live.Concat(archive).OrderByDescending(x => x).ToList();
    }

    private Task SeedRowsAsync(int productId, int liveId, int archiveId, DateTime date, string type) =>
        SeedAsync(context =>
        {
            context.Products.Add(new Product { ProductId = productId, Name = $"Inventory Ledger Test {productId}" });
            context.TransactionHistories.Add(new TransactionHistory
            {
                TransactionId = liveId,
                ProductId = productId,
                TransactionDate = date,
                TransactionType = type
            });
            context.TransactionHistoryArchives.Add(new TransactionHistoryArchive
            {
                TransactionId = archiveId,
                ProductId = productId,
                TransactionDate = date,
                TransactionType = type
            });
            return Task.CompletedTask;
        });
}
