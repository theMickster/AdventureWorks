using AdventureWorks.Application.PersistenceContracts.Repositories.Production;
using AdventureWorks.Models.Features.Production;
using AutoMapper;
using MediatR;

namespace AdventureWorks.Application.Features.Production.Queries;

/// <summary>
/// Handler for retrieving the routing operations of a single work order.
/// </summary>
/// <remarks>
/// A work order without routing is a normal empty list; only an unknown work order is not found.
/// </remarks>
public sealed class ReadWorkOrderOperationListQueryHandler(
    IMapper mapper,
    IWorkOrderRepository workOrderRepository)
    : IRequestHandler<ReadWorkOrderOperationListQuery, List<WorkOrderOperationModel>>
{
    private readonly IMapper _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    private readonly IWorkOrderRepository _workOrderRepository = workOrderRepository ?? throw new ArgumentNullException(nameof(workOrderRepository));

    /// <summary>
    /// Handles the query to retrieve the routing operations of a single work order.
    /// </summary>
    /// <param name="request">the query request containing the work order identifier</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <returns>The operations in sequence order; empty when the work order has no routing</returns>
    /// <exception cref="KeyNotFoundException">Thrown when no work order exists with the given identifier</exception>
    public async Task<List<WorkOrderOperationModel>> Handle(
        ReadWorkOrderOperationListQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!await _workOrderRepository.ExistsAsync(request.WorkOrderId, cancellationToken))
        {
            throw new KeyNotFoundException($"Work order with ID {request.WorkOrderId} not found.");
        }

        var operations = await _workOrderRepository.GetOperationsByWorkOrderIdAsync(request.WorkOrderId, cancellationToken);

        return _mapper.Map<List<WorkOrderOperationModel>>(operations);
    }
}
