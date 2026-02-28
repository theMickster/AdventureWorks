using System.Net.Http.Json;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Azure;
using Aspire.Hosting.Dotnet;
using AdventureWorks.AppHost;
using Aspire.Hosting.Lifecycle;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

const string SqlServerHealthCheckKey = "sql-server-tcp";
const int SqlServerPort = 1433;
const int AngularDevServerPort = 4200;
const string TopicName = "sales-order-events";
const string SagaSubscription = "sales-order-saga";
const string PaymentSubscription = "sales-order-payment-results";
const string BomBatchQueue = "bom-batch-requests";
const string NotificationSubscription = "notification-hub";
// Must match MAX_DELIVERY_COUNT in apps/functions-node/src/notifications.ts.
const int NotificationMaxDeliveryCount = 3;
const int NotificationHubPort = 7072;
const int InventoryMonitorPort = 7073;

var builder = DistributedApplication.CreateBuilder(args);
builder.Services.AddEventingSubscriber<ExternalContainerEventSubscriber>();
builder.Services.AddHealthChecks().AddCheck(SqlServerHealthCheckKey, new TcpPortHealthCheck("localhost", SqlServerPort));

var sqlContainerName = builder.Configuration["SqlServer:ContainerName"] ?? "tosk-mssql";
builder.AddResource(new ExternalContainerResource(sqlContainerName))
    .WithAnnotation(new HealthCheckAnnotation(SqlServerHealthCheckKey));

var adventureWorksConnection = builder.AddConnectionString("AdventureWorks");
var storage = builder.AddAzureStorage("functions-storage").RunAsEmulator();
var serviceBus = builder.AddAzureServiceBus("servicebus").RunAsEmulator();
var events = serviceBus.AddServiceBusTopic(TopicName);
events.AddServiceBusSubscription(SagaSubscription);
events.AddServiceBusSubscription(PaymentSubscription);
serviceBus.AddServiceBusQueue(BomBatchQueue);

var harness = builder.AddDotnetProject("saga-test-harness", "../../../apps/functions-dotnet/tests/AdventureWorks.SalesOrderSaga.TestHarness/AdventureWorks.SalesOrderSaga.TestHarness.csproj")
    .WithHttpEndpoint(name: "http")
    .WithReference(adventureWorksConnection)
    .WithReference(serviceBus)
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithEnvironment("ServiceBusSalesOrderEventsTopicName", TopicName)
    .WithHttpHealthCheck("/health")
    .WithExplicitStart()
    .WaitFor(serviceBus);

var functions = builder.AddAzureFunctionsProject("sales-order-functions", "../../../apps/functions-dotnet/src/AdventureWorks.SalesOrderSaga/AdventureWorks.SalesOrderSaga.csproj")
    .WithHostStorage(storage)
    .WithReference(adventureWorksConnection)
    .WithReference(serviceBus)
    .WithEnvironment("ServiceBusConnection", serviceBus)
    .WithEnvironment("ConnectionStrings__ServiceBus", serviceBus)
    .WithEnvironment("ServiceBusSalesOrderEventsTopicName", TopicName)
    .WithEnvironment("ServiceBusSalesOrderSagaSubscriptionName", SagaSubscription)
    .WithEnvironment("ServiceBusSalesOrderPaymentSubscriptionName", PaymentSubscription)
    .WithEnvironment("PaymentAuthorization__BaseUrl", harness.GetEndpoint("http"))
    .WithExternalHttpEndpoints()
    .WithExplicitStart()
    .WaitFor(storage)
    .WaitFor(serviceBus);

harness.WithEnvironment("Functions__BaseUrl", functions.GetEndpoint("http"))
    .WithParentRelationship(functions)
    .WaitFor(functions);
AddHarnessCommands(harness);

