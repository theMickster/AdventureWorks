using AdventureWorks.Models.Features.Production;

namespace AdventureWorks.Application.PersistenceContracts.Repositories.Production;

/// <summary>
/// Repository contract for the work center workload report.
/// </summary>
public interface IWorkCenterWorkloadRepository
{
    /// <summary>
    /// Totals routing operations, work orders and actual resource hours by location.
    /// </summary>
    /// <param name="startDate">earliest actual start date to include (inclusive), or null for no lower bound</param>
    /// <param name="endDate">latest actual start date to include (inclusive), or null for no upper bound</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <returns>The locations with matching operations, most hours first.</returns>
    Task<IReadOnlyList<WorkCenterWorkloadModel>> GetWorkloadAsync(
        DateTime? startDate,
        DateTime? endDate,
        CancellationToken cancellationToken = default);
}
