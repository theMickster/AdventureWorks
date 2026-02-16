using AdventureWorks.Application.Exceptions;
using AdventureWorks.Application.Features.Production.Queries;
using AdventureWorks.Application.PersistenceContracts.Repositories.Production;
using AdventureWorks.Models.Features.Production;

namespace AdventureWorks.Application.Features.Production;

/// <summary>
/// Walks bill of materials rows in memory.
/// </summary>
public static class BillOfMaterialsWalker
{
    /// <summary>
    /// Lists every path from a product down to its components, ordered by level and then by
    /// the component identifiers along the path.
    /// </summary>
    /// <param name="productId">the product to start from</param>
    /// <param name="lines">the effective bill of materials rows</param>
    /// <param name="maxDepth">the deepest level to return</param>
    /// <exception cref="ConflictException">
    /// Thrown when a path within <paramref name="maxDepth"/> returns to a product already on it.
    /// </exception>
    public static IReadOnlyList<ProductComponentModel> ListComponents(
        int productId,
        IReadOnlyList<BillOfMaterialsLine> lines,
        int maxDepth)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var linesByAssembly = lines.OrderBy(x => x.ComponentId).ToLookup(x => x.AssemblyId);

        return Walk(productId, linesByAssembly, x => x.ComponentId, maxDepth)
            .Select(x => new ProductComponentModel
            {
                ParentProductId = x.Line.AssemblyId,
                ComponentId = x.Line.ComponentId,
                ComponentName = x.Line.ComponentName,
                Level = x.Path.Length - 1,
                Path = x.Path,
                PerAssemblyQty = x.Line.PerAssemblyQty,
                ExtendedQty = x.Quantity,
                UnitMeasureCode = x.Line.UnitMeasureCode,
                StartDate = x.Line.StartDate,
                EndDate = x.Line.EndDate
            })
            .ToList();
    }

    /// <summary>
    /// Lists every path from a product up to the assemblies that contain it, ordered by level
    /// and then by the assembly identifiers going up the path.
    /// </summary>
    /// <remarks>
    /// Each path reads from the assembly down to the product, as <see cref="ListComponents"/>
    /// returns it, so the same path carries the same quantity in both.
    /// </remarks>
    /// <param name="productId">the product to start from</param>
    /// <param name="lines">the effective bill of materials rows</param>
    /// <exception cref="ConflictException">
    /// Thrown when a path returns to a product already on it.
    /// </exception>
    public static IReadOnlyList<ProductWhereUsedModel> ListAssemblies(
        int productId,
        IReadOnlyList<BillOfMaterialsLine> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var linesByComponent = lines.OrderBy(x => x.AssemblyId).ToLookup(x => x.ComponentId);

        return Walk(productId, linesByComponent, x => x.AssemblyId, ReadProductComponentListQuery.MaxDepth)
            .Select(x => new ProductWhereUsedModel
            {
                AssemblyId = x.Line.AssemblyId,
                AssemblyName = x.Line.AssemblyName,
                Level = x.Path.Length - 1,
                Path = x.Path.Reverse().ToArray(),
                ExtendedQty = x.Quantity
            })
            .ToList();
    }

    /// <summary>
    /// Follows the rows breadth-first from a product, so steps are produced in level order.
    /// Each path starts at that product and ends at the product the step reached.
    /// </summary>
    private static IEnumerable<(BillOfMaterialsLine Line, int[] Path, decimal Quantity)> Walk(
        int productId,
        ILookup<int, BillOfMaterialsLine> linesByProduct,
        Func<BillOfMaterialsLine, int> nextProductId,
        int maxDepth)
    {
        var pending = new Queue<(int ProductId, int[] Path, decimal Quantity)>();
        pending.Enqueue((productId, [productId], 1m));

        while (pending.TryDequeue(out var current))
        {
            // A path holds one more product than its level
            if (current.Path.Length > maxDepth)
            {
                continue;
            }

            foreach (var line in linesByProduct[current.ProductId])
            {
                var next = nextProductId(line);
                if (current.Path.Contains(next))
                {
                    throw new ConflictException($"The bill of materials has a cycle at product {next}.");
                }

                int[] path = [.. current.Path, next];
                var quantity = current.Quantity * line.PerAssemblyQty;

                yield return (line, path, quantity);

                pending.Enqueue((next, path, quantity));
            }
        }
    }
}
