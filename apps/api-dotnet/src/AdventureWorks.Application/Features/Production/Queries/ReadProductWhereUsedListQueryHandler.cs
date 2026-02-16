using AdventureWorks.Application.PersistenceContracts.Repositories.Production;
using AdventureWorks.Models.Features.Production;
using MediatR;

namespace AdventureWorks.Application.Features.Production.Queries;

/// <summary>
/// Handles <see cref="ReadProductWhereUsedListQuery"/>.
/// </summary>
/// <remarks>
/// A product that nothing uses is a normal empty list; only an unknown product is not found.
/// </remarks>
public sealed class ReadProductWhereUsedListQueryHandler(
    IProductRepository productRepository,
    IBillOfMaterialsRepository billOfMaterialsRepository)
    : IRequestHandler<ReadProductWhereUsedListQuery, IReadOnlyList<ProductWhereUsedModel>>
{
    private readonly IProductRepository _productRepository = productRepository
        ?? throw new ArgumentNullException(nameof(productRepository));

    private readonly IBillOfMaterialsRepository _billOfMaterialsRepository = billOfMaterialsRepository
        ?? throw new ArgumentNullException(nameof(billOfMaterialsRepository));

    /// <summary>
    /// Lists the assemblies that use a product.
    /// </summary>
    /// <param name="request">the query containing the product and date</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <exception cref="KeyNotFoundException">Thrown when the product does not exist</exception>
    public async Task<IReadOnlyList<ProductWhereUsedModel>> Handle(
        ReadProductWhereUsedListQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!await _productRepository.ExistsAsync(request.ProductId, cancellationToken))
        {
            throw new KeyNotFoundException($"Product with ID {request.ProductId} not found.");
        }

        var lines = await _billOfMaterialsRepository.GetEffectiveLinesAsync(
            (request.AsOf ?? DateTime.UtcNow).Date,
            cancellationToken);

        return BillOfMaterialsWalker.ListAssemblies(request.ProductId, lines);
    }
}