var signalR = builder.AddAzureSignalR("signalr", AzureSignalRServiceMode.Serverless).RunAsEmulator();
// AzureWebJobsStorage: the Functions host keeps its own state in blob storage.
var notificationHostStorage = storage.AddBlobs("notification-hub-storage");
var notificationHub = builder.AddJavaScriptApp("notification-hub", "../../../apps/functions-node", "start")
    .WithPnpm(install: false)
    .WithHttpEndpoint(port: NotificationHubPort, name: "http", isProxied: false)
    .WithEnvironment("FUNCTIONS_WORKER_RUNTIME", "node")
    .WithEnvironment("AzureWebJobsStorage", notificationHostStorage)
    .WithEnvironment("ServiceBusConnection", serviceBus)
    .WithEnvironment("AzureSignalRConnectionString", signalR)
    .WithExplicitStart()
    .WaitFor(storage)
    .WaitFor(serviceBus)
    .WaitFor(signalR);
// Setting name in apps/functions-node/src/events.ts -> topic name. Each topic has one subscription per consumer.
var notificationTopics = new Dictionary<string, string>
{
    ["ServiceBusOrderStatusChangedTopicName"] = "order-status-changed",
    ["ServiceBusInventoryLowTopicName"] = "inventory-low",
    ["ServiceBusEmployeeHiredTopicName"] = "employee-hired",
    ["ServiceBusEmployeeTerminatedTopicName"] = "employee-terminated",
    ["ServiceBusProductPhotoProcessedTopicName"] = "product-photo-processed",
    ["ServiceBusVendorAlertTopicName"] = "vendor-alert",
    ["ServiceBusReportReadyTopicName"] = "report-ready"
};
foreach (var (setting, topic) in notificationTopics)
{
    // Subscription resource names must be unique in the app model, so the topic name is part of the resource name.
    serviceBus.AddServiceBusTopic(topic)
        .AddServiceBusSubscription($"{topic}-{NotificationSubscription}", NotificationSubscription)
        .WithProperties(subscription => subscription.MaxDeliveryCount = NotificationMaxDeliveryCount);
    notificationHub.WithEnvironment(setting, topic);
}

var inventoryHostStorage = storage.AddBlobs("inventory-monitor-storage");
builder.AddExecutable("inventory-monitor", "func", "../../../apps/functions-go", "start", "--port", $"{InventoryMonitorPort}")
    .WithHttpEndpoint(port: InventoryMonitorPort, name: "http", isProxied: false)
    .WithEnvironment("FUNCTIONS_WORKER_RUNTIME", "native")
    .WithEnvironment("AzureWebJobsStorage", inventoryHostStorage)
    .WithReference(adventureWorksConnection)
    .WithEnvironment("ServiceBusConnection", serviceBus)
    .WithEnvironment("ServiceBusInventoryLowTopicName", notificationTopics["ServiceBusInventoryLowTopicName"])
    // Every 30 seconds, so a local run shows up quickly. Azure runs every 5 minutes.
    .WithEnvironment("InventoryMonitorSchedule", "*/30 * * * * *")
    .WithExplicitStart()
    .WaitFor(storage)
    .WaitFor(serviceBus);

builder.AddDotnetProject("dbup", "../../../database/dbup/AdventureWorks.DbUp/AdventureWorks.DbUp.csproj")
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithExplicitStart();

var apiLaunchProfileName = builder.Configuration["Api:LaunchProfile"] ?? "AdventureWorks.API";
var api = builder.AddDotnetProject("api", "../../../apps/api-dotnet/src/AdventureWorks.API/AdventureWorks.API.csproj", o => o.LaunchProfileName = apiLaunchProfileName)
    .WithReference(adventureWorksConnection)
    .WithEnvironment("ConnectionStrings__ServiceBus", serviceBus);
// The API publishes these two events. It connects on first use, so it does not wait for the emulator.
foreach (var setting in new[] { "ServiceBusEmployeeHiredTopicName", "ServiceBusEmployeeTerminatedTopicName" })
{
    api.WithEnvironment(setting, notificationTopics[setting]);
}

builder.AddJavaScriptApp("angular-web", "../../../apps/angular-web", "start")
    .WithPnpm(install: false)
    .WithHttpEndpoint(port: AngularDevServerPort, name: "http", isProxied: false)
    .WithEnvironment("NODE_ENV", "development")
    .WaitFor(api);

