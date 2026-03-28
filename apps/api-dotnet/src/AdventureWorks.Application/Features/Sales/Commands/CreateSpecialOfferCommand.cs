using AdventureWorks.Models.Features.Sales;
using MediatR;

namespace AdventureWorks.Application.Features.Sales.Commands;

/// <summary>
/// Command to create a special offer. Returns the new offer's ID.
/// </summary>
public sealed class CreateSpecialOfferCommand : IRequest<int>
{
    /// <summary>
    /// The offer submitted by the caller.
    /// </summary>
    public required SpecialOfferCreateModel Model { get; set; }

    /// <summary>
    /// Audit timestamp set by the controller before dispatching (UTC).
    /// </summary>
    public DateTime ModifiedDate { get; set; }

    /// <summary>
    /// Uniqueness key set by the controller before dispatching.
    /// </summary>
    public Guid RowGuid { get; set; }

    /// <summary>
    /// The signed-in user, recorded on the change notification.
    /// </summary>
    public string UserName { get; set; } = string.Empty;
}
