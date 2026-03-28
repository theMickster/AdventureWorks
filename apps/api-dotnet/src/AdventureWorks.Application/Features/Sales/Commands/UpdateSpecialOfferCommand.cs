using AdventureWorks.Models.Features.Sales;
using MediatR;

namespace AdventureWorks.Application.Features.Sales.Commands;

/// <summary>
/// Command to replace an existing special offer. Returns no value on success.
/// </summary>
public sealed class UpdateSpecialOfferCommand : IRequest
{
    /// <summary>
    /// The offer submitted by the caller. Must include the offer ID.
    /// </summary>
    public required SpecialOfferUpdateModel Model { get; set; }

    /// <summary>
    /// Audit timestamp set by the controller before dispatching (UTC).
    /// </summary>
    public DateTime ModifiedDate { get; set; }

    /// <summary>
    /// The signed-in user, recorded on the change notification.
    /// </summary>
    public string UserName { get; set; } = string.Empty;
}
