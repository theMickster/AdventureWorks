using AdventureWorks.Application.PersistenceContracts.Repositories.Production;
using AdventureWorks.Common.Attributes;
using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.Infrastructure.Persistence.DbContexts;
using AdventureWorks.Models.Features.Production;
using Microsoft.EntityFrameworkCore;

namespace AdventureWorks.Infrastructure.Persistence.Repositories.Production;

/// <summary>
/// EF Core implementation of <see cref="IWorkCenterWorkloadRepository"/>.
/// </summary>
[ServiceLifetimeScoped]
public sealed class WorkCenterWorkloadRepository(AdventureWorksDbContext dbContext)
    : IWorkCenterWorkloadRepository
{
    private readonly AdventureWorksDbContext _dbContext = dbContext
        ?? throw new ArgumentNullException(nameof(dbContext));

    /// <summary>
    /// Totals routing operations, work orders and actual resource hours by location.
    /// </summary>
    /// <param name="startDate">earliest actual start date to include (inclusive), or null for no lower bound</param>
    /// <param name="endDate">latest actual start date to include (inclusive), or null for no upper bound</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <returns>The locations with matching operations, most hours first.</returns>
    public async Task<IReadOnlyList<WorkCenterWorkloadModel>> GetWorkloadAsync(
        DateTime? startDate,
        DateTime? endDate,
        CancellationToken cancellationToken = default)
    {
        var routings = _dbContext.WorkOrderRoutings.AsNoTracking();

        if (startDate.HasValue)
        {
            routings = routings.Where(routing => routing.ActualStartDate >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            routings = routings.Where(routing => routing.ActualStartDate <= endDate.Value);
        }

        var workloads = await routings
            .GroupBy(routing => routing.LocationId)
            .Select(group => new WorkCenterWorkloadModel
            {
                LocationId = group.Key,
                OperationCount = group.Count(),
                WorkOrderCount = group.Select(routing => routing.WorkOrderId).Distinct().Count(),
                TotalActualResourceHrs = group.Sum(routing => routing.ActualResourceHrs ?? 0m)
            })
            .OrderByDescending(workload => workload.TotalActualResourceHrs)
            .ThenBy(workload => workload.LocationId)
            .ToListAsync(cancellationToken);

        var locationIds = workloads.Select(workload => workload.LocationId).ToArray();
        var locationNames = await _dbContext.Set<Location>()
            .AsNoTracking()
            .Where(location => locationIds.Contains(location.LocationId))
            .ToDictionaryAsync(location => location.LocationId, location => location.Name, cancellationToken);

        foreach (var workload in workloads)
        {
            workload.LocationName = locationNames.GetValueOrDefault(workload.LocationId, string.Empty);
        }

        return workloads;
    }
}
