using AdventureWorks.Application.PersistenceContracts.Repositories;
using AdventureWorks.Common.Attributes;
using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.Infrastructure.Persistence.DbContexts;
using AdventureWorks.Models.Features.Production;
using Microsoft.EntityFrameworkCore;

namespace AdventureWorks.Infrastructure.Persistence.Repositories;

[ServiceLifetimeScoped]
public sealed class ProductModelRepository(AdventureWorksDbContext dbContext)
    : IProductModelRepository
{
    private readonly AdventureWorksDbContext _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));

    public async Task<ProductModel?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Set<ProductModel>()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.ProductModelId == id, cancellationToken);
    }

    public async Task<IReadOnlyList<ProductModel>> ListAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Set<ProductModel>()
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Set<ProductModel>()
            .AsNoTracking()
            .AnyAsync(x => x.ProductModelId == id, cancellationToken);
    }

    public async Task<IReadOnlyList<ProductModelDescriptionModel>> GetDescriptionsAsync(int id, string? culture, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Set<ProductModelProductDescriptionCulture>()
            .AsNoTracking()
            .Where(x => x.ProductModelId == id);

        if (!string.IsNullOrWhiteSpace(culture))
        {
            // CultureID is nchar(6). SQL Server ignores the padding in a comparison, but InMemory does not.
            query = query.Where(x => x.CultureId.Trim() == culture);
        }

        return await query
            .OrderBy(x => x.CultureId)
            .Select(x => new ProductModelDescriptionModel
            {
                Culture = x.CultureId.Trim(),
                Description = x.ProductDescription.Description
            })
            .ToListAsync(cancellationToken);
    }
}
