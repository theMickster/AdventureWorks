namespace AdventureWorks.Models.Features.Purchasing;

/// <summary>
/// The terms on which one vendor supplies a product (<c>GET /api/v1/products/{id}/vendors</c>).
/// </summary>
public sealed class ProductVendorModel
{
    /// <summary>
    /// The vendor's primary key (BusinessEntityId).
    /// </summary>
    public int VendorId { get; set; }

    /// <summary>
    /// The vendor's name.
    /// </summary>
    public string VendorName { get; set; } = string.Empty;

    /// <summary>
    /// The vendor's usual selling price for the product.
    /// </summary>
    public decimal StandardPrice { get; set; }

    /// <summary>
    /// The cost when the product was last received from the vendor.
    /// </summary>
    public decimal? LastReceiptCost { get; set; }

    /// <summary>
    /// When the product was last received from the vendor.
    /// </summary>
    public DateTime? LastReceiptDate { get; set; }

    /// <summary>
    /// The average number of days between ordering and receiving the product.
    /// </summary>
    public int AverageLeadTime { get; set; }

    /// <summary>
    /// The smallest quantity that can be ordered.
    /// </summary>
    public int MinOrderQty { get; set; }

    /// <summary>
    /// The largest quantity that can be ordered.
    /// </summary>
    public int MaxOrderQty { get; set; }

    /// <summary>
    /// The unit the product is ordered in.
    /// </summary>
    public string UnitMeasureCode { get; set; } = string.Empty;

    /// <summary>
    /// Whether the vendor is flagged as a preferred vendor.
    /// </summary>
    public bool PreferredVendorStatus { get; set; }

    /// <summary>
    /// Whether the vendor is currently active.
    /// </summary>
    public bool ActiveFlag { get; set; }
}
