using AdventureWorks.Application.PersistenceContracts.Repositories.Purchasing;
using AdventureWorks.Models.Features.Purchasing;
using FluentValidation;
using MediatR;

namespace AdventureWorks.Application.Features.Purchasing.Queries;

/// <summary>
/// Handles <see cref="ReadPurchaseOrderListQuery"/>.
/// </summary>
/// <remarks>
/// The vendor is a filter here, so an unknown one is an empty page rather than not found.
/// </remarks>
public sealed class ReadPurchaseOrderListQueryHandler(
    IPurchaseOrderRepository purchaseOrderRepository,
    IValidator<ReadPurchaseOrderListQuery> validator)
    : IRequestHandler<ReadPurchaseOrderListQuery, PurchaseOrderReceiptSearchResultModel>
{
    private readonly IPurchaseOrderRepository _purchaseOrderRepository = purchaseOrderRepository
        ?? throw new ArgumentNullException(nameof(purchaseOrderRepository));

    private readonly IValidator<ReadPurchaseOrderListQuery> _validator = validator
        ?? throw new ArgumentNullException(nameof(validator));

    /// <summary>
    /// Reads one page of the purchase order search.
    /// </summary>
    /// <param name="request">the query containing the filter and paging parameters</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <exception cref="ValidationException">Thrown when a filter is invalid</exception>
    public async Task<PurchaseOrderReceiptSearchResultModel> Handle(
        ReadPurchaseOrderListQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await _validator.ValidateAndThrowAsync(request, cancellationToken);

        var (orders, totalCount) = await _purchaseOrderRepository.SearchPurchaseOrdersAsync(
            request.Parameters, cancellationToken);

        return new PurchaseOrderReceiptSearchResultModel
        {
            PageNumber = request.Parameters.PageNumber,
            PageSize = request.Parameters.PageSize,
            TotalRecords = totalCount,
            Results = orders.ToList()
        };
    }
}
