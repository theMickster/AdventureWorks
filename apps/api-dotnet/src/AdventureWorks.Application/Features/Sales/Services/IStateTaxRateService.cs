using AdventureWorks.Models.Features.Sales;

namespace AdventureWorks.Application.Features.Sales.Services;

/// <summary>
/// Looks up the sales tax rates of a state.
/// </summary>
public interface IStateTaxRateService
{
    /// <summary>
    /// Reads a state's tax rates, ordered by tax type.
    /// </summary>
    /// <param name="stateProvinceId">the state or province</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <returns>the rates, empty when the state has none, or null when there is no such state</returns>
    Task<StateTaxRatesModel?> GetTaxRatesAsync(int stateProvinceId, CancellationToken cancellationToken = default);
}
