using AdventureWorks.Models.Features.Production;
using MediatR;

namespace AdventureWorks.Application.Features.Production.Queries;

/// <summary>
/// Query to download one size of a product's photo.
/// </summary>
public sealed class ReadProductPhotoQuery : IRequest<ProductPhotoContentModel>
{
    /// <summary>
    /// The identifier of the product the photo must belong to.
    /// </summary>
    public required int ProductId { get; init; }

    /// <summary>
    /// The unique photo identifier.
    /// </summary>
    public required int PhotoId { get; init; }

    /// <summary>
    /// One of the <see cref="Common.Constants.ProductPhotoSizeConstants"/> values.
    /// </summary>
    public required string Size { get; init; }

    /// <summary>
    /// The entity tags the client already has, with their quotes but without a <c>W/</c> prefix.
    /// A <c>*</c> matches any version.
    /// </summary>
    public IReadOnlyCollection<string> IfNoneMatch { get; init; } = [];
}
