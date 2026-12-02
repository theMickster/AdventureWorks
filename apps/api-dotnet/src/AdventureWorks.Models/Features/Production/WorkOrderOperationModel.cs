namespace AdventureWorks.Models.Features.Production;

/// <summary>
/// Represents one routing step (operation) of a production work order in API responses.
/// </summary>
public sealed class WorkOrderOperationModel
{
    /// <summary>
    /// The position of the operation in the routing. Values can have gaps.
    /// </summary>
    public short OperationSequence { get; set; }

    /// <summary>
    /// The identifier of the location where the operation is performed.
    /// </summary>
    public short LocationId { get; set; }

    /// <summary>
    /// The name of the location where the operation is performed.
    /// </summary>
    public string LocationName { get; set; } = string.Empty;

    /// <summary>
    /// The planned start date of the operation.
    /// </summary>
    public DateTime ScheduledStartDate { get; set; }

    /// <summary>
    /// The planned end date of the operation.
    /// </summary>
    public DateTime ScheduledEndDate { get; set; }

    /// <summary>
    /// The date the operation started, or null if it has not started.
    /// </summary>
    public DateTime? ActualStartDate { get; set; }

    /// <summary>
    /// The date the operation finished, or null if it has not finished.
    /// </summary>
    public DateTime? ActualEndDate { get; set; }

    /// <summary>
    /// The resource hours spent on the operation, or null if none are recorded.
    /// </summary>
    public decimal? ActualResourceHrs { get; set; }

    /// <summary>
    /// The planned cost of the operation.
    /// </summary>
    public decimal PlannedCost { get; set; }

    /// <summary>
    /// The actual cost of the operation, or null if none is recorded.
    /// </summary>
    public decimal? ActualCost { get; set; }
}
