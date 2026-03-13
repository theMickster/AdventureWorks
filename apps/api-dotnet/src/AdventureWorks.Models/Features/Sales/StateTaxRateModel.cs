namespace AdventureWorks.Models.Features.Sales;

/// <summary>
/// One tax rate of a state.
/// </summary>
public sealed class StateTaxRateModel
{
    public byte TaxType { get; set; }

    public string TypeLabel { get; set; } = string.Empty;

    /// <summary>
    /// A percentage, so 8.8 means 8.8%.
    /// </summary>
    public decimal TaxRate { get; set; }

    public string Name { get; set; } = string.Empty;
}
