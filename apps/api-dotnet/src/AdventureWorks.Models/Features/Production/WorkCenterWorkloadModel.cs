namespace AdventureWorks.Models.Features.Production;

/// <summary>
/// Represents the routing workload of one work center (location) in API responses.
/// </summary>
public sealed class WorkCenterWorkloadModel
{
    /// <summary>
    /// The identifier of the location.
    /// </summary>
    public short LocationId { get; set; }

    /// <summary>
    /// The name of the location.
    /// </summary>
    public string LocationName { get; set; } = string.Empty;

    /// <summary>
    /// The number of routing operations performed at the location.
    /// </summary>
    public int OperationCount { get; set; }

    /// <summary>
    /// The number of distinct work orders that have an operation at the location.
    /// </summary>
    public int WorkOrderCount { get; set; }

    /// <summary>
    /// The total actual resource hours recorded at the location.
    /// </summary>
    public decimal TotalActualResourceHrs { get; set; }
}
