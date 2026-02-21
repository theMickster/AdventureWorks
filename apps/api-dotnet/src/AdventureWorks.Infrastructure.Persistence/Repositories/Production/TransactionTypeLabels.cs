namespace AdventureWorks.Infrastructure.Persistence.Repositories.Production;

/// <summary>
/// Maps the transaction history <c>TransactionType</c> code to its human-readable label.
/// </summary>
internal static class TransactionTypeLabels
{
    /// <summary>
    /// Returns the human-readable label for a transaction type code.
    /// </summary>
    /// <param name="transactionType">S=Sales order, W=Work order, P=Purchase order, in either case.</param>
    /// <returns>The matching label, or "Unknown" for any unrecognised code.</returns>
    public static string GetLabel(string transactionType) => transactionType.ToUpperInvariant() switch
    {
        "S" => "Sales order",
        "W" => "Work order",
        "P" => "Purchase order",
        _ => "Unknown"
    };
}
