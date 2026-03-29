using MediatR;

namespace AdventureWorks.Application.Features.Sales.Commands;

/// <summary>
/// Command to remove a product from a special offer. Returns no value on success.
/// </summary>
public sealed class DeleteSpecialOfferProductCommand : IRequest
{
    /// <summary>
    /// The offer that loses the product.
    /// </summary>
    public int SpecialOfferId { get; set; }

    /// <summary>
    /// The product to remove.
    /// </summary>
    public int ProductId { get; set; }

    /// <summary>
    /// Audit timestamp set by the controller before dispatching (UTC).
    /// </summary>
    public DateTime ModifiedDate { get; set; }

    /// <summary>
    /// The signed-in user, recorded on the change notification.
    /// </summary>
    public string UserName { get; set; } = string.Empty;
}
