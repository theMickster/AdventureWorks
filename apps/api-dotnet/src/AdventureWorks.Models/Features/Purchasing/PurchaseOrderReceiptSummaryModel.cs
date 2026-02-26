namespace AdventureWorks.Models.Features.Purchasing;

/// <summary>
/// A single row in the purchase order search across vendors (<c>GET /api/v1/purchase-orders</c>).
/// </summary>
public sealed class PurchaseOrderReceiptSummaryModel
{
    /// <summary>
    /// The purchase order's primary key.
    /// </summary>
    public int PurchaseOrderId { get; set; }

    /// <summary>
    /// The date the purchase order was placed.
    /// </summary>
    public DateTime OrderDate { get; set; }

    /// <summary>
    /// The earliest <c>DueDate</c> across the purchase order's line items; null when it has none.
    /// </summary>
    public DateTime? DueDate { get; set; }

    /// <summary>
    /// The raw status code: 1=Pending, 2=Approved, 3=Rejected, 4=Complete.
    /// </summary>
    public byte Status { get; set; }

    /// <summary>
    /// The human-readable label for <see cref="Status"/>.
    /// </summary>
    public string StatusLabel { get; set; } = string.Empty;

    /// <summary>
    /// The purchase order's total amount due.
    /// </summary>
    public decimal TotalDue { get; set; }

    /// <summary>
    /// The vendor's primary key.
    /// </summary>
    public int VendorId { get; set; }

    /// <summary>
    /// The vendor's name.
    /// </summary>
    public string VendorName { get; set; } = string.Empty;

    /// <summary>
    /// The quantity ordered across all lines.
    /// </summary>
    public int OrderQty { get; set; }

    /// <summary>
    /// The quantity received across all lines.
    /// </summary>
    public decimal ReceivedQty { get; set; }

    /// <summary>
    /// The quantity rejected on receipt across all lines. Rejected units are not counted as short.
    /// </summary>
    public decimal RejectedQty { get; set; }

    /// <summary>
    /// Ordered less received, never below zero on any line, summed across all lines.
    /// </summary>
    public decimal ShortQty { get; set; }
}
