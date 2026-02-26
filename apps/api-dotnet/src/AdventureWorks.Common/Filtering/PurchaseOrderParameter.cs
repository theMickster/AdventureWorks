using AdventureWorks.Common.Filtering.Base;

namespace AdventureWorks.Common.Filtering;

/// <summary>
/// Used to support paging and filtering for the purchase order search across vendors
/// (<c>GET /api/v1/purchase-orders</c>). A null property means no filter.
/// </summary>
/// <remarks>
/// Results are always ordered by order date descending — there is no client-facing sort parameter.
/// </remarks>
public sealed class PurchaseOrderParameter : QueryStringParamsBase
{
    /// <summary>
    /// The page size used when the caller does not ask for one.
    /// </summary>
    public const int DefaultPageSize = 25;

    private int _take = DefaultPageSize;

    /// <summary>
    /// The amount of records requested to be returned to a list endpoint's caller.
    /// Overrides the base class default of 10 — this endpoint defaults to 25 per page.
    /// </summary>
    /// <remarks>
    /// Must be a true <c>override</c>, not a <c>new</c> hide: <see cref="QueryStringParamsBase.GetRecordsToSkip"/>
    /// calls <c>PageSize</c> polymorphically from the base class. The page size cannot be greater than fifty (50).
    /// </remarks>
    public override int PageSize
    {
        get => _take;
        init => _take = value <= 0 ? 1 : (value > MaxTake ? MaxTake : value);
    }

    /// <summary>
    /// Filter by vendor identifier.
    /// </summary>
    public int? VendorId { get; set; }

    /// <summary>
    /// Filter by purchase order status (1=Pending, 2=Approved, 3=Rejected, 4=Complete).
    /// </summary>
    public byte? Status { get; set; }

    /// <summary>
    /// The first order date to include.
    /// </summary>
    public DateOnly? StartDate { get; set; }

    /// <summary>
    /// The last order date to include, up to the end of that day.
    /// </summary>
    public DateOnly? EndDate { get; set; }

    /// <summary>
    /// Filter by how much was received: <c>none</c>, <c>partial</c> or <c>complete</c>.
    /// </summary>
    public string? ReceiptStatus { get; set; }
}
