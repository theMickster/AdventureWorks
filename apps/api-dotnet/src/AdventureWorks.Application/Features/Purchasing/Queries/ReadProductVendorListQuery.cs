using AdventureWorks.Models.Features.Purchasing;
using MediatR;

namespace AdventureWorks.Application.Features.Purchasing.Queries;

/// <summary>
/// Query that lists the vendors that supply a product.
/// </summary>
public sealed class ReadProductVendorListQuery : IRequest<IReadOnlyList<ProductVendorModel>>
{
    /// <summary>
    /// The product primary key.
    /// </summary>
    public required int ProductId { get; init; }
}
