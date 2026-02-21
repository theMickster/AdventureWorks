using AdventureWorks.API.Messaging;
using AdventureWorks.Domain.Entities.HumanResources;
using AdventureWorks.IntegrationTests.Setup;
using AdventureWorks.Models.Features.HumanResources;
using System.Net;
using System.Net.Http.Json;

namespace AdventureWorks.IntegrationTests.Endpoints;

public sealed class EmployeeLifecycleEndpointTests(CustomWebApplicationFactory factory) : IntegrationTestBase(factory)
{
    private const int EmployeeId = 82901;

    [Fact]
    public async Task Hire_PublishesEventWithRequestCorrelationId()
    {
        await SeedAsync(context =>
        {
            context.Employees.Add(new EmployeeEntity
            {
                BusinessEntityId = EmployeeId,
                NationalIdnumber = "82901",
                LoginId = "adventure-works\\story829",
                JobTitle = "Tester",
                MaritalStatus = "S",
                Gender = "F",
                CurrentFlag = false
            });
            return Task.CompletedTask;
        });
        var client = CreateAuthenticatedClient();
        client.DefaultRequestHeaders.Add("X-Correlation-ID", "abc-123");

        var response = await client.PostAsJsonAsync(
            $"/api/v1.0/employees/{EmployeeId}/lifecycle/hire",
            new EmployeeHireModel
            {
                EmployeeId = EmployeeId,
                HireDate = new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc),
                DepartmentId = 7,
                ShiftId = 1,
                InitialPayRate = 25m,
                PayFrequency = 2
            },
            TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var published = Factory.DomainEvents.Published.OfType<EmployeeHiredEvent>().Single(x => x.EmployeeId == EmployeeId);
        published.CorrelationId.Should().Be("abc-123");
        published.DepartmentId.Should().Be(7);
        published.HireDate.Should().Be(new DateOnly(2026, 1, 5));
    }
}
