namespace AdventureWorks.Models.Features.Sales;

/// <summary>
/// One stored exchange rate.
/// </summary>
public sealed class ExchangeRateModel
{
    public int RateId { get; set; }

    public DateTime RateDate { get; set; }

    public decimal AverageRate { get; set; }

    public decimal EndOfDayRate { get; set; }
}
