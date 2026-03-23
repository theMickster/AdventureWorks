using AdventureWorks.Application.PersistenceContracts.Repositories.Production;
using AdventureWorks.Models.Features.Production;
using FluentValidation;
using MediatR;

namespace AdventureWorks.Application.Features.Production.Queries;

/// <summary>
/// Handles <see cref="ReadProductPhotoQuery"/>.
/// </summary>
public sealed class ReadProductPhotoQueryHandler(
    IProductRepository productRepository,
    IValidator<ReadProductPhotoQuery> validator)
    : IRequestHandler<ReadProductPhotoQuery, ProductPhotoContentModel>
{
    private const string AnyETag = "*";

    private readonly IProductRepository _productRepository = productRepository
        ?? throw new ArgumentNullException(nameof(productRepository));

    private readonly IValidator<ReadProductPhotoQuery> _validator = validator
        ?? throw new ArgumentNullException(nameof(validator));

    /// <summary>
    /// Reads the photo, or only its entity tag when the client already has this version.
    /// </summary>
    /// <param name="request">the query containing the product, photo, size and client tags</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <exception cref="KeyNotFoundException">Thrown when the product has no such photo</exception>
    public async Task<ProductPhotoContentModel> Handle(
        ReadProductPhotoQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await _validator.ValidateAndThrowAsync(request, cancellationToken);

        var modifiedDate = await _productRepository.GetProductPhotoModifiedDateAsync(
            request.ProductId, request.PhotoId, cancellationToken) ?? throw PhotoNotFound(request);

        var etag = $"\"{request.PhotoId}-{request.Size}-{modifiedDate.Ticks:x}\"";

        if (request.IfNoneMatch.Contains(etag) || request.IfNoneMatch.Contains(AnyETag))
        {
            return new ProductPhotoContentModel { ETag = etag };
        }

        var content = await _productRepository.GetProductPhotoContentAsync(
            request.ProductId, request.PhotoId, request.Size, cancellationToken) ?? throw PhotoNotFound(request);

        return new ProductPhotoContentModel { ETag = etag, Content = content };
    }

    private static KeyNotFoundException PhotoNotFound(ReadProductPhotoQuery request) =>
        new($"Photo with ID {request.PhotoId} not found for product {request.ProductId}.");
}
