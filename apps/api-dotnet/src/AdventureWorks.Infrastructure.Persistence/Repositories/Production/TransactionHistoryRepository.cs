using AdventureWorks.Application.PersistenceContracts.Repositories.Production;
using AdventureWorks.Common.Attributes;
using AdventureWorks.Common.Filtering;
using AdventureWorks.Infrastructure.Persistence.DbContexts;
using AdventureWorks.Models.Features.Production;
using Microsoft.EntityFrameworkCore;

namespace AdventureWorks.Infrastructure.Persistence.Repositories.Production;

/// <summary>
/// EF Core implementation of <see cref="ITransactionHistoryRepository"/>.
/// </summary>
/// <remarks>
/// Relies on every archive <c>TransactionID</c> being lower than every live one, so that reading the live
/// table first and then the archive yields one newest-first sequence without merging.
/// </remarks>
[ServiceLifetimeScoped]
public sealed class TransactionHistoryRepository(AdventureWorksDbContext dbContext)
    : ITransactionHistoryRepository
{
    private readonly AdventureWorksDbContext _dbContext = dbContext
        ?? throw new ArgumentNullException(nameof(dbContext));

    /// <inheritdoc />
    public async Task<IReadOnlyList<ProductTransactionModel>> GetTransactionsAsync(
        InventoryTransactionSearchModel searchModel,
        int? beforeTransactionId,
        int take,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(searchModel);

        var before = beforeTransactionId ?? int.MaxValue;

        var live = _dbContext.TransactionHistories
            .AsNoTracking()
            .Select(x => new ProductTransactionModel
            {
                TransactionId = x.TransactionId,
                ProductId = x.ProductId,
                TransactionDate = x.TransactionDate,
                TransactionType = x.TransactionType,
                Quantity = x.Quantity,
                ActualCost = x.ActualCost,
                SourceOrderId = x.ReferenceOrderId,
                SourceLineId = x.ReferenceOrderLineId
            });

        var rows = await ReadNewestAsync(live, searchModel, before, take, cancellationToken);

        if (rows.Count < take)
        {
            var archive = _dbContext.TransactionHistoryArchives
                .AsNoTracking()
                .Select(x => new ProductTransactionModel
                {
                    TransactionId = x.TransactionId,
                    ProductId = x.ProductId,
                    TransactionDate = x.TransactionDate,
                    TransactionType = x.TransactionType,
                    Quantity = x.Quantity,
                    ActualCost = x.ActualCost,
                    SourceOrderId = x.ReferenceOrderId,
                    SourceLineId = x.ReferenceOrderLineId
                });

            rows.AddRange(await ReadNewestAsync(archive, searchModel, before, take - rows.Count, cancellationToken));
        }

        // The label is a C# switch that cannot translate to SQL, so it is mapped after materialization.
        foreach (var row in rows)
        {
            row.TransactionTypeLabel = TransactionTypeLabels.GetLabel(row.TransactionType);
        }

        return rows.AsReadOnly();
    }

    private static Task<List<ProductTransactionModel>> ReadNewestAsync(
        IQueryable<ProductTransactionModel> query,
        InventoryTransactionSearchModel searchModel,
        int before,
        int take,
        CancellationToken cancellationToken)
    {
        query = query.Where(x => x.TransactionId < before);

        if (searchModel.ProductId is { } productId)
        {
            query = query.Where(x => x.ProductId == productId);
        }

        if (searchModel.TransactionType is { } transactionType)
        {
            query = query.Where(x => x.TransactionType == transactionType);
        }

        if (searchModel.StartDate is { } startDate)
        {
            var from = startDate.ToDateTime(TimeOnly.MinValue);
            query = query.Where(x => x.TransactionDate >= from);
        }

        if (searchModel.EndDate is { } endDate)
        {
            // The last tick of the day, because adding a day would overflow on 9999-12-31.
            var through = endDate.ToDateTime(TimeOnly.MaxValue);
            query = query.Where(x => x.TransactionDate <= through);
        }

        return query
            .OrderByDescending(x => x.TransactionId)
            .Take(take)
            .ToListAsync(cancellationToken);
    }
}
