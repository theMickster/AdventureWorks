using AdventureWorks.Common.Filtering;
using AdventureWorks.Models.Features.Production;
using MediatR;

namespace AdventureWorks.Application.Features.Production.Queries;

/// <summary>
/// Query that reads one cursor page of the inventory ledger across all products.
/// </summary>
public sealed class ReadInventoryTransactionListQuery : IRequest<ProductTransactionPageModel>
{
    private readonly int _pageSize = ReadProductTransactionListQuery.DefaultPageSize;

    /// <summary>
    /// The filters to apply.
    /// </summary>
    public InventoryTransactionSearchModel SearchModel { get; init; } = new();

    /// <summary>
    /// Only transactions older than this ID are returned; null starts at the newest.
    /// </summary>
    public int? Cursor { get; init; }

    /// <summary>
    /// The number of transactions per page, clamped to between 1 and
    /// <see cref="ReadProductTransactionListQuery.MaxPageSize"/>.
    /// </summary>
    public int PageSize
    {
        get => _pageSize;
        init => _pageSize = Math.Clamp(value, 1, ReadProductTransactionListQuery.MaxPageSize);
    }
}
