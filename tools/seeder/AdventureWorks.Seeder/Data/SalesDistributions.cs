namespace AdventureWorks.Seeder.Data;

/// <summary>
/// The proportions of the sales orders in the AdventureWorks database, for seeded data to follow.
/// </summary>
/// <remarks>
/// Each query stops at 2014-06-30, so that orders added after the sample data do not change the shares.
/// Ranges include both ends.
/// The query behind each distribution is in the library's <c>README.md</c>.
/// </remarks>
public static class SalesDistributions
{
    /// <summary>
    /// Whether an order was placed online (<c>true</c>) or through a reseller (<c>false</c>).
    /// </summary>
    public static readonly Distribution<bool> OnlineOrderFlag = new(
        (true, 0.8790m),
        (false, 0.1210m));

    /// <summary>
    /// The number of lines on one online order.
    /// </summary>
    public static readonly Distribution<(int Min, int Max)> OnlineLinesPerOrder = new(
        ((1, 1), 0.3495m),
        ((2, 2), 0.2951m),
        ((3, 3), 0.2122m),
        ((4, 4), 0.1135m),
        ((5, 5), 0.0252m),
        ((6, 8), 0.0045m));

    /// <summary>
    /// The number of lines on one reseller order.
    /// </summary>
    public static readonly Distribution<(int Min, int Max)> ResellerLinesPerOrder = new(
        ((1, 1), 0.1545m),
        ((2, 3), 0.1419m),
        ((4, 6), 0.1264m),
        ((7, 10), 0.1017m),
        ((11, 20), 0.1463m),
        ((21, 30), 0.1329m),
        ((31, 40), 0.0896m),
        ((41, 50), 0.0686m),
        ((51, 60), 0.0315m),
        ((61, 72), 0.0066m));

    /// <summary>
    /// The number of online orders for one customer who has ordered online.
    /// </summary>
    public static readonly Distribution<(int Min, int Max)> OnlineOrdersPerCustomer = new(
        ((1, 1), 0.6286m),
        ((2, 2), 0.2951m),
        ((3, 3), 0.0631m),
        ((4, 4), 0.0081m),
        ((5, 7), 0.0032m),
        ((16, 28), 0.0019m));

    /// <summary>
    /// The number of reseller orders for one customer who has ordered through a reseller.
    /// </summary>
    public static readonly Distribution<(int Min, int Max)> ResellerOrdersPerCustomer = new(
        ((1, 3), 0.1370m),
        ((4, 4), 0.3717m),
        ((5, 7), 0.1118m),
        ((8, 8), 0.2346m),
        ((9, 11), 0.0441m),
        ((12, 12), 0.1008m));

    /// <summary>
    /// The <c>TerritoryID</c> of one online order.
    /// </summary>
    public static readonly Distribution<int> OnlineOrderTerritoryId = new(
        (1, 0.1467m), // Northwest
        (2, 0.0004m), // Northeast
        (3, 0.0003m), // Central
        (4, 0.1979m), // Southwest
        (5, 0.0006m), // Southeast
        (6, 0.1220m), // Canada
        (7, 0.0898m), // France
        (8, 0.0898m), // Germany
        (9, 0.2429m), // Australia
        (10, 0.1096m)); // United Kingdom

    /// <summary>
    /// The <c>TerritoryID</c> of one reseller order.
    /// </summary>
    public static readonly Distribution<int> ResellerOrderTerritoryId = new(
        (1, 0.1408m), // Northwest
        (2, 0.0899m), // Northeast
        (3, 0.0988m), // Central
        (4, 0.1973m), // Southwest
        (5, 0.1232m), // Southeast
        (6, 0.1818m), // Canada
        (7, 0.0494m), // France
        (8, 0.0365m), // Germany
        // Adjusted by hand from the measured share. See README.md.
        (9, 0.0329m), // Australia
        (10, 0.0494m)); // United Kingdom
}
