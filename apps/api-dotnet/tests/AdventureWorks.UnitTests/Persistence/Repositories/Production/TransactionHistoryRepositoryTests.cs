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

    public TransactionHistoryRepositoryTests()
    {
        _sut = new TransactionHistoryRepository(DbContext);
    }

    [Fact]
    public async Task GetProductTransactionsAsync_continues_from_the_live_table_into_the_archive_newest_first()
    {
        SeedLive(101);
        SeedLive(102);
        SeedLive(103, productId: 2);
        SeedArchive(8);
        SeedArchive(9);
        SeedArchive(10, productId: 2);
        await DbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _sut.GetProductTransactionsAsync(1, null, 3, TestContext.Current.CancellationToken);

        result.Select(x => x.TransactionId).Should().Equal(102, 101, 9);
    }

    [Theory]
    [InlineData(102, new[] { 101, 9, 8 })]
    [InlineData(9, new[] { 8 })]
    public async Task GetProductTransactionsAsync_returns_only_transactions_older_than_the_cursor(
        int cursor,
        int[] expected)
    {
        SeedLive(101);
        SeedLive(102);
        SeedArchive(8);
        SeedArchive(9);
        await DbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _sut.GetProductTransactionsAsync(1, cursor, 10, TestContext.Current.CancellationToken);

        result.Select(x => x.TransactionId).Should().Equal(expected);
    }

    [Fact]
    public async Task GetProductTransactionsAsync_maps_every_field_from_both_tables()
    {
        SeedLive(101);
        SeedArchive(9);
        await DbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _sut.GetProductTransactionsAsync(1, null, 10, TestContext.Current.CancellationToken);

        result.Should().BeEquivalentTo(
            [
                new ProductTransactionModel
                {
                    TransactionId = 101,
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

    private void SeedLive(int transactionId, int productId = 1) =>
        DbContext.TransactionHistories.Add(new TransactionHistory
        {
            TransactionId = transactionId,
            ProductId = productId,
            TransactionDate = new DateTime(2014, 1, 2),
            TransactionType = "S",
            Quantity = 3,
            ActualCost = 4.99m,
            ReferenceOrderId = 75104,
            ReferenceOrderLineId = 2
        });

    private void SeedArchive(int transactionId, int productId = 1) =>
        DbContext.TransactionHistoryArchives.Add(new TransactionHistoryArchive
        {
            TransactionId = transactionId,
            ProductId = productId,
            TransactionDate = new DateTime(2012, 3, 4),
            TransactionType = "P",
            Quantity = 550,
            ActualCost = 1.25m,
            ReferenceOrderId = 412,
            ReferenceOrderLineId = 7
        });
}
