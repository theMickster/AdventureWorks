using AdventureWorks.Models.Features.Sales;
using MediatR;

namespace AdventureWorks.Application.Features.Sales.Commands;

/// <summary>
/// Command to assign products to a special offer. Returns no value on success.
/// </summary>
public sealed class CreateSpecialOfferProductCommand : IRequest
{
    /// <summary>
    /// The offer that gets the products.
    /// </summary>
    public int SpecialOfferId { get; set; }

    /// <summary>
    /// The products submitted by the caller.
    /// </summary>
    public required SpecialOfferProductCreateModel Model { get; set; }

    /// <summary>
    /// Audit timestamp set by the controller before dispatching (UTC).
    /// </summary>
    public DateTime ModifiedDate { get; set; }

    /// <summary>
    /// The signed-in user, recorded on the change notification.
    /// </summary>
    public string UserName { get; set; } = string.Empty;
}
