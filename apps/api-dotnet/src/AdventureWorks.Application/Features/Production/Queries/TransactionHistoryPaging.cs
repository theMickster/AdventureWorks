using AdventureWorks.Application.PersistenceContracts.Repositories.Production;
using AdventureWorks.Common.Filtering;
using AdventureWorks.Models.Features.Production;

namespace AdventureWorks.Application.Features.Production.Queries;

/// <summary>
/// Cursor paging shared by the queries that read the inventory ledger.
/// </summary>
internal static class TransactionHistoryPaging
{
    /// <summary>
    /// Reads one cursor page of transactions, newest first.
    /// </summary>
    /// <param name="repository">the ledger to read from</param>
    /// <param name="searchModel">the filters to apply</param>
    /// <param name="cursor">only return transactions older than this ID; null starts at the newest</param>
    /// <param name="pageSize">the number of transactions per page</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    public static async Task<ProductTransactionPageModel> ReadPageAsync(
        ITransactionHistoryRepository repository,
        InventoryTransactionSearchModel searchModel,
        int? cursor,
        int pageSize,
        CancellationToken cancellationToken)
    {
        // One extra row shows whether another page follows.
        var rows = await repository.GetTransactionsAsync(searchModel, cursor, pageSize + 1, cancellationToken);

        if (rows.Count <= pageSize)
        {
            return new ProductTransactionPageModel { Items = rows };
        }

        var items = rows.Take(pageSize).ToList();

        return new ProductTransactionPageModel { Items = items, NextCursor = items[^1].TransactionId };
    }
}
