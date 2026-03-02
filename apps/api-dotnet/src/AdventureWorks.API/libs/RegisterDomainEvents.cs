using AdventureWorks.API.Messaging;
using AdventureWorks.Application.Exceptions;
using AdventureWorks.Common.Constants;
using AdventureWorks.Connections;
using Azure.Identity;
using Azure.Messaging.ServiceBus;

namespace AdventureWorks.API.libs;

[ExcludeFromCodeCoverage]
internal static class RegisterDomainEvents
{
    // Requests wait for the send, and the client's own retries can take minutes during an outage.
    private static readonly TimeSpan SendTimeout = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Registers the domain event publisher, or a disabled one when no Service Bus is configured.
    /// </summary>
    internal static WebApplicationBuilder AddDomainEventPublisher(this WebApplicationBuilder builder)
    {
        var client = CreateServiceBusClient(builder.Configuration);
        if (client is null)
        {
            builder.Services.AddSingleton<IDomainEventPublisher, DisabledDomainEventPublisher>();
            return builder;
        }

        var topicsByEventType = new Dictionary<Type, string>
        {
            [typeof(EmployeeHiredEvent)] = GetTopicName(builder.Configuration, ConfigurationConstants.EmployeeHiredTopicName),
            [typeof(EmployeeTerminatedEvent)] = GetTopicName(builder.Configuration, ConfigurationConstants.EmployeeTerminatedTopicName)
        };

        builder.Services.AddSingleton(client);
        builder.Services.AddSingleton<IDomainEventPublisher>(new ServiceBusDomainEventPublisher(client, topicsByEventType, SendTimeout));
        return builder;
    }

    private static ServiceBusClient? CreateServiceBusClient(IConfiguration configuration)
    {
        var catalog = new ConnectionCatalogBuilder()
            .Add(ConnectionNames.ServiceBus, ConnectionKind.ServiceBus)
            .Build(configuration);
        if (catalog.TryGet(ConnectionNames.ServiceBus, out var connection) && !string.IsNullOrWhiteSpace(connection?.Value))
        {
            return new ServiceBusClient(connection.Value);
        }

        var serviceBusNamespace = configuration[ConfigurationConstants.ServiceBusNamespace];
        return string.IsNullOrWhiteSpace(serviceBusNamespace)
            ? null
            : new ServiceBusClient(serviceBusNamespace, new DefaultAzureCredential());
    }

    private static string GetTopicName(IConfiguration configuration, string key)
    {
        var topicName = configuration[key];
        return string.IsNullOrWhiteSpace(topicName)
            ? throw new ConfigurationException($"The '{key}' configuration value is required when Service Bus is configured.")
            : topicName;
    }
}
