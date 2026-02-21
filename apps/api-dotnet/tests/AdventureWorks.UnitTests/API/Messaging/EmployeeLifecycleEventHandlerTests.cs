using AdventureWorks.API.Messaging;
using AdventureWorks.Application.Features.HumanResources.Notifications;
using AdventureWorks.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace AdventureWorks.UnitTests.API.Messaging;

public sealed class EmployeeLifecycleEventHandlerTests : UnitTestBase
{
    [Fact]
    public async Task Handle_publishes_a_termination_with_the_request_correlation_idAsync()
    {
        var mockPublisher = new Mock<IDomainEventPublisher>();
        var accessor = Mock.Of<ICorrelationIdAccessor>(x => x.CorrelationId == "abc-123");
        var sut = new EmployeeLifecycleEventHandler(mockPublisher.Object, accessor, Mock.Of<ILogger<EmployeeLifecycleEventHandler>>());

        await sut.Handle(new EmployeeTerminatedNotification
        {
            EmployeeId = 291,
            DepartmentId = 7,
            TerminationDate = new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc),
            OccurredAt = DefaultAuditDate
        }, CancellationToken.None);

        var expected = new EmployeeTerminatedEvent
        {
            CorrelationId = "abc-123",
            OccurredAt = DefaultAuditDate,
            EmployeeId = 291,
            DepartmentId = 7,
            TerminationDate = new DateOnly(2026, 12, 31)
        };
        mockPublisher.Verify(x => x.PublishAsync(expected, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_logs_and_swallows_a_publish_failureAsync()
    {
        var failure = new InvalidOperationException("Service Bus is down");
        var mockPublisher = new Mock<IDomainEventPublisher>();
        mockPublisher
            .Setup(x => x.PublishAsync(It.IsAny<EmployeeHiredEvent>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(failure);
        var mockLogger = new Mock<ILogger<EmployeeLifecycleEventHandler>>();
        var sut = new EmployeeLifecycleEventHandler(mockPublisher.Object, Mock.Of<ICorrelationIdAccessor>(), mockLogger.Object);
        var notification = new EmployeeHiredNotification
        {
            EmployeeId = 1,
            DepartmentId = 5,
            HireDate = DefaultAuditDate,
            OccurredAt = DefaultAuditDate
        };

        var act = async () => await sut.Handle(notification, CancellationToken.None);

        await act.Should().NotThrowAsync();
        mockLogger.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                failure,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }
}
