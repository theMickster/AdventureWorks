namespace AdventureWorks.Common.Constants;

/// <summary>
/// Constants for currency rules.
/// </summary>
public static class CurrencyConstants
{
    /// <summary>
    /// The currency every stored exchange rate is quoted from, and the one all order amounts are stored in.
    /// </summary>
    public const string Usd = "USD";

    /// <summary>
    /// The largest amount a SQL Server <c>money</c> column holds.
    /// </summary>
    public const decimal MaxAmount = 922_337_203_685_477.5807m;
}
