using AdventureWorks.Application.PersistenceContracts.Repositories.Sales;
using AdventureWorks.Common.Attributes;
using AdventureWorks.Common.Constants;
using AdventureWorks.Models.Features.Sales;

namespace AdventureWorks.Application.Features.Sales.Services;

/// <inheritdoc />
[ServiceLifetimeScoped]
public sealed class CurrencyConversionService(ICurrencyRateRepository currencyRateRepository)
    : ICurrencyConversionService
{
    private const int AmountDecimalPlaces = 2;

    private readonly ICurrencyRateRepository _currencyRateRepository = currencyRateRepository
        ?? throw new ArgumentNullException(nameof(currencyRateRepository));

    /// <inheritdoc />
    public async Task<CurrencyConversionModel?> ConvertAsync(
        decimal amount,
        string fromCurrencyCode,
        string toCurrencyCode,
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fromCurrencyCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(toCurrencyCode);

        var model = new CurrencyConversionModel
        {
            Amount = amount,
            From = fromCurrencyCode,
            To = toCurrencyCode
        };

        // This comes before the lookup because USD to USD has stored rows and other pairs have none.
        if (IsSame(fromCurrencyCode, toCurrencyCode))
        {
            model.Rate = 1m;
            model.RateDate = date.ToDateTime(TimeOnly.MinValue);
            model.ConvertedAmount = Round(amount);
            return model;
        }

        var toUsd = IsSame(toCurrencyCode, CurrencyConstants.Usd);
        if (!toUsd && !IsSame(fromCurrencyCode, CurrencyConstants.Usd))
        {
            throw new ArgumentException("One of the currencies must be USD.", nameof(toCurrencyCode));
        }

        // Rates are stored from USD only, so converting to USD reads the same rate and divides by it.
        var rate = await _currencyRateRepository.GetLatestRateAsync(
            CurrencyConstants.Usd,
            toUsd ? fromCurrencyCode : toCurrencyCode,
            date,
            cancellationToken);

        if (rate is null)
        {
            return null;
        }

        model.Rate = rate.EndOfDayRate;
        model.RateId = rate.CurrencyRateId;
        model.RateDate = rate.CurrencyRateDate;
        model.ConvertedAmount = Round(toUsd ? amount / rate.EndOfDayRate : amount * rate.EndOfDayRate);
        return model;
    }

    private static bool IsSame(string first, string second) =>
        string.Equals(first, second, StringComparison.OrdinalIgnoreCase);

    private static decimal Round(decimal amount) =>
        Math.Round(amount, AmountDecimalPlaces, MidpointRounding.AwayFromZero);
}
