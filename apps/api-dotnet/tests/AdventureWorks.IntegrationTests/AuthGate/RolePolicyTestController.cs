using AdventureWorks.Common.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdventureWorks.IntegrationTests.AuthGate;

/// <summary>
/// One endpoint per single-role policy, so tests can exercise the policies that <c>Program</c> registers.
/// </summary>
/// <remarks>
/// Added to the test host as an application part. It is never part of the deployed API.
/// </remarks>
[ApiController]
[Route(RoutePrefix)]
[ExcludeFromCodeCoverage]
public sealed class RolePolicyTestController : ControllerBase
{
    internal const string RoutePrefix = "test/role-policies";

    [HttpGet("hr")]
    [Authorize(Policy = AuthorizationConstants.HrPolicy)]
    public IActionResult Hr() => Ok();

    [HttpGet("sales")]
    [Authorize(Policy = AuthorizationConstants.SalesPolicy)]
    public IActionResult Sales() => Ok();

    [HttpGet("buyer")]
    [Authorize(Policy = AuthorizationConstants.BuyerPolicy)]
    public IActionResult Buyer() => Ok();

    [HttpGet("production")]
    [Authorize(Policy = AuthorizationConstants.ProductionPolicy)]
    public IActionResult Production() => Ok();

    [HttpGet("admin")]
    [Authorize(Policy = AuthorizationConstants.AdminPolicy)]
    public IActionResult Admin() => Ok();
}
