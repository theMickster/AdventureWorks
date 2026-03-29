using AdventureWorks.Application.Exceptions;
using AdventureWorks.Application.Features.Dashboard.Notifications;
using AdventureWorks.Application.Features.Sales.Commands;
using AdventureWorks.Application.Features.Sales.Validators;
using AdventureWorks.Application.PersistenceContracts.Repositories;
using AdventureWorks.Application.PersistenceContracts.Repositories.Production;
using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.Models.Features.Sales;
using FluentValidation;
using MediatR;

namespace AdventureWorks.UnitTests.Application.Features.Sales.Commands;

[ExcludeFromCodeCoverage]
public sealed class CreateSpecialOfferProductCommandHandlerTests : UnitTestBase
{
    private const int OfferId = 7;

    private readonly Mock<ISpecialOfferRepository> _mockRepository = new();
    private readonly Mock<IProductRepository> _mockProductRepository = new();
    private readonly Mock<IPublisher> _mockPublisher = new();
    private readonly CreateSpecialOfferProductCommandHandler _sut;

    public CreateSpecialOfferProductCommandHandlerTests()
    {
        _mockProductRepository
            .Setup(x => x.ListByIdsAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new Product { ProductId = 776 }, new Product { ProductId = 777 }]);
        _mockRepository
            .Setup(x => x.GetByIdAsync(OfferId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SpecialOffer { SpecialOfferId = OfferId });
        SetupAssignedProducts();

        _sut = new CreateSpecialOfferProductCommandHandler(
            _mockRepository.Object,
            new CreateSpecialOfferProductValidator(_mockProductRepository.Object),
            _mockPublisher.Object);
    }

    [Fact]
    public async Task Handle_adds_one_pair_for_each_distinct_product_and_publishes_a_notification()
    {
        var added = CaptureAddedPairs();

        await _sut.Handle(Command(776, 777, 776), TestContext.Current.CancellationToken);

        added.Select(x => x.ProductId).Should().Equal(776, 777);
        added.Should().OnlyContain(x => x.SpecialOfferId == OfferId && x.ModifiedDate == DefaultAuditDate);
        added.Select(x => x.Rowguid).Should().OnlyHaveUniqueItems().And.NotContain(Guid.Empty);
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
    public async Task Handle_adds_only_the_products_that_are_not_assigned()
    {
        SetupAssignedProducts(776);
        var added = CaptureAddedPairs();

        await _sut.Handle(Command(776, 777), TestContext.Current.CancellationToken);

        added.Select(x => x.ProductId).Should().Equal(777);
    }

    [Fact]
    public async Task Handle_when_every_product_is_assigned_saves_and_publishes_nothing()
    {
        SetupAssignedProducts(776, 777);

        await _sut.Handle(Command(776, 777), TestContext.Current.CancellationToken);

        VerifyNothingAdded();
        _mockPublisher.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_invalid_list_throws_and_saves_nothing()
    {
        var act = () => _sut.Handle(Command(776, 999999), TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<ValidationException>();
        _mockRepository.VerifyNoOtherCalls();
        _mockPublisher.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_unknown_offer_throws_not_found()
    {
        var command = Command(776);
        command.SpecialOfferId = OfferId + 1;

        var act = () => _sut.Handle(command, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<KeyNotFoundException>();
        VerifyNothingAdded();
        _mockPublisher.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_conflicting_save_publishes_nothing()
    {
        _mockRepository
            .Setup(x => x.AddProductsAsync(
                It.IsAny<IReadOnlyCollection<SpecialOfferProduct>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConflictException("duplicate"));

        var act = () => _sut.Handle(Command(776), TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<ConflictException>();
        _mockPublisher.VerifyNoOtherCalls();
    }

    private static CreateSpecialOfferProductCommand Command(params int[] productIds) => new()
    {
        SpecialOfferId = OfferId,
        Model = new SpecialOfferProductCreateModel { ProductIds = [.. productIds] },
        ModifiedDate = DefaultAuditDate,
        UserName = "sales@example.com"
    };

    private void SetupAssignedProducts(params int[] productIds) =>
        _mockRepository
            .Setup(x => x.ListAssignedProductIdsAsync(
                OfferId, It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(productIds);

    private List<SpecialOfferProduct> CaptureAddedPairs()
    {
        var added = new List<SpecialOfferProduct>();
        _mockRepository
            .Setup(x => x.AddProductsAsync(
                It.IsAny<IReadOnlyCollection<SpecialOfferProduct>>(), It.IsAny<CancellationToken>()))
            .Callback<IReadOnlyCollection<SpecialOfferProduct>, CancellationToken>((pairs, _) => added.AddRange(pairs));

        return added;
    }

    private void VerifyNothingAdded() =>
        _mockRepository.Verify(
            x => x.AddProductsAsync(
                It.IsAny<IReadOnlyCollection<SpecialOfferProduct>>(), It.IsAny<CancellationToken>()),
            Times.Never);
}
