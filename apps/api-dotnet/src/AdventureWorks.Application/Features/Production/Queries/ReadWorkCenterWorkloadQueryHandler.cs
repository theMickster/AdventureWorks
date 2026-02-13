using AdventureWorks.Application.PersistenceContracts.Repositories.Production;
using AdventureWorks.Models.Features.Production;
using FluentValidation;
using MediatR;

namespace AdventureWorks.Application.Features.Production.Queries;

/// <summary>
/// Handles <see cref="ReadWorkCenterWorkloadQuery"/> by validating the date range and reading the workload.
/// </summary>
public sealed class ReadWorkCenterWorkloadQueryHandler(
    IWorkCenterWorkloadRepository workCenterWorkloadRepository,
    IValidator<ReadWorkCenterWorkloadQuery> validator)
    : IRequestHandler<ReadWorkCenterWorkloadQuery, IReadOnlyList<WorkCenterWorkloadModel>>
{
    private readonly IWorkCenterWorkloadRepository _workCenterWorkloadRepository = workCenterWorkloadRepository
        ?? throw new ArgumentNullException(nameof(workCenterWorkloadRepository));

    private readonly IValidator<ReadWorkCenterWorkloadQuery> _validator = validator
        ?? throw new ArgumentNullException(nameof(validator));

    /// <summary>
    /// Retrieves resource hours totaled by work center.
    /// </summary>
    /// <param name="request">the query containing the optional date range</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <returns>One model per work center with operations in the range.</returns>
    public async Task<IReadOnlyList<WorkCenterWorkloadModel>> Handle(
        ReadWorkCenterWorkloadQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await _validator.ValidateAndThrowAsync(request, cancellationToken);

        return await _workCenterWorkloadRepository.GetWorkloadAsync(
            request.StartDate,
            request.EndDate,
            cancellationToken);
    }
}
