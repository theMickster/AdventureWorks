using Azure.Messaging.ServiceBus;
using System.Text.Json;

namespace AdventureWorks.API.Messaging;

/// <summary>
/// Service Bus implementation of <see cref="IDomainEventPublisher"/>.
/// </summary>
/// <param name="client">The shared Service Bus client.</param>
/// <param name="topicsByEventType">The topic name for each event type.</param>
/// <param name="sendTimeout">How long a caller waits for a send.</param>
internal sealed class ServiceBusDomainEventPublisher(
    ServiceBusClient client,
    IReadOnlyDictionary<Type, string> topicsByEventType,
    TimeSpan sendTimeout) : IDomainEventPublisher
{
    private readonly ServiceBusClient _client = client ?? throw new ArgumentNullException(nameof(client));
    private readonly IReadOnlyDictionary<Type, string> _topicsByEventType = topicsByEventType ?? throw new ArgumentNullException(nameof(topicsByEventType));
    private readonly TimeSpan _sendTimeout = sendTimeout;

    /// <inheritdoc />
    /// <exception cref="TimeoutException">The send took too long. It keeps running and may still succeed.</exception>
    public Task PublishAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken)
        where TEvent : DomainEvent
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        // Consumers expect camelCase, which the default serializer options do not write.
        var message = new ServiceBusMessage(JsonSerializer.Serialize(domainEvent, JsonSerializerOptions.Web))
        {
            ContentType = "application/json",
            CorrelationId = domainEvent.CorrelationId
        };

        // WaitAsync, not a cancellation token: the client ignores cancellation while it is connecting.
        return SendAsync(_topicsByEventType[typeof(TEvent)], message, cancellationToken)
            .WaitAsync(_sendTimeout, cancellationToken);
    }

    private async Task SendAsync(string topicName, ServiceBusMessage message, CancellationToken cancellationToken)
    {
        await using var sender = _client.CreateSender(topicName);
        await sender.SendMessageAsync(message, cancellationToken);
    }
}
