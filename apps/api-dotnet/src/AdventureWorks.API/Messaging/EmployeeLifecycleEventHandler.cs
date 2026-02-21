using AdventureWorks.Application.Features.HumanResources.Notifications;
using AdventureWorks.Application.Interfaces;
using MediatR;

namespace AdventureWorks.API.Messaging;

/// <summary>
/// Publishes employee events with the current request's correlation ID. The employee change is already saved when this
/// runs, so errors are logged and swallowed, and the event is lost.
/// </summary>
public sealed class EmployeeLifecycleEventHandler(
    IDomainEventPublisher publisher,
    ICorrelationIdAccessor correlationIdAccessor,
    ILogger<EmployeeLifecycleEventHandler> logger)
    : INotificationHandler<EmployeeHiredNotification>, INotificationHandler<EmployeeTerminatedNotification>
{
    private readonly IDomainEventPublisher _publisher = publisher ?? throw new ArgumentNullException(nameof(publisher));
    private readonly ICorrelationIdAccessor _correlationIdAccessor = correlationIdAccessor ?? throw new ArgumentNullException(nameof(correlationIdAccessor));
    private readonly ILogger<EmployeeLifecycleEventHandler> _logger = logger ?? throw new ArgumentNullException(nameof(logger));

    public Task Handle(EmployeeHiredNotification notification, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notification);

        return PublishAsync(new EmployeeHiredEvent
        {
            CorrelationId = GetCorrelationId(),
            OccurredAt = notification.OccurredAt,
            EmployeeId = notification.EmployeeId,
            DepartmentId = notification.DepartmentId,
            HireDate = DateOnly.FromDateTime(notification.HireDate)
        }, cancellationToken);
    }

    public Task Handle(EmployeeTerminatedNotification notification, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notification);

        return PublishAsync(new EmployeeTerminatedEvent
        {
            CorrelationId = GetCorrelationId(),
            OccurredAt = notification.OccurredAt,
            EmployeeId = notification.EmployeeId,
            DepartmentId = notification.DepartmentId,
            TerminationDate = DateOnly.FromDateTime(notification.TerminationDate)
        }, cancellationToken);
    }

    // Consumers reject an event without a correlation ID.
    private string GetCorrelationId() => _correlationIdAccessor.CorrelationId ?? Guid.NewGuid().ToString("D");

    private async Task PublishAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken)
        where TEvent : DomainEvent
    {
        try
        {
            await _publisher.PublishAsync(domainEvent, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish {EventName}.", typeof(TEvent).Name);
        }
    }
}
