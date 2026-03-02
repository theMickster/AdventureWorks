namespace AdventureWorks.API.Messaging;

/// <summary>
/// Used when no Service Bus is configured, for example in Docker, in tests, or outside Aspire.
/// </summary>
internal sealed class DisabledDomainEventPublisher(ILogger<DisabledDomainEventPublisher> logger) : IDomainEventPublisher
{
    private readonly ILogger<DisabledDomainEventPublisher> _logger = logger ?? throw new ArgumentNullException(nameof(logger));

    public Task PublishAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken)
        where TEvent : DomainEvent
    {
        _logger.LogDebug("{EventName} was not published because no Service Bus is configured.", typeof(TEvent).Name);
        return Task.CompletedTask;
    }
}
