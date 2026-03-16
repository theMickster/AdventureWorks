namespace AdventureWorks.Common.Constants;

/// <summary>
/// Names of the Entra app roles and of the authorization policies that require them.
/// </summary>
/// <remarks>
/// Each role value must match the <c>value</c> of an app role on the API's Entra app registration,
/// because that string arrives in the token's <c>roles</c> claim.
/// </remarks>
public static class AuthorizationConstants
{
    /// <summary>
    /// App role for human resources users.
    /// </summary>
    public const string HrRole = "HR";

    /// <summary>
    /// App role for sales users.
    /// </summary>
    public const string SalesRole = "Sales";

    /// <summary>
    /// App role for purchasing users.
    /// </summary>
    public const string BuyerRole = "Buyer";

    /// <summary>
    /// App role for production users.
    /// </summary>
    public const string ProductionRole = "Production";

    /// <summary>
    /// App role that passes every role policy.
    /// </summary>
    public const string AdminRole = "Admin";

    /// <summary>
    /// Policy that requires <see cref="HrRole"/> or <see cref="AdminRole"/>.
    /// </summary>
    public const string HrPolicy = "RequireHrRole";

    /// <summary>
    /// Policy that requires <see cref="SalesRole"/> or <see cref="AdminRole"/>.
    /// </summary>
    public const string SalesPolicy = "RequireSalesRole";

    /// <summary>
    /// Policy that requires <see cref="BuyerRole"/> or <see cref="AdminRole"/>.
    /// </summary>
    public const string BuyerPolicy = "RequireBuyerRole";

    /// <summary>
    /// Policy that requires <see cref="ProductionRole"/> or <see cref="AdminRole"/>.
    /// </summary>
    public const string ProductionPolicy = "RequireProductionRole";

    /// <summary>
    /// Policy that requires <see cref="AdminRole"/>.
    /// </summary>
    public const string AdminPolicy = "RequireAdminRole";

    /// <summary>
    /// Policy that requires <see cref="HrRole"/>, <see cref="SalesRole"/> or <see cref="AdminRole"/>.
    /// </summary>
    public const string HrOrSalesPolicy = "RequireHrOrSalesRole";

    /// <summary>
    /// Policy that requires <see cref="SalesRole"/>, <see cref="ProductionRole"/> or <see cref="AdminRole"/>.
    /// </summary>
    public const string SalesOrProductionPolicy = "RequireSalesOrProductionRole";
}
