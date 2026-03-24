namespace AdventureWorks.Models.Features.Production;

/// <summary>
/// A product model's description in one language (<c>GET /api/v1/product-models/{id}/descriptions</c>).
/// </summary>
public sealed class ProductModelDescriptionModel
{
    /// <summary>
    /// The culture the description is written in, such as <c>fr</c> or <c>zh-cht</c>.
    /// </summary>
    public string Culture { get; set; } = string.Empty;

    /// <summary>
    /// The description text.
    /// </summary>
    public string Description { get; set; } = string.Empty;
}
