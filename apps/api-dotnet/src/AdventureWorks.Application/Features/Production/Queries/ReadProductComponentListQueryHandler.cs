using AdventureWorks.Application.PersistenceContracts.Repositories.Production;
using AdventureWorks.Models.Features.Production;
using FluentValidation;
using MediatR;

namespace AdventureWorks.Application.Features.Production.Queries;

/// <summary>
/// Handles <see cref="ReadProductComponentListQuery"/>.
/// </summary>
/// <remarks>
/// A product that is not an assembly is a normal empty list; only an unknown product is not found.
/// </remarks>
public sealed class ReadProductComponentListQueryHandler(
    IProductRepository productRepository,
    IBillOfMaterialsRepository billOfMaterialsRepository,
    IValidator<ReadProductComponentListQuery> validator)
    : IRequestHandler<ReadProductComponentListQuery, IReadOnlyList<ProductComponentModel>>
{
    private readonly IProductRepository _productRepository = productRepository
        ?? throw new ArgumentNullException(nameof(productRepository));

    private readonly IBillOfMaterialsRepository _billOfMaterialsRepository = billOfMaterialsRepository
        ?? throw new ArgumentNullException(nameof(billOfMaterialsRepository));

    private readonly IValidator<ReadProductComponentListQuery> _validator = validator
        ?? throw new ArgumentNullException(nameof(validator));

    /// <summary>
    /// Lists the components of an assembly by level.
    /// </summary>
    /// <param name="request">the query containing the product, date and depth</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <exception cref="KeyNotFoundException">Thrown when the product does not exist</exception>
    public async Task<IReadOnlyList<ProductComponentModel>> Handle(
        ReadProductComponentListQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await _validator.ValidateAndThrowAsync(request, cancellationToken);

        if (!await _productRepository.ExistsAsync(request.ProductId, cancellationToken))
        {
            throw new KeyNotFoundException($"Product with ID {request.ProductId} not found.");
        }

        var lines = await _billOfMaterialsRepository.GetEffectiveLinesAsync(
            (request.AsOf ?? DateTime.UtcNow).Date,
            cancellationToken);

        return BillOfMaterialsWalker.ListComponents(request.ProductId, lines, request.Depth);
    }
}
