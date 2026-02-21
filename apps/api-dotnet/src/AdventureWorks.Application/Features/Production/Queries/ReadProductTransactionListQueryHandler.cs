using AdventureWorks.Application.PersistenceContracts.Repositories.Production;
using AdventureWorks.Models.Features.Production;
using MediatR;

namespace AdventureWorks.Application.Features.Production.Queries;

/// <summary>
/// Handles <see cref="ReadProductTransactionListQuery"/>.
/// </summary>
/// <remarks>
/// A product with no transactions is a normal empty page; only an unknown product is not found.
/// </remarks>
public sealed class ReadProductTransactionListQueryHandler(
    IProductRepository productRepository,
    ITransactionHistoryRepository transactionHistoryRepository)
    : IRequestHandler<ReadProductTransactionListQuery, ProductTransactionPageModel>
{
    private readonly IProductRepository _productRepository = productRepository
        ?? throw new ArgumentNullException(nameof(productRepository));

    private readonly ITransactionHistoryRepository _transactionHistoryRepository = transactionHistoryRepository
        ?? throw new ArgumentNullException(nameof(transactionHistoryRepository));

    /// <summary>
    /// Reads one cursor page of a product's transactions.
    /// </summary>
    /// <param name="request">the query containing the product, cursor and page size</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <exception cref="KeyNotFoundException">Thrown when the product does not exist</exception>
    public async Task<ProductTransactionPageModel> Handle(
        ReadProductTransactionListQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!await _productRepository.ExistsAsync(request.ProductId, cancellationToken))
        {
            throw new KeyNotFoundException($"Product with ID {request.ProductId} not found.");
        }

        // One extra row shows whether another page follows.
        var rows = await _transactionHistoryRepository.GetProductTransactionsAsync(
            request.ProductId, request.Cursor, request.PageSize + 1, cancellationToken);

        if (rows.Count <= request.PageSize)
        {
            return new ProductTransactionPageModel { Items = rows };
        }

        var items = rows.Take(request.PageSize).ToList();

        return new ProductTransactionPageModel { Items = items, NextCursor = items[^1].TransactionId };
    }
}
