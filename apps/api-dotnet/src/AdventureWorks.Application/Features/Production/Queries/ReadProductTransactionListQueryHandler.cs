using AdventureWorks.Application.PersistenceContracts.Repositories.Production;
using AdventureWorks.Common.Filtering;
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

        return await TransactionHistoryPaging.ReadPageAsync(
            _transactionHistoryRepository,
            new InventoryTransactionSearchModel { ProductId = request.ProductId },
            request.Cursor,
            request.PageSize,
            cancellationToken);
    }
}
