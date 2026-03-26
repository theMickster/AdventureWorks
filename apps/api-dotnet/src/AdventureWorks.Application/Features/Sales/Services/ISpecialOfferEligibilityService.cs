using AdventureWorks.Models.Features.Sales;

namespace AdventureWorks.Application.Features.Sales.Services;

/// <summary>
/// Decides which special offers apply to a product.
/// </summary>
public interface ISpecialOfferEligibilityService
{
    /// <summary>
    /// Lists the offers that apply to a product, highest discount first.
    /// </summary>
    /// <remarks>
    /// An offer applies when the product is assigned to it, <paramref name="asOf"/> is within its
    /// start and end dates inclusive, and <paramref name="quantity"/> is at least its minimum and
    /// at most its maximum. Offers of every category are returned, so a caller that prices for a
    /// customer filters by category itself.
    /// </remarks>
    /// <param name="productId">the product</param>
    /// <param name="quantity">the quantity being ordered</param>
    /// <param name="asOf">the date the offers must be valid on</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <returns>the offers, empty when none applies, or null when there is no such product</returns>
    Task<IReadOnlyList<EligibleOfferModel>?> ListEligibleOffersAsync(
        int productId,
        int quantity,
        DateOnly asOf,
        CancellationToken cancellationToken = default);
}
