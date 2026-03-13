using AdventureWorks.Common.Filtering.Base;

namespace AdventureWorks.Common.Filtering;

/// <summary>
/// Paging and filtering for the exchange rate history of a currency pair
/// (<c>GET /api/v1/exchange-rates</c>). Results are always newest rate date first.
/// </summary>
public sealed class ExchangeRateParameter : QueryStringParamsBase
{
    /// <summary>
    /// The page size used when the caller does not ask for one.
    /// </summary>
    public const int DefaultPageSize = 25;

    private int _take = DefaultPageSize;

    /// <summary>
    /// Rates per page, 25 by default and 50 at most.
    /// </summary>
    /// <remarks>
    /// Must be a true <c>override</c>, not a <c>new</c> hide, because
    /// <see cref="QueryStringParamsBase.GetRecordsToSkip"/> reads it through the base class.
    /// </remarks>
    public override int PageSize
    {
        get => _take;
        init => _take = value <= 0 ? 1 : (value > MaxTake ? MaxTake : value);
    }

    /// <summary>
    /// The currency code the rates convert from.
    /// </summary>
    public string? From { get; set; }

    /// <summary>
    /// The currency code the rates convert to.
    /// </summary>
    public string? To { get; set; }

    /// <summary>
    /// The first rate date to include.
    /// </summary>
    public DateOnly? StartDate { get; set; }

    /// <summary>
    /// The last rate date to include.
    /// </summary>
    public DateOnly? EndDate { get; set; }
}
