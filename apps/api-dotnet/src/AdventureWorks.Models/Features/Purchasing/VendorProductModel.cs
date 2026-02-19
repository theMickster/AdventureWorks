namespace AdventureWorks.Models.Features.Purchasing;

/// <summary>
/// One product a vendor supplies, and the terms it is supplied on (<c>GET /api/v1/vendors/{id}/products</c>).
/// </summary>
public sealed class VendorProductModel
{
    /// <summary>
    /// The product's primary key.
    /// </summary>
    public int ProductId { get; set; }

    /// <summary>
    /// The product's name.
    /// </summary>
    public string ProductName { get; set; } = string.Empty;

    /// <summary>
    /// The product's inventory number.
    /// </summary>
    public string ProductNumber { get; set; } = string.Empty;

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
}
