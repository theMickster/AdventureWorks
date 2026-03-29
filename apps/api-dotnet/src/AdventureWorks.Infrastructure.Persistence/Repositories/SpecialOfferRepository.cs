using AdventureWorks.Application.Exceptions;
using AdventureWorks.Application.PersistenceContracts.Repositories;
using AdventureWorks.Common.Attributes;
using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.Infrastructure.Persistence.DbContexts;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace AdventureWorks.Infrastructure.Persistence.Repositories;

[ServiceLifetimeScoped]
public sealed class SpecialOfferRepository(AdventureWorksDbContext dbContext)
    : EfRepository<SpecialOffer>(dbContext), ISpecialOfferRepository
{
    // SQL Server error numbers.
    private const int PrimaryKeyViolationErrorNumber = 2627;
    private const int ForeignKeyViolationErrorNumber = 547;

    public override async Task<SpecialOffer?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await DbContext.Set<SpecialOffer>()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.SpecialOfferId == id, cancellationToken);
    }

    public override async Task<IReadOnlyList<SpecialOffer>> ListAllAsync(CancellationToken cancellationToken = default)
    {
        return await DbContext.Set<SpecialOffer>()
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SpecialOffer>> ListEligibleAsync(
        int productId,
        int quantity,
        DateOnly asOf,
        CancellationToken cancellationToken = default)
    {
        var startOfDay = asOf.ToDateTime(TimeOnly.MinValue);
        var endOfDay = asOf.ToDateTime(TimeOnly.MaxValue);

        return await DbContext.Set<SpecialOffer>()
            .AsNoTracking()
            .Where(x => x.SpecialOfferProducts.Any(product => product.ProductId == productId)
                && x.StartDate <= endOfDay
                && x.EndDate >= startOfDay
                && x.MinQty <= quantity
                && (x.MaxQty == null || x.MaxQty >= quantity))
            .OrderByDescending(x => x.DiscountPct)
            .ThenBy(x => x.SpecialOfferId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<int>> ListAssignedProductIdsAsync(
        int specialOfferId,
        IReadOnlyCollection<int> productIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(productIds);

        return await DbContext.Set<SpecialOfferProduct>()
            .AsNoTracking()
            .Where(x => x.SpecialOfferId == specialOfferId && productIds.Contains(x.ProductId))
            .Select(x => x.ProductId)
            .ToListAsync(cancellationToken);
    }

    public async Task<SpecialOfferProduct?> GetProductAsync(
        int specialOfferId,
        int productId,
        CancellationToken cancellationToken = default)
    {
        return await DbContext.Set<SpecialOfferProduct>()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.SpecialOfferId == specialOfferId && x.ProductId == productId, cancellationToken);
    }

    public async Task<bool> HasOrderLinesAsync(
        int specialOfferId,
        int productId,
        CancellationToken cancellationToken = default)
    {
        return await DbContext.Set<SalesOrderDetail>()
            .AsNoTracking()
            .AnyAsync(x => x.SpecialOfferId == specialOfferId && x.ProductId == productId, cancellationToken);
    }

    public async Task AddProductsAsync(
        IReadOnlyCollection<SpecialOfferProduct> offerProducts,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(offerProducts);

        DbContext.Set<SpecialOfferProduct>().AddRange(offerProducts);

        try
        {
            await DbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: PrimaryKeyViolationErrorNumber })
        {
            // Another request added one of the pairs after the caller looked for it.
            throw new ConflictException(
                "Another request assigned one of these products to the offer at the same time. Nothing was saved, so send the request again.",
                ex);
        }
    }

    public async Task RemoveProductAsync(
        SpecialOfferProduct offerProduct,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(offerProduct);

        DbContext.Set<SpecialOfferProduct>().Remove(offerProduct);

        try
        {
            await DbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: ForeignKeyViolationErrorNumber })
        {
            // An order line took the pair after the caller looked for one.
            throw new ConflictException(
                "The product cannot be removed from the offer, because a sales order line uses the pair.",
                ex);
        }
    }
}
