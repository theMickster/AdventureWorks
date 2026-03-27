namespace AdventureWorks.Models.Features.Sales;

/// <summary>
/// The prices of a customer's order lines.
/// </summary>
public sealed class SalesOrderQuoteModel
{
    public int CustomerId { get; set; }

    /// <summary>
    /// The priced lines, in the order they were requested.
    /// </summary>
    public IReadOnlyList<SalesOrderQuoteLineModel> Lines { get; set; } = [];

    /// <summary>
    /// The sum of the line totals, before tax and freight.
    /// </summary>
    public decimal SubTotal { get; set; }
}
