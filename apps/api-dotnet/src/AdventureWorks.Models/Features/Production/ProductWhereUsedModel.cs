namespace AdventureWorks.Models.Features.Production;

/// <summary>
/// Represents one path from an assembly down to a product that it uses.
/// </summary>
public sealed class ProductWhereUsedModel
{
    /// <summary>
    /// The identifier of the assembly that uses the product.
    /// </summary>
    public int AssemblyId { get; set; }

    /// <summary>
    /// The name of the assembly.
    /// </summary>
    public string AssemblyName { get; set; } = string.Empty;

    /// <summary>
    /// The height above the requested product, where 1 is a direct parent.
    /// </summary>
    public int Level { get; set; }

    /// <summary>
    /// The product identifiers from the assembly down to the requested product.
    /// </summary>
    public IReadOnlyList<int> Path { get; set; } = [];

    /// <summary>
    /// The quantity of the requested product in one unit of the assembly along this path.
    /// </summary>
    public decimal ExtendedQty { get; set; }
}
