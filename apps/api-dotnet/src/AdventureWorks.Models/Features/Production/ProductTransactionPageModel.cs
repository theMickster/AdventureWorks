namespace AdventureWorks.Models.Features.Production;

/// <summary>
/// One cursor page of a product's transactions, newest first.
/// </summary>
public sealed class ProductTransactionPageModel
{
    /// <summary>
    /// The transactions on this page.
    /// </summary>
    public IReadOnlyList<ProductTransactionModel> Items { get; set; } = [];

    /// <summary>
    /// The cursor to request the next page with, or null on the last page.
    /// </summary>
    public int? NextCursor { get; set; }
}
