using AdventureWorks.Application.Features.Production.Queries;
using AdventureWorks.Application.PersistenceContracts.Repositories.Production;
using AdventureWorks.Common.Filtering;
using AdventureWorks.Models.Features.Production;
using FluentAssertions;
using Moq;

namespace AdventureWorks.UnitTests.Application.Features.Production.Queries;

public sealed class ReadProductTransactionListQueryHandlerTests
{
    private static readonly InventoryTransactionSearchModel ProductOne = new() { ProductId = 1 };

    private readonly Mock<IProductRepository> _mockProductRepository = new();
    private readonly Mock<ITransactionHistoryRepository> _mockTransactionHistoryRepository = new();
    private readonly ReadProductTransactionListQueryHandler _sut;

    public ReadProductTransactionListQueryHandlerTests()
    {
        _mockProductRepository.Setup(x => x.ExistsAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _sut = new ReadProductTransactionListQueryHandler(
            _mockProductRepository.Object,
            _mockTransactionHistoryRepository.Object);
    }

    [Theory]
    [InlineData(3, 2, 8)]
    [InlineData(2, 2, null)]
    public async Task Handle_returns_a_next_cursor_only_when_more_rows_follow_the_page(
        int rowsFound,
        int expectedItems,
        int? expectedNextCursor)
    {
        var rows = Enumerable.Range(0, rowsFound)
            .Select(i => new ProductTransactionModel { TransactionId = 9 - i })
            .ToList();
        _mockTransactionHistoryRepository
            .Setup(x => x.GetTransactionsAsync(ProductOne, 50, 3, It.IsAny<CancellationToken>()))
            .ReturnsAsync(rows);

        var result = await _sut.Handle(
            new ReadProductTransactionListQuery { ProductId = 1, Cursor = 50, PageSize = 2 },
            CancellationToken.None);

        result.Items.Should().Equal(rows.Take(expectedItems));
        result.NextCursor.Should().Be(expectedNextCursor);
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(101, 101)]
    public async Task Handle_clamps_the_page_size(int pageSize, int expectedTake)
    {
        _mockTransactionHistoryRepository
            .Setup(x => x.GetTransactionsAsync(ProductOne, null, expectedTake, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        await _sut.Handle(
            new ReadProductTransactionListQuery { ProductId = 1, PageSize = pageSize },
            CancellationToken.None);

        _mockTransactionHistoryRepository.Verify(
            x => x.GetTransactionsAsync(ProductOne, null, expectedTake, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_throws_KeyNotFoundException_without_reading_transactions_when_product_does_not_exist()
    {
        var act = async () => await _sut.Handle(
            new ReadProductTransactionListQuery { ProductId = 9999999 },
            CancellationToken.None);

        await act.Should().ThrowAsync<KeyNotFoundException>().WithMessage("Product with ID 9999999 not found.");
        _mockTransactionHistoryRepository.VerifyNoOtherCalls();
    }
}
