using AdventureWorks.Common.Filtering;
using AdventureWorks.Domain.Entities.Purchasing;
using AdventureWorks.Models.Features.Purchasing;

namespace AdventureWorks.Application.PersistenceContracts.Repositories.Purchasing;

/// <summary>
/// Repository interface for vendor persistence operations.
/// </summary>
public interface IVendorRepository : IAsyncRepository<Vendor>
{
    /// <summary>
    /// Retrieves a paginated, risk-ranked list of vendors and the total count of vendors matching
    /// the optional <paramref name="parameters"/> filters.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Critical invariant — rank is computed before filters:</b> Each vendor's spend-rank
    /// (true SQL <c>RANK()</c> semantics: ties share a rank, computed as 1 + the count of vendors
    /// with strictly greater total spend) is always computed over the <i>full</i> vendor
    /// population first. The <c>creditRating</c>, <c>preferredVendorStatus</c>, and
    /// <c>activeFlag</c> filters in <paramref name="parameters"/> are applied only after ranking —
    /// they narrow which already-ranked rows are returned, and never change what a vendor's rank
    /// is. <see cref="VendorModel.IsHighRisk"/> is derived from that pre-filter rank, so a vendor's
    /// <c>IsHighRisk</c> value is identical whether or not a filter happens to exclude other
    /// vendors from the result page. Do not "optimize" this by ranking after filtering — that
    /// would silently change <c>IsHighRisk</c> results whenever a filter is applied.
    /// </para>
    /// <para>
    /// <b>IsHighRisk:</b> True only when <c>CreditRating &gt;= 4</c> and the vendor's rank is
    /// <c>&lt;= 52</c> (the top half of the full vendor population).
    /// </para>
    /// <para>
    /// <b>Zero-PO vendors:</b> Vendors with no purchase orders are still included, with
    /// <c>TotalSpend = 0</c> and <c>PoCount = 0</c>.
    /// </para>
    /// </remarks>
    /// <param name="parameters">the input paging and filtering parameters</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <returns>A tuple containing the paginated, risk-ranked list of vendors and the total count</returns>
    Task<(IReadOnlyList<VendorModel>, int)> GetVendorsAsync(
        VendorParameter parameters,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a single vendor's profile and spend metrics.
    /// </summary>
    /// <param name="vendorId">the vendor primary key</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <returns>The vendor detail, or <c>null</c> if no vendor with that id exists</returns>
    Task<VendorDetailModel?> GetVendorDetailAsync(int vendorId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a paginated, filterable page of a single vendor's purchase order history.
    /// </summary>
    /// <remarks>
    /// <b>Vendor-existence short-circuit:</b> <c>VendorExists</c> is checked before running the paged
    /// query, so callers can distinguish "vendor not found" (404) from "vendor found, zero purchase
    /// orders matched the filter" (200 with an empty page) without a second round trip.
    /// </remarks>
    /// <param name="vendorId">the vendor primary key</param>
    /// <param name="parameters">pagination and filter parameters (status, order date range)</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <returns>A tuple containing the paginated purchase orders, the total matching count, and whether the vendor exists at all</returns>
    Task<(IReadOnlyList<PurchaseOrderSummaryModel> Results, int TotalCount, bool VendorExists)> GetVendorPurchaseOrdersAsync(
        int vendorId,
        VendorPurchaseOrderParameter parameters,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves every vendor that supplies a product, including inactive vendors.
    /// </summary>
    /// <remarks>
    /// Preferred vendors come first, then the lowest standard price, the shortest average lead time
    /// and the lowest vendor id.
    /// </remarks>
    /// <param name="productId">the product primary key</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <returns>The vendors for the product; empty when it has none or does not exist</returns>
    Task<IReadOnlyList<ProductVendorModel>> GetProductVendorsAsync(
        int productId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a page of the products a vendor supplies, ordered by product name.
    /// </summary>
    /// <param name="vendorId">the vendor primary key</param>
    /// <param name="parameters">pagination parameters</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <returns>The page of products and the total count; empty when the vendor has none or does not exist</returns>
    Task<(IReadOnlyList<VendorProductModel> Results, int TotalCount)> GetVendorProductsAsync(
        int vendorId,
        VendorProductParameter parameters,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Determines whether a vendor with the specified identifier exists.
    /// </summary>
    /// <param name="vendorId">the vendor primary key</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    Task<bool> ExistsAsync(int vendorId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a vendor's contacts, ordered by person ID, then contact type ID.
    /// </summary>
    /// <param name="vendorId">the vendor primary key</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <returns>The contacts; empty when the business entity has none</returns>
    Task<IReadOnlyList<VendorContactModel>> GetVendorContactsAsync(
        int vendorId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a vendor's addresses, ordered by address ID, then address type ID.
    /// </summary>
    /// <param name="vendorId">the vendor primary key</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <returns>The addresses; empty when the business entity has none</returns>
    Task<IReadOnlyList<VendorAddressModel>> GetVendorAddressesAsync(
        int vendorId,
        CancellationToken cancellationToken = default);
}
