namespace AdventureWorks.API.Messaging;

/// <summary>
/// Sends domain events to other services.
/// </summary>
public interface IDomainEventPublisher
{
    /// <summary>
    /// Publishes one event to the topic for its type.
    /// </summary>
    Task PublishAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken)
        where TEvent : DomainEvent;
}
