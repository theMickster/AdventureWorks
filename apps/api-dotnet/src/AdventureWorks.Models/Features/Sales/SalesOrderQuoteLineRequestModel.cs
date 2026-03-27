namespace AdventureWorks.Models.Features.Sales;

/// <summary>
/// One product and the quantity to price.
/// </summary>
public sealed class SalesOrderQuoteLineRequestModel
{
    public int ProductId { get; set; }

    public int Quantity { get; set; }
}
