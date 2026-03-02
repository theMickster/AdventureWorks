namespace AdventureWorks.Common.Constants;

/// <summary>
/// The values accepted by the purchase order search <c>receiptStatus</c> filter.
/// </summary>
public static class PurchaseOrderReceiptStatusConstants
{
    /// <summary>
    /// No line has received anything, including an order with no lines.
    /// </summary>
    public const string None = "none";

    /// <summary>
    /// Something was received and at least one line is short.
    /// </summary>
    public const string Partial = "partial";

    /// <summary>
    /// Every line has received at least its ordered quantity.
    /// </summary>
    public const string Complete = "complete";
}
