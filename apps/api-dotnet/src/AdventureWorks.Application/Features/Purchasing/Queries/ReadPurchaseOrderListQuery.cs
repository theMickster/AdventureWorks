using AdventureWorks.Common.Filtering;
using AdventureWorks.Models.Features.Purchasing;
using MediatR;

namespace AdventureWorks.Application.Features.Purchasing.Queries;

/// <summary>
/// Query to search purchase orders across vendors.
/// </summary>
public sealed class ReadPurchaseOrderListQuery : IRequest<PurchaseOrderReceiptSearchResultModel>
{
    /// <summary>
    /// Pagination and filtering parameters.
    /// </summary>
    public required PurchaseOrderParameter Parameters { get; set; }
}
