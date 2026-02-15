using AdventureWorks.Models.Features.Production;
using MediatR;

namespace AdventureWorks.Application.Features.Production.Queries;

/// <summary>
/// Query that lists the components of an assembly by level.
/// </summary>
public sealed class ReadProductComponentListQuery : IRequest<IReadOnlyList<ProductComponentModel>>
{
    /// <summary>
    /// The deepest level that can be requested, matching the recursion limit of uspGetBillOfMaterials.
    /// </summary>
    public const int MaxDepth = 25;

    /// <summary>
    /// The identifier of the assembly.
    /// </summary>
    public required int ProductId { get; init; }

    /// <summary>
    /// The date the bill of materials rows must be effective on, or null for today.
    /// </summary>
    public DateTime? AsOf { get; init; }

    /// <summary>
    /// The deepest level to return.
    /// </summary>
    public int Depth { get; init; } = MaxDepth;
}
