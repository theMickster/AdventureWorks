using AdventureWorks.Models.Features.Production;
using MediatR;

namespace AdventureWorks.Application.Features.Production.Queries;

/// <summary>
/// Query that returns resource hours totaled by work center.
/// </summary>
public sealed class ReadWorkCenterWorkloadQuery : IRequest<IReadOnlyList<WorkCenterWorkloadModel>>
{
    /// <summary>
    /// The earliest actual start date to include (inclusive).
    /// </summary>
    public DateTime? StartDate { get; init; }

    /// <summary>
    /// The latest actual start date to include (inclusive).
    /// </summary>
    public DateTime? EndDate { get; init; }
}
