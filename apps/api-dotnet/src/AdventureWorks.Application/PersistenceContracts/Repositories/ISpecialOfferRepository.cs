using AdventureWorks.Domain.Entities.Sales;

namespace AdventureWorks.Application.PersistenceContracts.Repositories;

public interface ISpecialOfferRepository
{
    Task<IReadOnlyList<SpecialOffer>> ListAllAsync(CancellationToken cancellationToken = default);

    Task<SpecialOffer?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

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
}
