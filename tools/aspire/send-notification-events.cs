#:package Azure.Messaging.ServiceBus@7.21.0
#:property PublishAot=false

// Manual test tool: sends one of each Notification Hub event to the local Service Bus emulator that Aspire runs.
// Run from tools/aspire with Aspire up. The topic names match AdventureWorks.AppHost/AppHost.cs.
// Usage: dotnet run send-notification-events.cs -- <your Entra object ID>

using System.Diagnostics;
using System.Text.Json;
using Azure.Messaging.ServiceBus;

if (args.Length != 1 || !Guid.TryParse(args[0], out var userId))
{
    Console.Error.WriteLine("Usage: dotnet run send-notification-events.cs -- <your Entra object ID>");
    return 1;
}

// Aspire picks a new host port every session, so ask Docker for it. The emulator address is always local.
var container = Docker("ps --filter name=^servicebus-[a-z]+$ --format {{.Names}}").Split('\n')[0];
if (container.Length == 0)
{
    Console.Error.WriteLine("No Service Bus emulator is running. Start Aspire first.");
    return 1;
}

var address = Docker($"port {container} 5672").Split('\n')[0];
var connectionString =
    $"Endpoint=sb://localhost:{address[(address.LastIndexOf(':') + 1)..]};" +
    "SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=SAS_KEY_VALUE;UseDevelopmentEmulator=true;";

var correlationId = $"manual-{DateTime.UtcNow:HHmmss}";
var occurredAt = DateTime.UtcNow.ToString("O");
var today = DateTime.UtcNow.ToString("yyyy-MM-dd");

var events = new (string Topic, object Payload)[]
{
    ("order-status-changed", new { correlationId, occurredAt, salesOrderId = 43659, customerId = 29825, status = 5 }),
    ("inventory-low", new { correlationId, occurredAt, productId = 316, productName = "Blade", quantityOnHand = 12, reorderPoint = 600 }),
    ("employee-hired", new { correlationId, occurredAt, employeeId = 291, departmentId = 7, hireDate = today }),
    ("employee-terminated", new { correlationId, occurredAt, employeeId = 291, departmentId = 7, terminationDate = today }),
    ("product-photo-processed", new { correlationId, occurredAt, productId = 680, productPhotoId = 70 }),
    ("vendor-alert", new { correlationId, occurredAt, vendorId = 1492, vendorName = "Australia Bike Retailer", reason = "Late deliveries" }),
    ("report-ready", new { correlationId, occurredAt, reportId = "daily-sales", reportName = "Daily sales", downloadUrl = "https://example.com/daily-sales.xlsx", targetUserId = userId.ToString() }),
};

await using var client = new ServiceBusClient(connectionString);
foreach (var (topic, payload) in events)
{
    await using var sender = client.CreateSender(topic);
    await sender.SendMessageAsync(new ServiceBusMessage(JsonSerializer.Serialize(payload)) { ContentType = "application/json" });
    Console.WriteLine($"sent {topic}");
}

Console.WriteLine($"Done. correlationId={correlationId}");
return 0;

static string Docker(string arguments)
{
    using var process = Process.Start(new ProcessStartInfo("docker", arguments) { RedirectStandardOutput = true })!;
    var output = process.StandardOutput.ReadToEnd();
    process.WaitForExit();
    return output.Trim();
}
