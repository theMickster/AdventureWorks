using AdventureWorks.Common.Filtering;
using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.Infrastructure.Persistence.Repositories.Production;
using AdventureWorks.Models.Features.Production;
using AdventureWorks.UnitTests.Setup;
using FluentAssertions;

namespace AdventureWorks.UnitTests.Persistence.Repositories.Production;

[ExcludeFromCodeCoverage]
public sealed class TransactionHistoryRepositoryTests : PersistenceUnitTestBase
{
    private readonly TransactionHistoryRepository _sut;

    private static readonly InventoryTransactionSearchModel ProductOne = new() { ProductId = 1 };

    public TransactionHistoryRepositoryTests()
    {
        _sut = new TransactionHistoryRepository(DbContext);
    }

    [Fact]
    public async Task GetTransactionsAsync_continues_from_the_live_table_into_the_archive_newest_first()
    {
        SeedLive(101);
        SeedLive(102);
        SeedLive(103, productId: 2);
        SeedArchive(8);
        SeedArchive(9);
        SeedArchive(10, productId: 2);
        await DbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _sut.GetTransactionsAsync(ProductOne, null, 3, TestContext.Current.CancellationToken);

        result.Select(x => x.TransactionId).Should().Equal(102, 101, 9);
    }

    [Theory]
    [InlineData(102, new[] { 101, 9, 8 })]
    [InlineData(9, new[] { 8 })]
    public async Task GetTransactionsAsync_returns_only_transactions_older_than_the_cursor(
        int cursor,
        int[] expected)
    {
        SeedLive(101);
        SeedLive(102);
        SeedArchive(8);
        SeedArchive(9);
        await DbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _sut.GetTransactionsAsync(ProductOne, cursor, 10, TestContext.Current.CancellationToken);

        result.Select(x => x.TransactionId).Should().Equal(expected);
    }

    [Fact]
    public async Task GetTransactionsAsync_maps_every_field_from_both_tables()
    {
        SeedLive(101);
        SeedArchive(9);
        await DbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _sut.GetTransactionsAsync(ProductOne, null, 10, TestContext.Current.CancellationToken);

        result.Should().BeEquivalentTo(
            [
                new ProductTransactionModel
                {
                    TransactionId = 101,
                    ProductId = 1,
                    TransactionDate = new DateTime(2014, 1, 2),
                    TransactionType = "S",
                    TransactionTypeLabel = "Sales order",
                    Quantity = 3,
                    ActualCost = 4.99m,
                    SourceOrderId = 75104,
                    SourceLineId = 2
                },
                new ProductTransactionModel
                {
                    TransactionId = 9,
                    ProductId = 1,
                    TransactionDate = new DateTime(2012, 3, 4),
                    TransactionType = "P",
                    TransactionTypeLabel = "Purchase order",
                    Quantity = 550,
                    ActualCost = 1.25m,
                    SourceOrderId = 412,
                    SourceLineId = 7
                }
            ],
            options => options.WithStrictOrdering());
    }

    [Fact]
    public async Task GetTransactionsAsync_without_filters_returns_every_product_from_both_tables()
    {
        SeedLive(101);
        SeedLive(102, productId: 2);
        SeedArchive(8);
        SeedArchive(9, productId: 2);
        await DbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _sut.GetTransactionsAsync(new(), null, 10, TestContext.Current.CancellationToken);

        result.Select(x => x.TransactionId).Should().Equal(102, 101, 9, 8);
    }

    [Fact]
    public async Task GetTransactionsAsync_combines_type_product_and_date_filters_across_both_tables()
    {
        var inRange = new DateTime(2013, 7, 15);
        var outOfRange = new DateTime(2013, 8, 15);
        SeedLive(101, type: "W", date: inRange);
        SeedLive(102, type: "S", date: inRange);
        SeedLive(103, productId: 2, type: "W", date: inRange);
        SeedLive(104, type: "W", date: outOfRange);
        SeedArchive(6, type: "W", date: inRange);
        SeedArchive(7, type: "P", date: inRange);
        SeedArchive(8, productId: 2, type: "W", date: inRange);
        SeedArchive(9, type: "W", date: outOfRange);
        await DbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        var searchModel = new InventoryTransactionSearchModel
        {
            ProductId = 1,
            TransactionType = "W",
            StartDate = new DateOnly(2013, 7, 1),
            EndDate = new DateOnly(2013, 7, 31)
        };

        var result = await _sut.GetTransactionsAsync(searchModel, null, 10, TestContext.Current.CancellationToken);

        result.Select(x => x.TransactionId).Should().Equal(101, 6);
    }

    [Fact]
    public async Task GetTransactionsAsync_date_range_includes_the_whole_of_both_end_days()
    {
        SeedLive(101, date: new DateTime(2013, 6, 30, 23, 59, 0));
        SeedLive(102, date: new DateTime(2013, 7, 1));
        SeedLive(103, date: new DateTime(2013, 7, 31, 23, 59, 0));
        SeedLive(104, date: new DateTime(2013, 8, 1));
        await DbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        var searchModel = new InventoryTransactionSearchModel
        {
            StartDate = new DateOnly(2013, 7, 1),
            EndDate = new DateOnly(2013, 7, 31)
        };

        var result = await _sut.GetTransactionsAsync(searchModel, null, 10, TestContext.Current.CancellationToken);

        result.Select(x => x.TransactionId).Should().Equal(103, 102);
    }

    private void SeedLive(int transactionId, int productId = 1, string type = "S", DateTime? date = null) =>
        DbContext.TransactionHistories.Add(new TransactionHistory
        {
            TransactionId = transactionId,
            ProductId = productId,
            TransactionDate = date ?? new DateTime(2014, 1, 2),
            TransactionType = type,
            Quantity = 3,
            ActualCost = 4.99m,
            ReferenceOrderId = 75104,
            ReferenceOrderLineId = 2
        });

    private void SeedArchive(int transactionId, int productId = 1, string type = "P", DateTime? date = null) =>
        DbContext.TransactionHistoryArchives.Add(new TransactionHistoryArchive
        {
            TransactionId = transactionId,
            ProductId = productId,
            TransactionDate = date ?? new DateTime(2012, 3, 4),
            TransactionType = type,
            Quantity = 550,
            ActualCost = 1.25m,
            ReferenceOrderId = 412,
            ReferenceOrderLineId = 7
        });
}
