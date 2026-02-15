namespace AdventureWorks.Models.Features.Production;

/// <summary>
/// Represents one path from an assembly to a component in its bill of materials.
/// </summary>
public sealed class ProductComponentModel
{
    /// <summary>
    /// The identifier of the assembly that directly contains the component.
    /// </summary>
    public int ParentProductId { get; set; }

    /// <summary>
    /// The identifier of the component.
    /// </summary>
    public int ComponentId { get; set; }

    /// <summary>
    /// The name of the component.
    /// </summary>
    public string ComponentName { get; set; } = string.Empty;

    /// <summary>
    /// The depth below the requested product, where 1 is a direct component.
    /// </summary>
    public int Level { get; set; }

    /// <summary>
    /// The product identifiers from the requested product down to the component.
    /// </summary>
    public IReadOnlyList<int> Path { get; set; } = [];

    /// <summary>
    /// The quantity of the component in one unit of its parent.
    /// </summary>
    public decimal PerAssemblyQty { get; set; }

    /// <summary>
    /// The quantity of the component in one unit of the requested product along this path.
    /// </summary>
    public decimal ExtendedQty { get; set; }

    /// <summary>
    /// The unit of measure of the quantities.
    /// </summary>
    public string UnitMeasureCode { get; set; } = string.Empty;

    /// <summary>
    /// The date the component started being used in the parent.
    /// </summary>
    public DateTime StartDate { get; set; }

    /// <summary>
    /// The date the component stopped being used in the parent, or null if it is still used.
    /// </summary>
    public DateTime? EndDate { get; set; }
}
