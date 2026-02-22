using AdventureWorks.Application.Features.Production.Queries;
using AdventureWorks.Application.Features.Production.Validators;
using AdventureWorks.Application.PersistenceContracts.Repositories.Production;
using AdventureWorks.Common.Filtering;
using FluentAssertions;
using FluentValidation;
using Moq;

namespace AdventureWorks.UnitTests.Application.Features.Production.Queries;

public sealed class ReadInventoryTransactionListQueryHandlerTests
{
    private readonly Mock<ITransactionHistoryRepository> _mockTransactionHistoryRepository = new();
    private readonly ReadInventoryTransactionListQueryHandler _sut;

    public ReadInventoryTransactionListQueryHandlerTests()
    {
        _sut = new ReadInventoryTransactionListQueryHandler(
            _mockTransactionHistoryRepository.Object,
            new ReadInventoryTransactionListQueryValidator());
    }

    [Fact]
    public async Task Handle_passes_the_filters_cursor_and_page_size_to_the_repository()
    {
        var searchModel = new InventoryTransactionSearchModel { ProductId = 870, TransactionType = "S" };
        _mockTransactionHistoryRepository
            .Setup(x => x.GetTransactionsAsync(searchModel, 50, 3, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        await _sut.Handle(
            new ReadInventoryTransactionListQuery { SearchModel = searchModel, Cursor = 50, PageSize = 2 },
            CancellationToken.None);

        _mockTransactionHistoryRepository.Verify(
            x => x.GetTransactionsAsync(searchModel, 50, 3, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_throws_ValidationException_without_reading_when_the_query_is_invalid()
    {
        var act = async () => await _sut.Handle(
            new ReadInventoryTransactionListQuery { Cursor = 0 },
            CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
        _mockTransactionHistoryRepository.VerifyNoOtherCalls();
    }
}
