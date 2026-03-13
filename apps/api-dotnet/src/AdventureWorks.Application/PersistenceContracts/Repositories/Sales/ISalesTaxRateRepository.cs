using AdventureWorks.Domain.Entities.Sales;

namespace AdventureWorks.Application.PersistenceContracts.Repositories.Sales;

/// <summary>
/// Reads sales tax rates.
/// </summary>
public interface ISalesTaxRateRepository
{
    /// <summary>
    /// Reads a state's tax rates, ordered by tax type.
    /// </summary>
    Task<IReadOnlyList<SalesTaxRateEntity>> ListByStateAsync(
        int stateProvinceId,
        CancellationToken cancellationToken = default);
}
