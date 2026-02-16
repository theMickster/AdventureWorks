using AdventureWorks.Application.PersistenceContracts.Repositories.Production;
using AdventureWorks.Common.Attributes;
using AdventureWorks.Infrastructure.Persistence.DbContexts;
using Microsoft.EntityFrameworkCore;

namespace AdventureWorks.Infrastructure.Persistence.Repositories.Production;

/// <summary>
/// EF Core implementation of <see cref="IBillOfMaterialsRepository"/>.
/// </summary>
[ServiceLifetimeScoped]
public sealed class BillOfMaterialsRepository(AdventureWorksDbContext dbContext)
    : IBillOfMaterialsRepository
{
    private readonly AdventureWorksDbContext _dbContext = dbContext
        ?? throw new ArgumentNullException(nameof(dbContext));

    /// <inheritdoc />
    public async Task<IReadOnlyList<BillOfMaterialsLine>> GetEffectiveLinesAsync(
        DateTime asOf,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.BillsOfMaterials
            .AsNoTracking()
            .Where(x => x.ProductAssemblyId != null
                && x.StartDate <= asOf
                && (x.EndDate == null || x.EndDate > asOf))
            .Select(x => new BillOfMaterialsLine(
                x.ProductAssemblyId!.Value,
                x.ProductAssembly.Name,
                x.ComponentId,
                x.Component.Name,
                x.PerAssemblyQty,
                x.UnitMeasureCode,
                x.StartDate,
                x.EndDate))
            .ToListAsync(cancellationToken);
    }
}
