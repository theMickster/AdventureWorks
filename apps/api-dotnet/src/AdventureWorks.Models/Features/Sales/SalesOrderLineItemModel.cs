namespace AdventureWorks.Models.Features.Sales;

/// <summary>
/// Represents a single line item on a sales order.
/// </summary>
public sealed class SalesOrderLineItemModel
{
    /// <summary>
    /// The line item identifier.
    /// </summary>
    public int SalesOrderDetailId { get; set; }

    /// <summary>
    /// The product identifier.
    /// </summary>
    public int ProductId { get; set; }

    /// <summary>
    /// The product name.
    /// </summary>
    public required string ProductName { get; set; }

    /// <summary>
    /// The product number, such as "BK-M82S-44".
    /// </summary>
    public string ProductNumber { get; set; } = string.Empty;

    /// <summary>
    /// The quantity ordered.
    /// </summary>
    public short OrderQty { get; set; }

    /// <summary>
    /// The unit price at time of sale.
    /// </summary>
    public decimal UnitPrice { get; set; }

    /// <summary>
    /// The unit price discount percentage applied to this line item.
    /// </summary>
    public decimal UnitPriceDiscount { get; set; }

    /// <summary>
    /// The computed line total (Qty * UnitPrice * (1 - UnitPriceDiscount)).
    /// </summary>
    public decimal LineTotal { get; set; }

    /// <summary>
    /// The special offer identifier. Offer 1 means no discount.
    /// </summary>
    public int SpecialOfferId { get; set; }

    /// <summary>
    /// The special offer description.
    /// </summary>
    public string SpecialOfferDescription { get; set; } = string.Empty;

    /// <summary>
    /// The carrier tracking number, or null when the line has none.
    /// </summary>
    public string? CarrierTrackingNumber { get; set; }
}
