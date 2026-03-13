namespace AdventureWorks.Models.Features.Sales;

/// <summary>
/// The tax rates of a state.
/// </summary>
public sealed class StateTaxRatesModel
{
    public int StateProvinceId { get; set; }

    /// <summary>
    /// False when the state has no tax rate at all.
    /// </summary>
    public bool IsTaxConfigured { get; set; }

    public IReadOnlyList<StateTaxRateModel> TaxRates { get; set; } = [];
}
