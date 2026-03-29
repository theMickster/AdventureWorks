namespace AdventureWorks.Models.Features.Sales;

/// <summary>
/// The products to assign to a special offer.
/// </summary>
public sealed class SpecialOfferProductCreateModel
{
    /// <summary>
    /// An ID listed twice counts once, and a product that is already assigned stays as it is.
    /// </summary>
    public List<int> ProductIds { get; set; } = [];
}
