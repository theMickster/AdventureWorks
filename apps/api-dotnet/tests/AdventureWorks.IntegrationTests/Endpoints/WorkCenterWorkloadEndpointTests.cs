using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.IntegrationTests.Setup;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Text.Json;

namespace AdventureWorks.IntegrationTests.Endpoints;

/// <summary>
/// Integration tests for the work center workload endpoint.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class WorkCenterWorkloadEndpointTests(CustomWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    private const string WorkloadUrl = "/api/v1.0/manufacturing/work-centers/workload";

    [Fact]
    public async Task GetAsync_WithDateRange_Returns200WithTotalsPerWorkCenter()
    {
        // The database is shared, so these IDs and the 1990 window belong to this test alone
        var actualStartDate = new DateTime(1990, 6, 1);

        await SeedAsync(async context =>
        {
            context.Set<Location>().Add(new Location { LocationId = 31001, Name = "Workload Test Center" });
            context.WorkOrderRoutings.Add(new WorkOrderRouting
            {
                WorkOrderId = 990001,
                ProductId = 747,
                OperationSequence = 1,
                LocationId = 31001,
                ActualStartDate = actualStartDate,
                ActualResourceHrs = 4.5m
            });
            await Task.CompletedTask;
        });

        var response = await CreateAuthenticatedClient()
            .GetAsync($"{WorkloadUrl}?startDate=1990-01-01&endDate=1990-12-31", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var document = JsonDocument.Parse(json);
        var row = document.RootElement.EnumerateArray().Should().ContainSingle().Subject;
        row.GetProperty("locationId").GetInt16().Should().Be(31001);
        row.GetProperty("locationName").GetString().Should().Be("Workload Test Center");
        row.GetProperty("operationCount").GetInt32().Should().Be(1);
        row.GetProperty("workOrderCount").GetInt32().Should().Be(1);
        row.GetProperty("totalActualResourceHrs").GetDecimal().Should().Be(4.5m);
    }

    [Fact]
    public async Task GetAsync_WithRangeContainingNoOperations_Returns200WithEmptyArray()
    {
        var response = await CreateAuthenticatedClient()
            .GetAsync($"{WorkloadUrl}?endDate=1900-01-01", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).Should().Be("[]");
    }

    [Fact]
    public async Task GetAsync_WithReversedDates_Returns400WithDateRangeError()
    {
        var response = await CreateAuthenticatedClient()
            .GetAsync($"{WorkloadUrl}?startDate=2014-06-30&endDate=2014-01-01", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))
            .Should().Contain("StartDate must be less than or equal to EndDate");
    }

    [Fact]
    public async Task GetAsync_WithoutAuth_Returns401()
    {
        var response = await CreateAnonymousClient()
            .GetAsync(WorkloadUrl, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
