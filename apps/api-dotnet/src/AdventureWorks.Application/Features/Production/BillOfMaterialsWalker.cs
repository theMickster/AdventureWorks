using AdventureWorks.Application.Exceptions;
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
        var components = new List<ProductComponentModel>();

        // Breadth-first, so rows are produced in level order
        var pending = new Queue<(int ProductId, int[] Path, decimal Quantity)>();
        pending.Enqueue((productId, [productId], 1m));

        while (pending.TryDequeue(out var parent))
        {
            // A path holds one more product than its level
            var level = parent.Path.Length;
            if (level > maxDepth)
            {
                continue;
            }

            foreach (var line in linesByAssembly[parent.ProductId])
            {
                if (parent.Path.Contains(line.ComponentId))
                {
                    throw new ConflictException(
                        $"The bill of materials has a cycle at product {line.ComponentId}.");
                }

                int[] path = [.. parent.Path, line.ComponentId];
                var extendedQty = parent.Quantity * line.PerAssemblyQty;

                components.Add(new ProductComponentModel
                {
                    ParentProductId = line.AssemblyId,
                    ComponentId = line.ComponentId,
                    ComponentName = line.ComponentName,
                    Level = level,
                    Path = path,
                    PerAssemblyQty = line.PerAssemblyQty,
                    ExtendedQty = extendedQty,
                    UnitMeasureCode = line.UnitMeasureCode,
                    StartDate = line.StartDate,
                    EndDate = line.EndDate
                });

                pending.Enqueue((line.ComponentId, path, extendedQty));
            }
        }

        return components;
    }
}
