using AdventureWorks.Application.PersistenceContracts.Repositories.Production;
using AdventureWorks.Models.Features.Production;
using FluentValidation;
using MediatR;

namespace AdventureWorks.Application.Features.Production.Queries;

/// <summary>
/// Handles <see cref="ReadInventoryTransactionListQuery"/>.
/// </summary>
/// <remarks>
/// The product is a filter here, so an unknown one is an empty page rather than not found.
/// </remarks>
public sealed class ReadInventoryTransactionListQueryHandler(
    ITransactionHistoryRepository transactionHistoryRepository,
    IValidator<ReadInventoryTransactionListQuery> validator)
    : IRequestHandler<ReadInventoryTransactionListQuery, ProductTransactionPageModel>
{
    private readonly ITransactionHistoryRepository _transactionHistoryRepository = transactionHistoryRepository
        ?? throw new ArgumentNullException(nameof(transactionHistoryRepository));

    private readonly IValidator<ReadInventoryTransactionListQuery> _validator = validator
        ?? throw new ArgumentNullException(nameof(validator));

    /// <summary>
    /// Reads one cursor page of the inventory ledger.
    /// </summary>
    /// <param name="request">the query containing the filters, cursor and page size</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <exception cref="ValidationException">Thrown when a filter or the cursor is invalid</exception>
    public async Task<ProductTransactionPageModel> Handle(
        ReadInventoryTransactionListQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await _validator.ValidateAndThrowAsync(request, cancellationToken);

        return await TransactionHistoryPaging.ReadPageAsync(
            _transactionHistoryRepository, request.SearchModel, request.Cursor, request.PageSize, cancellationToken);
    }
}
