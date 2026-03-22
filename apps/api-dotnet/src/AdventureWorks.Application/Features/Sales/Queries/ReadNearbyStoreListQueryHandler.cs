using AdventureWorks.Application.PersistenceContracts.Repositories.Sales;
using AdventureWorks.Models.Features.Sales;
using FluentValidation;
using MediatR;

namespace AdventureWorks.Application.Features.Sales.Queries;

/// <summary>
/// Handles <see cref="ReadNearbyStoreListQuery"/>.
/// </summary>
public sealed class ReadNearbyStoreListQueryHandler(
    IStoreRepository storeRepository,
    IValidator<ReadNearbyStoreListQuery> validator)
    : IRequestHandler<ReadNearbyStoreListQuery, NearbyStoreSearchResultModel>
{
    private readonly IStoreRepository _storeRepository = storeRepository
        ?? throw new ArgumentNullException(nameof(storeRepository));

    private readonly IValidator<ReadNearbyStoreListQuery> _validator = validator
        ?? throw new ArgumentNullException(nameof(validator));

    /// <summary>
    /// Reads one page of stores, nearest first. No store in range is an empty page.
    /// </summary>
    /// <param name="request">the query</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <exception cref="ValidationException">Thrown when the point or the radius is invalid</exception>
    public async Task<NearbyStoreSearchResultModel> Handle(
        ReadNearbyStoreListQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await _validator.ValidateAndThrowAsync(request, cancellationToken);

        var (stores, totalCount) = await _storeRepository.SearchNearbyStoresAsync(
            request.Parameters, cancellationToken);

        return new NearbyStoreSearchResultModel
        {
            PageNumber = request.Parameters.PageNumber,
            PageSize = request.Parameters.PageSize,
            TotalRecords = totalCount,
            Results = stores.ToList()
        };
    }
}
