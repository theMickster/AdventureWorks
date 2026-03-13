namespace AdventureWorks.Models.Features.Sales;

/// <summary>
/// An amount converted at a stored rate, with the rate that was used.
/// </summary>
public sealed class CurrencyConversionModel
{
    public decimal Amount { get; set; }

    public string From { get; set; } = string.Empty;

    public string To { get; set; } = string.Empty;

    public decimal ConvertedAmount { get; set; }

    /// <summary>
    /// The end-of-day rate from USD, so a conversion to USD divides by it. It is 1 when both
    /// currencies are the same.
    /// </summary>
    public decimal Rate { get; set; }

    /// <summary>
    /// Null when both currencies are the same, because no stored rate is used.
    /// </summary>
    public int? RateId { get; set; }

    /// <summary>
    /// The date of the stored rate, or the requested date when both currencies are the same.
    /// </summary>
    public DateTime RateDate { get; set; }
}
