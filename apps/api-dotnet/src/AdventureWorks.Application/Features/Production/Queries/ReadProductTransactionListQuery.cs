using AdventureWorks.Models.Features.Production;
using MediatR;

namespace AdventureWorks.Application.Features.Production.Queries;

/// <summary>
/// Query that reads one cursor page of a product's transactions.
/// </summary>
public sealed class ReadProductTransactionListQuery : IRequest<ProductTransactionPageModel>
{
    /// <summary>
    /// The page size used when the caller gives none.
    /// </summary>
    public const int DefaultPageSize = 25;

    /// <summary>
    /// The largest page that can be requested.
    /// </summary>
    public const int MaxPageSize = 100;

    private readonly int _pageSize = DefaultPageSize;

    /// <summary>
    /// The product primary key.
    /// </summary>
    public required int ProductId { get; init; }

    /// <summary>
    /// Only transactions older than this ID are returned; null starts at the newest.
    /// </summary>
    public int? Cursor { get; init; }

    /// <summary>
    /// The number of transactions per page, clamped to between 1 and <see cref="MaxPageSize"/>.
    /// </summary>
    public int PageSize
    {
        get => _pageSize;
        init => _pageSize = Math.Clamp(value, 1, MaxPageSize);
    }
}
