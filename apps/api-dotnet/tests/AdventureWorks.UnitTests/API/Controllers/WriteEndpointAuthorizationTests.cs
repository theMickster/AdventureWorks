using AdventureWorks.API.Controllers.v1.Employee;
using AdventureWorks.API.Controllers.v1.Products;
using AdventureWorks.API.Controllers.v1.SalesOrders;
using AdventureWorks.API.Controllers.v1.SalesPersons;
using AdventureWorks.API.Controllers.v1.Stores;
using AdventureWorks.Common.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using System.Reflection;

namespace AdventureWorks.UnitTests.API.Controllers;

/// <summary>
/// Security Rule #1: all write endpoints (POST/PUT/PATCH/DELETE) require authentication.
/// Program.cs registers no fallback or global authorization policy, so a write action that is
/// not covered by [Authorize] is reachable anonymously.
/// Each one must also require a role policy, unless it is a listed POST action that only reads.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class WriteEndpointAuthorizationTests
{
    private static readonly string[] _readOnlyHttpMethods = ["GET", "HEAD", "OPTIONS"];

    private static readonly string[] _rolePolicies =
    [
        AuthorizationConstants.HrPolicy,
        AuthorizationConstants.SalesPolicy,
        AuthorizationConstants.BuyerPolicy,
        AuthorizationConstants.ProductionPolicy,
        AuthorizationConstants.AdminPolicy,
        AuthorizationConstants.HrOrSalesPolicy,
        AuthorizationConstants.SalesOrProductionPolicy,
    ];

    // POST actions that only read data, so any signed-in user may call them.
    private static readonly string[] _readOnlyPostActions =
    [
        $"{nameof(ReadEmployeeController)}.{nameof(ReadEmployeeController.SearchEmployeesAsync)}",
        $"{nameof(ReadSalesOrderController)}.{nameof(ReadSalesOrderController.GetAnalyticsAsync)}",
        $"{nameof(ReadSalesOrderQuoteController)}.{nameof(ReadSalesOrderQuoteController.QuoteAsync)}",
        $"{nameof(ReadSalesOrderController)}.{nameof(ReadSalesOrderController.SearchAsync)}",
        $"{nameof(ReadSalesPersonController)}.{nameof(ReadSalesPersonController.SearchSalesPersonsAsync)}",
        $"{nameof(ReadStoreController)}.{nameof(ReadStoreController.SearchStoresAsync)}",
        $"{nameof(SearchProductsController)}.{nameof(SearchProductsController.SearchProductsAsync)}",
    ];

    [Fact]
    public void Every_write_action_requires_a_role_policy_or_is_a_listed_read_only_post()
    {
        var writeActions = GetApiWriteActions();

        writeActions.Should().NotBeEmpty("because the scan must find the API's write endpoints, otherwise it would pass vacuously");

        FindViolations(writeActions).Should().BeEmpty(
            "because every POST/PUT/PATCH/DELETE action needs a role policy and no [AllowAnonymous], unless it only reads and is listed");
    }

    [Fact]
    public void Every_listed_read_only_action_is_a_post_with_authorize_and_no_policy()
    {
        var listed = GetApiWriteActions().Where(action => _readOnlyPostActions.Contains(GetName(action))).ToList();

        listed.Select(GetName).Should().BeEquivalentTo(
            _readOnlyPostActions, "because a stale entry would let a later action of that name skip the role check");
        listed.Should().OnlyContain(action => action.GetCustomAttributes<HttpPostAttribute>(true).Any());
        listed.SelectMany(GetAuthorizeAttributes).Should().OnlyContain(attribute => attribute.Policy == null);
    }

    [Fact]
    public void Scan_names_each_write_action_that_has_no_role_policy()
    {
        var violations = FindViolations(GetWriteActions([typeof(FakeController)]));

        violations.Should().Equal(
            "FakeController.AnonymousWithRolePolicy",
            "FakeController.DashboardOnly",
            "FakeController.PlainAuthorize");
    }

    private static List<MethodInfo> GetApiWriteActions() =>
        GetWriteActions(typeof(SearchProductsController).Assembly.GetTypes());

    private static List<MethodInfo> GetWriteActions(IEnumerable<Type> types) =>
        types
            .Where(type => type is { IsClass: true, IsAbstract: false } && typeof(ControllerBase).IsAssignableFrom(type))
            .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .Where(method => method.GetCustomAttributes<HttpMethodAttribute>(inherit: true)
                .SelectMany(attribute => attribute.HttpMethods)
                .Any(httpMethod => !_readOnlyHttpMethods.Contains(httpMethod, StringComparer.OrdinalIgnoreCase)))
            .ToList();

    private static List<string> FindViolations(IEnumerable<MethodInfo> writeActions) =>
        writeActions
            .Where(action => !IsAllowed(action))
            .Select(GetName)
            .Order()
            .ToList();

    private static bool IsAllowed(MethodInfo action)
    {
        var isAnonymous = action.GetCustomAttributes<AllowAnonymousAttribute>(inherit: true).Any()
                          || action.DeclaringType!.GetCustomAttributes<AllowAnonymousAttribute>(inherit: true).Any();

        var authorizeAttributes = GetAuthorizeAttributes(action);

        var requiresRole = authorizeAttributes.Any(attribute => _rolePolicies.Contains(attribute.Policy));
        var isReadOnlyPost = authorizeAttributes.Count > 0 && _readOnlyPostActions.Contains(GetName(action));

        return !isAnonymous && (requiresRole || isReadOnlyPost);
    }

    private static List<AuthorizeAttribute> GetAuthorizeAttributes(MethodInfo action) =>
    [
        .. action.DeclaringType!.GetCustomAttributes<AuthorizeAttribute>(inherit: true),
        .. action.GetCustomAttributes<AuthorizeAttribute>(inherit: true),
    ];

    private static string GetName(MethodInfo action) => $"{action.DeclaringType!.Name}.{action.Name}";

    private sealed class FakeController : ControllerBase
    {
        [HttpPost]
        [Authorize]
        public IActionResult PlainAuthorize() => Ok();

        [HttpPut]
        [Authorize(Policy = "DashboardAccess")]
        public IActionResult DashboardOnly() => Ok();

        [HttpDelete]
        [AllowAnonymous]
        [Authorize(Policy = AuthorizationConstants.HrPolicy)]
        public IActionResult AnonymousWithRolePolicy() => Ok();

        [HttpPatch]
        [Authorize(Policy = AuthorizationConstants.HrPolicy)]
        public IActionResult RolePolicy() => Ok();
    }
}
