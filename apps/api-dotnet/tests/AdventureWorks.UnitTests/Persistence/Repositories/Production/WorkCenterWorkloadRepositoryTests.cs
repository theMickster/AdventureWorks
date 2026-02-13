using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.Infrastructure.Persistence.Repositories.Production;
using AdventureWorks.UnitTests.Setup;
using FluentAssertions;

namespace AdventureWorks.UnitTests.Persistence.Repositories.Production;

[ExcludeFromCodeCoverage]
public sealed class WorkCenterWorkloadRepositoryTests : PersistenceUnitTestBase
{
    private readonly WorkCenterWorkloadRepository _sut;

    public WorkCenterWorkloadRepositoryTests()
    {
        _sut = new WorkCenterWorkloadRepository(DbContext);
    }

    [Fact]
    public async Task GetWorkloadAsync_totals_operations_distinct_work_orders_and_hours_per_location()
    {
        SeedLocation(10, "Frame Forming");
        SeedRouting(workOrderId: 1, sequence: 1, locationId: 10, hours: 2.5m, actualStartDate: StandardModifiedDate);
        SeedRouting(workOrderId: 1, sequence: 2, locationId: 10, hours: 1.25m, actualStartDate: StandardModifiedDate);
        SeedRouting(workOrderId: 2, sequence: 1, locationId: 10, hours: null, actualStartDate: StandardModifiedDate);
        await DbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _sut.GetWorkloadAsync(null, null, TestContext.Current.CancellationToken);

        var workload = result.Should().ContainSingle().Subject;
        workload.LocationId.Should().Be(10);
        workload.LocationName.Should().Be("Frame Forming");
        workload.OperationCount.Should().Be(3);
        workload.WorkOrderCount.Should().Be(2);
        workload.TotalActualResourceHrs.Should().Be(3.75m);
    }

    [Fact]
    public async Task GetWorkloadAsync_sorts_by_hours_descending_then_location_id()
    {
        SeedLocation(10, "Low");
        SeedLocation(20, "Tied Higher Id");
        SeedLocation(15, "Tied Lower Id");
        SeedRouting(workOrderId: 1, sequence: 1, locationId: 10, hours: 1m, actualStartDate: StandardModifiedDate);
        SeedRouting(workOrderId: 1, sequence: 2, locationId: 20, hours: 5m, actualStartDate: StandardModifiedDate);
        SeedRouting(workOrderId: 1, sequence: 3, locationId: 15, hours: 5m, actualStartDate: StandardModifiedDate);
        await DbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _sut.GetWorkloadAsync(null, null, TestContext.Current.CancellationToken);

        result.Select(x => x.LocationId).Should().Equal(15, 20, 10);
    }

    [Theory]
    [InlineData("2012-01-01", "2012-01-31", 6)]
    [InlineData("2012-01-01", null, 14)]
    [InlineData(null, "2012-01-31", 7)]
    [InlineData(null, null, 31)]
    public async Task GetWorkloadAsync_applies_inclusive_bounds_to_the_actual_start_date(
        string? startDate,
        string? endDate,
        int expectedHours)
    {
        // Each row has a distinct power of two, so the total identifies exactly which rows were counted
        SeedLocation(10, "Frame Forming");
        SeedRouting(1, 1, 10, 1m, new DateTime(2011, 12, 31));
        SeedRouting(2, 1, 10, 2m, new DateTime(2012, 1, 1));
        SeedRouting(3, 1, 10, 4m, new DateTime(2012, 1, 31));
        SeedRouting(4, 1, 10, 8m, new DateTime(2012, 2, 1));
        SeedRouting(5, 1, 10, 16m, actualStartDate: null);
        await DbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _sut.GetWorkloadAsync(
            startDate is null ? null : DateTime.Parse(startDate),
            endDate is null ? null : DateTime.Parse(endDate),
            TestContext.Current.CancellationToken);

        result.Should().ContainSingle().Which.TotalActualResourceHrs.Should().Be(expectedHours);
    }

    private void SeedLocation(short locationId, string name)
    {
        DbContext.Set<Location>().Add(new Location
        {
            LocationId = locationId,
            Name = name,
            ModifiedDate = StandardModifiedDate
        });
    }

    private void SeedRouting(
        int workOrderId,
        short sequence,
        short locationId,
        decimal? hours,
        DateTime? actualStartDate)
    {
        DbContext.WorkOrderRoutings.Add(new WorkOrderRouting
        {
            WorkOrderId = workOrderId,
            ProductId = 747,
            OperationSequence = sequence,
            LocationId = locationId,
            ActualStartDate = actualStartDate,
            ActualResourceHrs = hours,
            ModifiedDate = StandardModifiedDate
        });
    }
}
