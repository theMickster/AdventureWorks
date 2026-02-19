using AdventureWorks.Application.PersistenceContracts.Repositories.Purchasing;
using AdventureWorks.Models.Features.Purchasing;
using MediatR;

namespace AdventureWorks.Application.Features.Purchasing.Queries;

/// <summary>
/// Handles <see cref="ReadVendorProductListQuery"/>.
/// </summary>
/// <remarks>
/// A vendor with no products is a normal empty page; only an unknown vendor is not found.
/// </remarks>
public sealed class ReadVendorProductListQueryHandler(IVendorRepository vendorRepository)
    : IRequestHandler<ReadVendorProductListQuery, VendorProductSearchResultModel>
{
    private readonly IVendorRepository _vendorRepository = vendorRepository
        ?? throw new ArgumentNullException(nameof(vendorRepository));

    /// <summary>
    /// Lists a page of the products a vendor supplies.
    /// </summary>
    /// <param name="request">the query containing the vendor and paging parameters</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <exception cref="KeyNotFoundException">Thrown when the vendor does not exist</exception>
    public async Task<VendorProductSearchResultModel> Handle(
        ReadVendorProductListQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!await _vendorRepository.ExistsAsync(request.VendorId, cancellationToken))
        {
            throw new KeyNotFoundException($"Vendor {request.VendorId} was not found.");
        }

        var (products, totalCount) = await _vendorRepository.GetVendorProductsAsync(
            request.VendorId, request.Parameters, cancellationToken);

        return new VendorProductSearchResultModel
        {
            PageNumber = request.Parameters.PageNumber,
            PageSize = request.Parameters.PageSize,
            TotalRecords = totalCount,
            Results = products.ToList()
        };
    }
}
