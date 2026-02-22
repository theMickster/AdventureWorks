namespace AdventureWorks.Common.Filtering;

/// <summary>
/// Search model for filtering inventory transactions. A null property means no filter.
/// </summary>
public sealed record InventoryTransactionSearchModel
{
    /// <summary>
    /// The filter by product identifier.
    /// </summary>
    public int? ProductId { get; init; }

    /// <summary>
    /// The filter by transaction type code: <c>P</c>, <c>S</c> or <c>W</c>.
    /// </summary>
    public string? TransactionType { get; init; }

    /// <summary>
    /// The first transaction date to include.
    /// </summary>
    public DateOnly? StartDate { get; init; }

    /// <summary>
    /// The last transaction date to include, up to the end of that day.
    /// </summary>
    public DateOnly? EndDate { get; init; }
}
