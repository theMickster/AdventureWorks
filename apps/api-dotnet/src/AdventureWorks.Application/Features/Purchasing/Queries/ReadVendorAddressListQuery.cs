using AdventureWorks.Models.Features.Purchasing;
using MediatR;

namespace AdventureWorks.Application.Features.Purchasing.Queries;

/// <summary>
/// Query that lists a vendor's addresses.
/// </summary>
public sealed class ReadVendorAddressListQuery : IRequest<IReadOnlyList<VendorAddressModel>>
{
    /// <summary>
    /// The vendor primary key.
    /// </summary>
    public required int VendorId { get; init; }
}
