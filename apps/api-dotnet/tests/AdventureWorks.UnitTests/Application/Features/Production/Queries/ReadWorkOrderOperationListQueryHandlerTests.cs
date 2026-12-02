using AdventureWorks.Application.Features.Production.Queries;
using AdventureWorks.Application.PersistenceContracts.Repositories.Production;
using AdventureWorks.Domain.Entities.Production;
using AutoMapper;
using FluentAssertions;
using Moq;

namespace AdventureWorks.UnitTests.Application.Features.Production.Queries;

public sealed class ReadWorkOrderOperationListQueryHandlerTests : UnitTestBase
{
    private readonly IMapper _mapper;
    private readonly Mock<IWorkOrderRepository> _mockWorkOrderRepository = new();
    private readonly ReadWorkOrderOperationListQueryHandler _sut;

    public ReadWorkOrderOperationListQueryHandlerTests()
    {
        _mapper = SharedMapper;
        _sut = new ReadWorkOrderOperationListQueryHandler(_mapper, _mockWorkOrderRepository.Object);
    }

    [Fact]
    public async Task Handle_maps_every_field_of_an_operation()
    {
        // Arrange - every date and cost is distinct so a swapped mapping fails
        SetupOperations(new WorkOrderRouting
        {
            WorkOrderId = 13,
            ProductId = 747,
            OperationSequence = 6,
            LocationId = 50,
            Location = new Location { LocationId = 50, Name = "Subassembly" },
            ScheduledStartDate = new DateTime(2011, 6, 3),
            ScheduledEndDate = new DateTime(2011, 6, 14),
            ActualStartDate = new DateTime(2011, 6, 4),
            ActualEndDate = new DateTime(2011, 6, 19),
            ActualResourceHrs = 3.25m,
            PlannedCost = 36.75m,
            ActualCost = 40.5m
        });

        // Act
        var result = await _sut.Handle(new ReadWorkOrderOperationListQuery { WorkOrderId = 13 }, CancellationToken.None);

        // Assert
        result.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            OperationSequence = (short)6,
            LocationId = (short)50,
            LocationName = "Subassembly",
            ScheduledStartDate = new DateTime(2011, 6, 3),
            ScheduledEndDate = new DateTime(2011, 6, 14),
            ActualStartDate = new DateTime(2011, 6, 4),
            ActualEndDate = new DateTime(2011, 6, 19),
            ActualResourceHrs = 3.25m,
            PlannedCost = 36.75m,
            ActualCost = 40.5m
        });
    }

    [Fact]
    public async Task Handle_keeps_missing_actuals_null()
    {
        SetupOperations(new WorkOrderRouting { WorkOrderId = 13, OperationSequence = 1 });

        var result = await _sut.Handle(new ReadWorkOrderOperationListQuery { WorkOrderId = 13 }, CancellationToken.None);

        var operation = result.Should().ContainSingle().Subject;
        operation.ActualStartDate.Should().BeNull();
        operation.ActualEndDate.Should().BeNull();
        operation.ActualResourceHrs.Should().BeNull();
        operation.ActualCost.Should().BeNull();
    }

    [Fact]
    public async Task Handle_throws_KeyNotFoundException_without_reading_operations_when_work_order_does_not_exist()
    {
        var act = async () => await _sut.Handle(new ReadWorkOrderOperationListQuery { WorkOrderId = 9999999 }, CancellationToken.None);

        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("Work order with ID 9999999 not found.");
        _mockWorkOrderRepository.Verify(
            x => x.GetOperationsByWorkOrderIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private void SetupOperations(params WorkOrderRouting[] operations)
    {
        _mockWorkOrderRepository.Setup(x => x.ExistsAsync(13, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockWorkOrderRepository.Setup(x => x.GetOperationsByWorkOrderIdAsync(13, It.IsAny<CancellationToken>()))
            .ReturnsAsync(operations);
    }
}
