namespace AdventureWorks.Models.Features.Sales;

/// <summary>
/// A special offer that applies to a product on a date and for a quantity.
/// </summary>
public sealed class EligibleOfferModel
{
    public int SpecialOfferId { get; set; }

    public string Description { get; set; } = string.Empty;

    public string Type { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    /// <summary>
    /// A fraction, so 0.02 means 2%.
    /// </summary>
    public decimal DiscountPct { get; set; }

    public int MinQty { get; set; }

    /// <summary>
    /// Null means there is no upper limit.
    /// </summary>
    public int? MaxQty { get; set; }

    public DateTime StartDate { get; set; }

    public DateTime EndDate { get; set; }
}
