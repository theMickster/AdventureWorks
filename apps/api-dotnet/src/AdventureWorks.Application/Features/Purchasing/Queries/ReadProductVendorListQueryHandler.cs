using AdventureWorks.Application.PersistenceContracts.Repositories.Production;
using AdventureWorks.Application.PersistenceContracts.Repositories.Purchasing;
using AdventureWorks.Models.Features.Purchasing;
using MediatR;

namespace AdventureWorks.Application.Features.Purchasing.Queries;

/// <summary>
/// Handles <see cref="ReadProductVendorListQuery"/>.
/// </summary>
/// <remarks>
/// A product with no vendor is a normal empty list; only an unknown product is not found.
/// </remarks>
public sealed class ReadProductVendorListQueryHandler(
    IProductRepository productRepository,
    IVendorRepository vendorRepository)
    : IRequestHandler<ReadProductVendorListQuery, IReadOnlyList<ProductVendorModel>>
{
    private readonly IProductRepository _productRepository = productRepository
        ?? throw new ArgumentNullException(nameof(productRepository));

    private readonly IVendorRepository _vendorRepository = vendorRepository
        ?? throw new ArgumentNullException(nameof(vendorRepository));

    /// <summary>
    /// Lists the vendors that supply a product.
    /// </summary>
    /// <param name="request">the query containing the product</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <exception cref="KeyNotFoundException">Thrown when the product does not exist</exception>
    public async Task<IReadOnlyList<ProductVendorModel>> Handle(
        ReadProductVendorListQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!await _productRepository.ExistsAsync(request.ProductId, cancellationToken))
        {
            throw new KeyNotFoundException($"Product with ID {request.ProductId} not found.");
        }

        return await _vendorRepository.GetProductVendorsAsync(request.ProductId, cancellationToken);
    }
}
