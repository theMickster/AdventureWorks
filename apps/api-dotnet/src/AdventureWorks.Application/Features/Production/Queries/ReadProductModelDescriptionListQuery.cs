using AdventureWorks.Models.Features.Production;
using MediatR;

namespace AdventureWorks.Application.Features.Production.Queries;

/// <summary>
/// Query that lists a product model's descriptions.
/// </summary>
public sealed class ReadProductModelDescriptionListQuery : IRequest<IReadOnlyList<ProductModelDescriptionModel>>
{
    /// <summary>
    /// The product model primary key.
    /// </summary>
    public required int ProductModelId { get; init; }

    /// <summary>
    /// The trimmed, lower-case culture to return, or null or blank for every culture.
    /// </summary>
    public string? Culture { get; init; }
}
