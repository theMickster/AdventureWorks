using AdventureWorks.Models.Features.Sales;

namespace AdventureWorks.Application.Features.Sales.Services;

/// <summary>
/// Converts amounts between USD and another currency at a stored rate.
/// </summary>
public interface ICurrencyConversionService
{
    /// <summary>
    /// Converts an amount at the latest rate dated on or before <paramref name="date"/>.
    /// </summary>
    /// <remarks>
    /// The same currency on both sides needs no rate and converts at 1. The converted amount is
    /// rounded to 2 decimal places, half away from zero.
    /// </remarks>
    /// <param name="amount">the amount in the source currency</param>
    /// <param name="fromCurrencyCode">the currency of the amount</param>
    /// <param name="toCurrencyCode">the currency to convert to</param>
    /// <param name="date">the date to convert at</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <returns>the conversion, or null when no rate is dated that early</returns>
    /// <exception cref="ArgumentException">Thrown when the currencies differ and neither is USD</exception>
    Task<CurrencyConversionModel?> ConvertAsync(
        decimal amount,
        string fromCurrencyCode,
        string toCurrencyCode,
        DateOnly date,
        CancellationToken cancellationToken = default);
}
