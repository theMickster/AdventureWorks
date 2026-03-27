namespace AdventureWorks.Models.Features.Sales;

/// <summary>
/// The price of one quoted line.
/// </summary>
public sealed class SalesOrderQuoteLineModel
{
    public int ProductId { get; set; }

    public int Quantity { get; set; }

    /// <summary>
    /// The price of one unit for this customer, before the offer's discount.
    /// </summary>
    public decimal UnitPrice { get; set; }

    /// <summary>
    /// A fraction, so 0.02 means 2%.
    /// </summary>
    public decimal UnitPriceDiscount { get; set; }

    /// <summary>
    /// Quantity times unit price, less the discount.
    /// </summary>
    public decimal LineTotal { get; set; }

    public int SpecialOfferId { get; set; }

    public string SpecialOfferDescription { get; set; } = string.Empty;
}
