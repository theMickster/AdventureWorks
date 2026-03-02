using AdventureWorks.API.Messaging;
using Azure.Messaging.ServiceBus;

namespace AdventureWorks.UnitTests.API.Messaging;

/// <summary>
/// The expected JSON is the contract in <c>libs/typescript/event-contracts/index.d.ts</c>.
/// </summary>
public sealed class ServiceBusDomainEventPublisherTests
{
    private const string HiredTopic = "employee-hired";
    private const string TerminatedTopic = "employee-terminated";
    private static readonly DateTime OccurredAt = new(2026, 12, 25, 12, 0, 0, DateTimeKind.Utc);

    private readonly Mock<ServiceBusClient> _mockClient = new(MockBehavior.Strict);
    private readonly Mock<ServiceBusSender> _mockSender = new();
    private readonly ServiceBusDomainEventPublisher _sut;
    private ServiceBusMessage? _sent;

    public ServiceBusDomainEventPublisherTests()
    {
        _mockSender
            .Setup(x => x.SendMessageAsync(It.IsAny<ServiceBusMessage>(), It.IsAny<CancellationToken>()))
            .Callback<ServiceBusMessage, CancellationToken>((message, _) => _sent = message)
            .Returns(Task.CompletedTask);

        _sut = CreatePublisher(sendTimeout: TimeSpan.FromSeconds(30));
    }

    [Fact]
    public async Task PublishAsync_sends_EmployeeHired_in_the_contract_shapeAsync()
    {
        _mockClient.Setup(x => x.CreateSender(HiredTopic)).Returns(_mockSender.Object);

        await _sut.PublishAsync(new EmployeeHiredEvent
        {
            CorrelationId = "abc-123",
            OccurredAt = OccurredAt,
            EmployeeId = 291,
            DepartmentId = 7,
            HireDate = new DateOnly(2026, 12, 25)
        }, TestContext.Current.CancellationToken);

        AssertSent("""{"employeeId":291,"departmentId":7,"hireDate":"2026-12-25","correlationId":"abc-123","occurredAt":"2026-12-25T12:00:00Z"}""");
    }

    [Fact]
    public async Task PublishAsync_sends_EmployeeTerminated_in_the_contract_shapeAsync()
    {
        _mockClient.Setup(x => x.CreateSender(TerminatedTopic)).Returns(_mockSender.Object);

        await _sut.PublishAsync(new EmployeeTerminatedEvent
        {
            CorrelationId = "abc-123",
            OccurredAt = OccurredAt,
            EmployeeId = 291,
            DepartmentId = 7,
            TerminationDate = new DateOnly(2026, 12, 25)
        }, TestContext.Current.CancellationToken);

        AssertSent("""{"employeeId":291,"departmentId":7,"terminationDate":"2026-12-25","correlationId":"abc-123","occurredAt":"2026-12-25T12:00:00Z"}""");
    }

    [Fact]
    public async Task PublishAsync_stops_waiting_for_a_send_that_never_completesAsync()
    {
        // Like the real client while it is connecting, this send ignores its cancellation token.
        _mockSender
            .Setup(x => x.SendMessageAsync(It.IsAny<ServiceBusMessage>(), It.IsAny<CancellationToken>()))
            .Returns(new TaskCompletionSource().Task);
        _mockClient.Setup(x => x.CreateSender(HiredTopic)).Returns(_mockSender.Object);
        var sut = CreatePublisher(sendTimeout: TimeSpan.FromMilliseconds(50));

        var publish = sut.PublishAsync(new EmployeeHiredEvent
        {
            CorrelationId = "abc-123",
            OccurredAt = OccurredAt,
            EmployeeId = 291,
            DepartmentId = 7,
            HireDate = new DateOnly(2026, 12, 25)
        }, TestContext.Current.CancellationToken);
        await Task.WhenAny(publish, Task.Delay(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken));

        publish.IsFaulted.Should().BeTrue("the caller must not wait for the send");
        publish.Exception!.InnerException.Should().BeOfType<TimeoutException>();
    }

    private ServiceBusDomainEventPublisher CreatePublisher(TimeSpan sendTimeout) =>
        new(_mockClient.Object, new Dictionary<Type, string>
        {
            [typeof(EmployeeHiredEvent)] = HiredTopic,
            [typeof(EmployeeTerminatedEvent)] = TerminatedTopic
        }, sendTimeout);

    private void AssertSent(string expectedJson)
    {
        using (new AssertionScope())
        {
            _sent.Should().NotBeNull();
            _sent!.Body.ToString().Should().Be(expectedJson);
            _sent.CorrelationId.Should().Be("abc-123");
        }
    }
}
