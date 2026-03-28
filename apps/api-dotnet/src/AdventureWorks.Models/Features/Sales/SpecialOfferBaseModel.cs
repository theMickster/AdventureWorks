namespace AdventureWorks.Models.Features.Sales;

public abstract class SpecialOfferBaseModel
{
    public required string Description { get; set; }

    /// <summary>
    /// A fraction, so 0.15 is a 15 percent discount.
    /// </summary>
    public decimal DiscountPct { get; set; }

    public required string Type { get; set; }

    public required string Category { get; set; }

    /// <summary>
    /// The first day of the offer. A time of day is dropped.
    /// </summary>
    public DateTime StartDate { get; set; }

    /// <summary>
    /// The last day of the offer, included. A time of day is dropped.
    /// </summary>
    public DateTime EndDate { get; set; }

    public int MinQty { get; set; }

    public int? MaxQty { get; set; }
}
