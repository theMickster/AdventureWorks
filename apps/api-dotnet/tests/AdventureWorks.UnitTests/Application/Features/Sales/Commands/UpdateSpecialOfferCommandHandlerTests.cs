using AdventureWorks.Application.Exceptions;
using AdventureWorks.Application.Features.Dashboard.Notifications;
using AdventureWorks.Application.Features.Sales.Commands;
using AdventureWorks.Application.Features.Sales.Validators;
using AdventureWorks.Application.PersistenceContracts.Repositories;
using AdventureWorks.Common.Constants;
using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.Models.Features.Sales;
using FluentValidation;
using MediatR;

namespace AdventureWorks.UnitTests.Application.Features.Sales.Commands;

[ExcludeFromCodeCoverage]
public sealed class UpdateSpecialOfferCommandHandlerTests : UnitTestBase
{
    private const int OfferId = 7;

    private readonly Mock<ISpecialOfferRepository> _mockRepository = new();
    private readonly Mock<IPublisher> _mockPublisher = new();
    private readonly UpdateSpecialOfferCommandHandler _sut;

    public UpdateSpecialOfferCommandHandlerTests()
    {
        _sut = new UpdateSpecialOfferCommandHandler(
            SharedMapper, _mockRepository.Object, new UpdateSpecialOfferValidator(), _mockPublisher.Object);
    }

    [Fact]
    public async Task Handle_saves_the_new_values_and_publishes_a_notification()
    {
        var rowguid = Guid.NewGuid();
        var current = new SpecialOffer { SpecialOfferId = OfferId, Rowguid = rowguid };
        _mockRepository
            .Setup(x => x.GetByIdAsync(OfferId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(current);

        await _sut.Handle(Command(ValidModel(OfferId)), TestContext.Current.CancellationToken);

        _mockRepository.Verify(x => x.UpdateAsync(current, It.IsAny<CancellationToken>()), Times.Once);
        current.EndDate.Should().Be(new DateTime(2027, 3, 31));
        current.ModifiedDate.Should().Be(DefaultAuditDate);
        current.Rowguid.Should().Be(rowguid);
        _mockPublisher.Verify(
            x => x.Publish(
                It.Is<EntityChangedNotification>(n =>
                    n.EntityType == "SpecialOffer"
                    && n.EntityId == OfferId
                    && n.Action == "Updated"
                    && n.UserName == "sales@example.com"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_No_Discount_offer_throws_a_conflict_before_validating()
    {
        var model = ValidModel(SpecialOfferConstants.NoDiscount);
        model.Category = SpecialOfferConstants.NoDiscountCategory;

        var act = () => _sut.Handle(Command(model), TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<ConflictException>();
        _mockRepository.VerifyNoOtherCalls();
        _mockPublisher.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_invalid_offer_throws_and_saves_nothing()
    {
        var model = ValidModel(OfferId);
        model.EndDate = model.StartDate.AddDays(-1);

        var act = () => _sut.Handle(Command(model), TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<ValidationException>();
        _mockRepository.VerifyNoOtherCalls();
        _mockPublisher.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_unknown_offer_throws_not_found()
    {
        var act = () => _sut.Handle(Command(ValidModel(OfferId)), TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<KeyNotFoundException>();
        _mockRepository.Verify(
            x => x.UpdateAsync(It.IsAny<SpecialOffer>(), It.IsAny<CancellationToken>()), Times.Never);
        _mockPublisher.VerifyNoOtherCalls();
    }

    private static UpdateSpecialOfferCommand Command(SpecialOfferUpdateModel model) => new()
    {
        Model = model,
        ModifiedDate = DefaultAuditDate,
        UserName = "sales@example.com"
    };

    private static SpecialOfferUpdateModel ValidModel(int id) => new()
    {
        Id = id,
        Description = "Spring Sale",
        DiscountPct = 0.125m,
        Type = "Seasonal Discount",
        Category = "Customer",
        StartDate = new DateTime(2027, 3, 1),
        EndDate = new DateTime(2027, 3, 31)
    };
}
