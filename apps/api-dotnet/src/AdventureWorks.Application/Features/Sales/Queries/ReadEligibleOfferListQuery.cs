using AdventureWorks.Models.Features.Sales;
using MediatR;

namespace AdventureWorks.Application.Features.Sales.Queries;

/// <summary>
/// Query that lists the special offers that apply to a product.
/// </summary>
public sealed class ReadEligibleOfferListQuery : IRequest<IReadOnlyList<EligibleOfferModel>>
{
    /// <summary>
    /// The quantity used when none is requested.
    /// </summary>
    public const int DefaultQuantity = 1;

    /// <summary>
    /// The identifier of the product.
    /// </summary>
    public required int ProductId { get; init; }

    /// <summary>
    /// The date the offers must be valid on. Null means today in UTC.
    /// </summary>
    public DateOnly? AsOf { get; init; }

    /// <summary>
    /// The quantity being ordered.
    /// </summary>
    public int Quantity { get; init; } = DefaultQuantity;
}
