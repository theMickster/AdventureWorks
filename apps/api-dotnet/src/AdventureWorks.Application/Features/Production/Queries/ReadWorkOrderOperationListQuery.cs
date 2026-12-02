using AdventureWorks.Models.Features.Production;
using MediatR;

namespace AdventureWorks.Application.Features.Production.Queries;

/// <summary>
/// Query to retrieve the routing operations of a single work order.
/// </summary>
public sealed class ReadWorkOrderOperationListQuery : IRequest<List<WorkOrderOperationModel>>
{
    /// <summary>
    /// The unique identifier of the work order whose operations are retrieved.
    /// </summary>
    public required int WorkOrderId { get; set; }
}
