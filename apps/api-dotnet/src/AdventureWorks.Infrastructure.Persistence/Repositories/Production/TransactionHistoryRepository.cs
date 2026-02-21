using AdventureWorks.Application.PersistenceContracts.Repositories.Production;
using AdventureWorks.Common.Attributes;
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
    public async Task<IReadOnlyList<ProductTransactionModel>> GetProductTransactionsAsync(
        int productId,
        int? beforeTransactionId,
        int take,
        CancellationToken cancellationToken = default)
    {
        var before = beforeTransactionId ?? int.MaxValue;

        var rows = await _dbContext.TransactionHistories
            .AsNoTracking()
            .Where(x => x.ProductId == productId && x.TransactionId < before)
            .OrderByDescending(x => x.TransactionId)
            .Take(take)
            .Select(x => new ProductTransactionModel
            {
                TransactionId = x.TransactionId,
                TransactionDate = x.TransactionDate,
                TransactionType = x.TransactionType,
                Quantity = x.Quantity,
                ActualCost = x.ActualCost,
                SourceOrderId = x.ReferenceOrderId,
                SourceLineId = x.ReferenceOrderLineId
            })
            .ToListAsync(cancellationToken);

        if (rows.Count < take)
        {
            rows.AddRange(await _dbContext.TransactionHistoryArchives
                .AsNoTracking()
                .Where(x => x.ProductId == productId && x.TransactionId < before)
                .OrderByDescending(x => x.TransactionId)
                .Take(take - rows.Count)
                .Select(x => new ProductTransactionModel
                {
                    TransactionId = x.TransactionId,
                    TransactionDate = x.TransactionDate,
                    TransactionType = x.TransactionType,
                    Quantity = x.Quantity,
                    ActualCost = x.ActualCost,
                    SourceOrderId = x.ReferenceOrderId,
                    SourceLineId = x.ReferenceOrderLineId
                })
                .ToListAsync(cancellationToken));
        }

        // The label is a C# switch that cannot translate to SQL, so it is mapped after materialization.
        foreach (var row in rows)
        {
            row.TransactionTypeLabel = TransactionTypeLabels.GetLabel(row.TransactionType);
        }

        return rows.AsReadOnly();
    }
}
