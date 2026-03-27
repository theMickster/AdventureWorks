namespace AdventureWorks.Models.Features.Sales;

/// <summary>
/// A request to price a customer's order lines without saving an order. It carries no prices,
/// because the API decides them.
/// </summary>
public sealed class SalesOrderQuoteRequestModel
{
    public int CustomerId { get; set; }

    public List<SalesOrderQuoteLineRequestModel> Lines { get; set; } = [];
}
