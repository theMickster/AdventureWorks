using AdventureWorks.Application.Exceptions;
using AdventureWorks.Application.Features.Dashboard.Notifications;
using AdventureWorks.Application.Features.Sales.Commands;
using AdventureWorks.Application.PersistenceContracts.Repositories;
using AdventureWorks.Common.Constants;
using AdventureWorks.Domain.Entities.Sales;
using MediatR;

namespace AdventureWorks.UnitTests.Application.Features.Sales.Commands;

[ExcludeFromCodeCoverage]
public sealed class DeleteSpecialOfferProductCommandHandlerTests : UnitTestBase
{
    private const int OfferId = 7;
    private const int ProductId = 776;

    private readonly Mock<ISpecialOfferRepository> _mockRepository = new();
    private readonly Mock<IPublisher> _mockPublisher = new();
    private readonly SpecialOfferProduct _pair = new() { SpecialOfferId = OfferId, ProductId = ProductId };
    private readonly DeleteSpecialOfferProductCommandHandler _sut;

    public DeleteSpecialOfferProductCommandHandlerTests()
    {
        _mockRepository
            .Setup(x => x.GetProductAsync(OfferId, ProductId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_pair);

        _sut = new DeleteSpecialOfferProductCommandHandler(_mockRepository.Object, _mockPublisher.Object);
    }

    [Fact]
    public async Task Handle_removes_the_pair_and_publishes_a_notification()
    {
        await _sut.Handle(Command(OfferId, ProductId), TestContext.Current.CancellationToken);

        _mockRepository.Verify(x => x.RemoveProductAsync(_pair, It.IsAny<CancellationToken>()), Times.Once);
        _mockPublisher.Verify(
            x => x.Publish(
                It.Is<EntityChangedNotification>(n =>
                    n.EntityType == "SpecialOffer"
                    && n.EntityId == OfferId
                    && n.Action == "Updated"
                    && n.UserName == "sales@example.com"
                    && n.Timestamp == DefaultAuditDate),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_No_Discount_offer_throws_a_conflict_before_reading()
    {
        var act = () => _sut.Handle(
            Command(SpecialOfferConstants.NoDiscount, ProductId), TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<ConflictException>();
        _mockRepository.VerifyNoOtherCalls();
        _mockPublisher.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_pair_not_assigned_throws_not_found()
    {
        var act = () => _sut.Handle(Command(OfferId, ProductId + 1), TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<KeyNotFoundException>();
        VerifyNothingRemoved();
    }

    [Fact]
    public async Task Handle_pair_that_an_order_line_uses_throws_a_conflict()
    {
        _mockRepository
            .Setup(x => x.HasOrderLinesAsync(OfferId, ProductId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var act = () => _sut.Handle(Command(OfferId, ProductId), TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<ConflictException>();
        VerifyNothingRemoved();
    }

    [Fact]
    public async Task Handle_conflicting_delete_publishes_nothing()
    {
        _mockRepository
            .Setup(x => x.RemoveProductAsync(_pair, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConflictException("in use"));

        var act = () => _sut.Handle(Command(OfferId, ProductId), TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<ConflictException>();
        _mockPublisher.VerifyNoOtherCalls();
    }

    private static DeleteSpecialOfferProductCommand Command(int specialOfferId, int productId) => new()
    {
        SpecialOfferId = specialOfferId,
        ProductId = productId,
        ModifiedDate = DefaultAuditDate,
        UserName = "sales@example.com"
    };

    private void VerifyNothingRemoved()
    {
        _mockRepository.Verify(
            x => x.RemoveProductAsync(It.IsAny<SpecialOfferProduct>(), It.IsAny<CancellationToken>()), Times.Never);
        _mockPublisher.VerifyNoOtherCalls();
    }
}
