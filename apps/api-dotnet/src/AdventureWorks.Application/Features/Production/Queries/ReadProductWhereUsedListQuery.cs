using AdventureWorks.Models.Features.Production;
using MediatR;

namespace AdventureWorks.Application.Features.Production.Queries;

/// <summary>
/// Query that lists the assemblies that use a product, directly or through another assembly.
/// </summary>
public sealed class ReadProductWhereUsedListQuery : IRequest<IReadOnlyList<ProductWhereUsedModel>>
{
    /// <summary>
    /// The identifier of the product being used.
    /// </summary>
    public required int ProductId { get; init; }

    /// <summary>
    /// The date the bill of materials rows must be effective on, or null for today.
    /// </summary>
    public DateTime? AsOf { get; init; }
}
