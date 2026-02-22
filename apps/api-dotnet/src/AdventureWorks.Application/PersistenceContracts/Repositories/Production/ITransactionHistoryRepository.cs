using AdventureWorks.Common.Filtering;
using AdventureWorks.Models.Features.Production;

namespace AdventureWorks.Application.PersistenceContracts.Repositories.Production;

/// <summary>
/// Reads the inventory ledger, which is split between a live table and an archive table.
/// </summary>
public interface ITransactionHistoryRepository
{
    /// <summary>
    /// Retrieves transactions from the live and archive tables, newest first.
    /// </summary>
    /// <param name="searchModel">the filters to apply</param>
    /// <param name="beforeTransactionId">only return transactions older than this ID; null starts at the newest</param>
    /// <param name="take">the maximum number of transactions to return</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    Task<IReadOnlyList<ProductTransactionModel>> GetTransactionsAsync(
        InventoryTransactionSearchModel searchModel,
        int? beforeTransactionId,
        int take,
        CancellationToken cancellationToken = default);
}