builder.Build().Run();

static void AddHarnessCommands(IResourceBuilder<DotnetProjectResource> harness)
{
    AddHttpCommand(harness, "start-order", "Start test order", HttpMethod.Post, "/test-control/orders", "{}", [Number("quantity", "Quantity", "1")]);
    AddHttpCommand(harness, "list-payments", "List payments", HttpMethod.Get, "/test-control/authorizations");
    AddHttpCommand(harness, "approve", "Approve payment", HttpMethod.Post, "/test-control/authorizations/{salesOrderId}/approve", "{}", [Number("salesOrderId", "Sales order ID")]);
    AddHttpCommand(harness, "decline", "Decline payment", HttpMethod.Post, "/test-control/authorizations/{salesOrderId}/decline", "{\"reason\":\"manual smoke decline\"}", [Number("salesOrderId", "Sales order ID")]);
    AddHttpCommand(harness, "saga-status", "Check saga status", HttpMethod.Get, "/test-control/sagas/{salesOrderId}", arguments: [Number("salesOrderId", "Sales order ID")]);
    AddHttpCommand(harness, "scenario-approved", "Run approved scenario", HttpMethod.Post, "/test-control/scenarios/approved", "{}");
    AddHttpCommand(harness, "scenario-declined", "Run declined scenario", HttpMethod.Post, "/test-control/scenarios/declined", "{}");
    AddHttpCommand(harness, "cleanup", "Delete harness fixtures", HttpMethod.Delete, "/test-control/fixtures?confirm=true", confirmation: "Delete every database fixture whose comment starts with AW-SAGA-HARNESS:? This cannot be undone.");
}

static InteractionInput Number(string name, string label, string? value = null) => new()
{
    Name = name,
    Label = label,
    InputType = InputType.Number,
    Required = value is null,
    Value = value
};

static void AddHttpCommand(
    IResourceBuilder<DotnetProjectResource> harness,
    string name,
    string displayName,
    HttpMethod method,
    string path,
    string? body = null,
    IReadOnlyList<InteractionInput>? arguments = null,
    string? confirmation = null)
{
    harness.WithCommand(name, displayName, async context =>
    {
        var requestPath = path;
        var requestBody = body;
        var url = await harness.GetEndpoint("http").GetValueAsync(context.CancellationToken)
            ?? throw new InvalidOperationException("The test harness HTTP endpoint is not allocated.");
        foreach (var argument in context.Arguments)
            requestPath = requestPath.Replace($"{{{argument.Name}}}", Uri.EscapeDataString(argument.Value ?? string.Empty), StringComparison.Ordinal);
        if (name == "start-order")
        {
            var quantity = context.Arguments.GetString("quantity");
            if (quantity is not null)
            {
                requestBody = $"{{\"quantity\":{quantity},\"unitPrice\":2024.994}}";
            }
        }
        // The one-click scenarios run up to two minutes; HttpClient's default 100s timeout would cancel them first.
        using var client = new HttpClient { BaseAddress = new Uri(url), Timeout = TimeSpan.FromMinutes(3) };
        using var request = new HttpRequestMessage(method, requestPath);
        if (requestBody is not null) request.Content = JsonContent.Create(System.Text.Json.JsonDocument.Parse(requestBody).RootElement);
        using var response = await client.SendAsync(request, context.CancellationToken);
        var json = await response.Content.ReadAsStringAsync(context.CancellationToken);
        return response.IsSuccessStatusCode
            ? CommandResults.Success("Harness command completed.", json, CommandResultFormat.Json)
            : CommandResults.Failure($"Harness returned {(int)response.StatusCode}.", json, CommandResultFormat.Json);
    }, new CommandOptions
    {
        Description = displayName,
        Arguments = arguments ?? [],
        ConfirmationMessage = confirmation,
        UpdateState = context =>
            context.ResourceSnapshot.State?.Text == KnownResourceStates.Running && context.ResourceSnapshot.HealthStatus == HealthStatus.Healthy
                ? ResourceCommandState.Enabled
                : ResourceCommandState.Disabled
    });
}
