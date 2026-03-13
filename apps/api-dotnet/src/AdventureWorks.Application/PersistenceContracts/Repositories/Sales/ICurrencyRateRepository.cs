using AdventureWorks.Common.Filtering;
using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.Models.Features.Sales;

namespace AdventureWorks.Application.PersistenceContracts.Repositories.Sales;

/// <summary>
/// Reads stored exchange rates.
/// </summary>
public interface ICurrencyRateRepository
{
    /// <summary>
    /// Reads one page of a currency pair's rates, newest first.
    /// </summary>
    /// <param name="parameters">the pair, date range and page</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    Task<(IReadOnlyList<ExchangeRateModel> Results, int TotalCount)> SearchRatesAsync(
        ExchangeRateParameter parameters,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads the pair's rate with the latest date on or before <paramref name="onOrBefore"/>.
    /// </summary>
    /// <returns>the rate, or null when the pair has none that early</returns>
    Task<CurrencyRate?> GetLatestRateAsync(
        string fromCurrencyCode,
        string toCurrencyCode,
        DateOnly onOrBefore,
        CancellationToken cancellationToken = default);
}
