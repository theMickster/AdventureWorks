using AdventureWorks.API.Messaging;
using System.Collections.Concurrent;

namespace AdventureWorks.IntegrationTests.Setup;

/// <summary>
/// Keeps published events in memory so tests can assert on them without a Service Bus.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class RecordingDomainEventPublisher : IDomainEventPublisher
{
    private readonly ConcurrentQueue<DomainEvent> _published = new();

    /// <summary>
    /// Every event published since the test host started, across all tests in the collection.
    /// </summary>
    public IReadOnlyCollection<DomainEvent> Published => _published;

    public Task PublishAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken)
        where TEvent : DomainEvent
    {
        _published.Enqueue(domainEvent);
        return Task.CompletedTask;
    }
}
