using AdventureWorks.Domain.Entities.Sales;

namespace AdventureWorks.Application.PersistenceContracts.Repositories;

public interface ISpecialOfferRepository : IAsyncRepository<SpecialOffer>
{
    /// <summary>
    /// Lists the offers assigned to a product that are valid on a date and for a quantity,
    /// highest discount first and then by offer ID.
    /// </summary>
    /// <remarks>
    /// The start and end dates count as whole days, and both are included.
    /// </remarks>
    /// <param name="productId">the product</param>
    /// <param name="quantity">the quantity being ordered</param>
    /// <param name="asOf">the date the offers must be valid on</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    Task<IReadOnlyList<SpecialOffer>> ListEligibleAsync(
        int productId,
        int quantity,
        DateOnly asOf,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists which of the given products are already assigned to an offer.
    /// </summary>
    /// <param name="specialOfferId">the offer</param>
    /// <param name="productIds">the products to look for</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    Task<IReadOnlyList<int>> ListAssignedProductIdsAsync(
        int specialOfferId,
        IReadOnlyCollection<int> productIds,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the pair of an offer and a product, or <c>null</c> if the product is not assigned to the offer.
    /// </summary>
    /// <param name="specialOfferId">the offer</param>
    /// <param name="productId">the product</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    Task<SpecialOfferProduct?> GetProductAsync(
        int specialOfferId,
        int productId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Determines whether a sales order line uses the pair of an offer and a product.
    /// </summary>
    /// <param name="specialOfferId">the offer</param>
    /// <param name="productId">the product</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    Task<bool> HasOrderLinesAsync(
        int specialOfferId,
        int productId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Assigns products to offers in one save, so every pair is saved or none is.
    /// </summary>
    /// <param name="offerProducts">the pairs to add</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <exception cref="Exceptions.ConflictException">One of the pairs already exists.</exception>
    Task AddProductsAsync(
        IReadOnlyCollection<SpecialOfferProduct> offerProducts,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes a product from an offer.
    /// </summary>
    /// <param name="offerProduct">the pair to remove</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <exception cref="Exceptions.ConflictException">A sales order line uses the pair.</exception>
    Task RemoveProductAsync(
        SpecialOfferProduct offerProduct,
        CancellationToken cancellationToken = default);
}
