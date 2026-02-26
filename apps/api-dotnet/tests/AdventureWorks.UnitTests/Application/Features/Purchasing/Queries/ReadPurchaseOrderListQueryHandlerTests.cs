using AdventureWorks.Application.Features.Purchasing.Queries;
using AdventureWorks.Application.Features.Purchasing.Validators;
using AdventureWorks.Application.PersistenceContracts.Repositories.Purchasing;
using AdventureWorks.Common.Filtering;
using AdventureWorks.Models.Features.Purchasing;
using FluentAssertions;
using FluentValidation;
using Moq;

namespace AdventureWorks.UnitTests.Application.Features.Purchasing.Queries;

public sealed class ReadPurchaseOrderListQueryHandlerTests
{
    private readonly Mock<IPurchaseOrderRepository> _mockPurchaseOrderRepository = new();
    private readonly ReadPurchaseOrderListQueryHandler _sut;

    public ReadPurchaseOrderListQueryHandlerTests()
    {
        _sut = new ReadPurchaseOrderListQueryHandler(
            _mockPurchaseOrderRepository.Object,
            new ReadPurchaseOrderListQueryValidator());
    }

    [Fact]
    public async Task Handle_returns_the_rows_and_total_with_the_requested_paging()
    {
        var parameters = new PurchaseOrderParameter { PageNumber = 2, PageSize = 1 };
        var order = new PurchaseOrderReceiptSummaryModel { PurchaseOrderId = 4 };
        _mockPurchaseOrderRepository
            .Setup(x => x.SearchPurchaseOrdersAsync(parameters, It.IsAny<CancellationToken>()))
            .ReturnsAsync(([order], 3));

        var result = await _sut.Handle(
            new ReadPurchaseOrderListQuery { Parameters = parameters },
            CancellationToken.None);

        result.PageNumber.Should().Be(2);
        result.PageSize.Should().Be(1);
        result.TotalRecords.Should().Be(3);
        result.Results.Should().Equal(order);
    }

    [Fact]
    public async Task Handle_throws_ValidationException_without_reading_when_the_query_is_invalid()
    {
        var act = async () => await _sut.Handle(
            new ReadPurchaseOrderListQuery { Parameters = new PurchaseOrderParameter { Status = 9 } },
            CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
        _mockPurchaseOrderRepository.VerifyNoOtherCalls();
    }
}
