namespace AdventureWorks.Common.Constants;

/// <summary>
/// The <c>Sales.SalesTaxRate.TaxType</c> codes, as the column description defines them.
/// </summary>
public static class SalesTaxTypeConstants
{
    /// <summary>
    /// Tax applied to retail transactions.
    /// </summary>
    public const byte Retail = 1;

    /// <summary>
    /// Tax applied to wholesale transactions.
    /// </summary>
    public const byte Wholesale = 2;

    /// <summary>
    /// Tax applied to all sales, retail and wholesale.
    /// </summary>
    public const byte AllSales = 3;

    /// <summary>
    /// Returns the label for a tax type code.
    /// </summary>
    /// <param name="taxType">the tax type code</param>
    /// <returns>the label, or "Unknown" for any other code</returns>
    public static string GetLabel(byte taxType) => taxType switch
    {
        Retail => "Retail",
        Wholesale => "Wholesale",
        AllSales => "All sales",
        _ => "Unknown"
    };
}
