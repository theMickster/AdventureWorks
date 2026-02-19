using AdventureWorks.Common.Filtering.Base;

namespace AdventureWorks.Common.Filtering;

/// <summary>
/// Used to support paging for the products a single vendor supplies
/// (<c>GET /api/v1/vendors/{id}/products</c>).
/// </summary>
/// <remarks>
/// Results are always ordered by product name — there is no client-facing sort parameter.
/// </remarks>
public sealed class VendorProductParameter : QueryStringParamsBase
{
    private int _take = 25;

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
}
