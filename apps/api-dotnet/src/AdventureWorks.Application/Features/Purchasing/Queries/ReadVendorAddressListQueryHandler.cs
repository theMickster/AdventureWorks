using AdventureWorks.Application.PersistenceContracts.Repositories.Purchasing;
using AdventureWorks.Models.Features.Purchasing;
using MediatR;

namespace AdventureWorks.Application.Features.Purchasing.Queries;

/// <summary>
/// Handles <see cref="ReadVendorAddressListQuery"/>.
/// </summary>
/// <remarks>
/// A vendor with no addresses is a normal empty list; only an unknown vendor is not found.
/// </remarks>
public sealed class ReadVendorAddressListQueryHandler(IVendorRepository vendorRepository)
    : IRequestHandler<ReadVendorAddressListQuery, IReadOnlyList<VendorAddressModel>>
{
    private readonly IVendorRepository _vendorRepository = vendorRepository
        ?? throw new ArgumentNullException(nameof(vendorRepository));

    /// <summary>
    /// Lists a vendor's addresses.
    /// </summary>
    /// <param name="request">the query containing the vendor</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <exception cref="KeyNotFoundException">Thrown when the vendor does not exist</exception>
    public async Task<IReadOnlyList<VendorAddressModel>> Handle(
        ReadVendorAddressListQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!await _vendorRepository.ExistsAsync(request.VendorId, cancellationToken))
        {
            throw new KeyNotFoundException($"Vendor {request.VendorId} was not found.");
        }

        return await _vendorRepository.GetVendorAddressesAsync(request.VendorId, cancellationToken);
    }
}
