using AdventureWorks.Application.Features.Dashboard.Notifications;
using AdventureWorks.Application.Features.Sales.Commands;
using AdventureWorks.Application.Features.Sales.Validators;
using AdventureWorks.Application.PersistenceContracts.Repositories;
using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.Models.Features.Sales;
using FluentValidation;
using MediatR;

namespace AdventureWorks.UnitTests.Application.Features.Sales.Commands;

[ExcludeFromCodeCoverage]
public sealed class CreateSpecialOfferCommandHandlerTests : UnitTestBase
{
    private readonly Mock<ISpecialOfferRepository> _mockRepository = new();
    private readonly Mock<IPublisher> _mockPublisher = new();
    private readonly CreateSpecialOfferCommandHandler _sut;

    public CreateSpecialOfferCommandHandlerTests()
    {
        _sut = new CreateSpecialOfferCommandHandler(
            SharedMapper, _mockRepository.Object, new CreateSpecialOfferValidator(), _mockPublisher.Object);
    }

    [Fact]
    public async Task Handle_saves_the_offer_publishes_a_notification_and_returns_the_new_id()
    {
        var command = Command(ValidModel());
        SpecialOffer? saved = null;
        _mockRepository
            .Setup(x => x.AddAsync(It.IsAny<SpecialOffer>(), It.IsAny<CancellationToken>()))
            .Callback<SpecialOffer, CancellationToken>((offer, _) =>
            {
                saved = offer;
                offer.SpecialOfferId = 17;
            })
            .ReturnsAsync((SpecialOffer offer, CancellationToken _) => offer);

        var result = await _sut.Handle(command, TestContext.Current.CancellationToken);

        result.Should().Be(17);
        saved!.Rowguid.Should().Be(command.RowGuid);
        saved.ModifiedDate.Should().Be(DefaultAuditDate);
        saved.DiscountPct.Should().Be(0.125m);
        _mockPublisher.Verify(
            x => x.Publish(
                It.Is<EntityChangedNotification>(n =>
                    n.EntityType == "SpecialOffer"
                    && n.EntityId == 17
                    && n.Action == "Created"
                    && n.UserName == "sales@example.com"
                    && n.Timestamp == DefaultAuditDate),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_invalid_offer_throws_and_saves_nothing()
    {
        var model = ValidModel();
        model.EndDate = model.StartDate.AddDays(-1);

        var act = () => _sut.Handle(Command(model), TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<ValidationException>();
        _mockRepository.VerifyNoOtherCalls();
        _mockPublisher.VerifyNoOtherCalls();
    }

    private static CreateSpecialOfferCommand Command(SpecialOfferCreateModel model) => new()
    {
        Model = model,
        ModifiedDate = DefaultAuditDate,
        RowGuid = Guid.NewGuid(),
        UserName = "sales@example.com"
    };

    private static SpecialOfferCreateModel ValidModel() => new()
    {
        Description = "Spring Sale",
        DiscountPct = 0.125m,
        Type = "Seasonal Discount",
        Category = "Customer",
        StartDate = new DateTime(2027, 3, 1),
        EndDate = new DateTime(2027, 3, 31)
    };
}
