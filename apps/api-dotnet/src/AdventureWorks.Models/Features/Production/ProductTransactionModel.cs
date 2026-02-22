namespace AdventureWorks.Models.Features.Production;

/// <summary>
/// One inventory transaction (<c>GET /api/v1/products/{id}/transactions</c> and
/// <c>GET /api/v1/inventory/transactions</c>).
/// </summary>
public sealed class ProductTransactionModel
{
    /// <summary>
    /// The transaction's primary key, also the paging cursor.
    /// </summary>
    public int TransactionId { get; set; }

    /// <summary>
    /// The product the transaction moved.
    /// </summary>
    public int ProductId { get; set; }

    /// <summary>
    /// When the transaction happened.
    /// </summary>
    public DateTime TransactionDate { get; set; }

    /// <summary>
    /// The transaction type code: <c>S</c>, <c>W</c> or <c>P</c>.
    /// </summary>
    public string TransactionType { get; set; } = string.Empty;

    /// <summary>
    /// The transaction type in words.
    /// </summary>
    public string TransactionTypeLabel { get; set; } = string.Empty;

    /// <summary>
    /// The quantity of product in the transaction.
    /// </summary>
    public int Quantity { get; set; }

    /// <summary>
    /// The product's cost on the transaction.
    /// </summary>
    public decimal ActualCost { get; set; }

    /// <summary>
    /// The sales order, work order or purchase order that caused the transaction.
    /// </summary>
    public int SourceOrderId { get; set; }

    /// <summary>
    /// The line of the source order; 0 for work orders, which have no lines.
    /// </summary>
    public int SourceLineId { get; set; }
}
