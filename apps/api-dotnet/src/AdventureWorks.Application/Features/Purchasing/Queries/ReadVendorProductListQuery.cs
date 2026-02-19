using AdventureWorks.Common.Filtering;
using AdventureWorks.Models.Features.Purchasing;
using MediatR;

namespace AdventureWorks.Application.Features.Purchasing.Queries;

/// <summary>
/// Query that lists a page of the products a vendor supplies.
/// </summary>
public sealed class ReadVendorProductListQuery : IRequest<VendorProductSearchResultModel>
{
    /// <summary>
    /// The vendor primary key.
    /// </summary>
    public required int VendorId { get; init; }

    /// <summary>
    /// Pagination parameters.
    /// </summary>
    public required VendorProductParameter Parameters { get; init; }
}
