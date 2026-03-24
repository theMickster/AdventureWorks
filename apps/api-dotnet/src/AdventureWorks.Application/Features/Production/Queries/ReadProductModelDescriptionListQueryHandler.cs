using AdventureWorks.Application.PersistenceContracts.Repositories;
using AdventureWorks.Models.Features.Production;
using MediatR;

namespace AdventureWorks.Application.Features.Production.Queries;

/// <summary>
/// Handles <see cref="ReadProductModelDescriptionListQuery"/>.
/// </summary>
/// <remarks>
/// A model with no text in the culture is a normal empty list, with no fallback to another culture.
/// Only an unknown model is not found.
/// </remarks>
public sealed class ReadProductModelDescriptionListQueryHandler(IProductModelRepository productModelRepository)
    : IRequestHandler<ReadProductModelDescriptionListQuery, IReadOnlyList<ProductModelDescriptionModel>>
{
    private readonly IProductModelRepository _productModelRepository = productModelRepository
        ?? throw new ArgumentNullException(nameof(productModelRepository));

    /// <summary>
    /// Lists a product model's descriptions.
    /// </summary>
    /// <param name="request">the query containing the model and culture</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <exception cref="KeyNotFoundException">Thrown when the product model does not exist</exception>
    public async Task<IReadOnlyList<ProductModelDescriptionModel>> Handle(
        ReadProductModelDescriptionListQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!await _productModelRepository.ExistsAsync(request.ProductModelId, cancellationToken))
        {
            throw new KeyNotFoundException($"Product model with ID {request.ProductModelId} not found.");
        }

        return await _productModelRepository.GetDescriptionsAsync(
            request.ProductModelId, request.Culture, cancellationToken);
    }
}
