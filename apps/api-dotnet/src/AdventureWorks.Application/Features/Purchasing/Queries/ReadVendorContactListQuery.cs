using AdventureWorks.Models.Features.Purchasing;
using MediatR;

namespace AdventureWorks.Application.Features.Purchasing.Queries;

/// <summary>
/// Query that lists a vendor's contacts.
/// </summary>
public sealed class ReadVendorContactListQuery : IRequest<IReadOnlyList<VendorContactModel>>
{
    /// <summary>
    /// The vendor primary key.
    /// </summary>
    public required int VendorId { get; init; }
}
