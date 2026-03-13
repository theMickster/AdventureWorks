using AdventureWorks.Application.PersistenceContracts.Repositories.Sales;
using AdventureWorks.Common.Attributes;
using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.Infrastructure.Persistence.DbContexts;
using Microsoft.EntityFrameworkCore;

namespace AdventureWorks.Infrastructure.Persistence.Repositories.Sales;

/// <summary>
/// Reads <c>Sales.SalesTaxRate</c>.
/// </summary>
[ServiceLifetimeScoped]
public sealed class SalesTaxRateRepository(AdventureWorksDbContext dbContext) : ISalesTaxRateRepository
{
    private readonly AdventureWorksDbContext _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));

    /// <inheritdoc />
    public async Task<IReadOnlyList<SalesTaxRateEntity>> ListByStateAsync(
        int stateProvinceId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.SalesTaxRates
            .AsNoTracking()
            .Where(x => x.StateProvinceId == stateProvinceId)
            .OrderBy(x => x.TaxType)
            .ToListAsync(cancellationToken);
    }
}
