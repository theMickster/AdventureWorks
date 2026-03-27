namespace AdventureWorks.Common.Constants;

/// <summary>
/// Must match the values in <c>Sales.SpecialOffer</c>.
/// </summary>
public static class SpecialOfferConstants
{
    /// <summary>
    /// The "No Discount" offer. An order line with no discount still has to name an offer.
    /// </summary>
    public const int NoDiscount = 1;

    /// <summary>
    /// The <c>Category</c> of an offer that every customer can have.
    /// </summary>
    public const string NoDiscountCategory = "No Discount";

    /// <summary>
    /// The <c>Category</c> of an offer for store customers only.
    /// </summary>
    public const string ResellerCategory = "Reseller";

    /// <summary>
    /// The <c>Category</c> of an offer for individual customers only.
    /// </summary>
    public const string CustomerCategory = "Customer";
}
