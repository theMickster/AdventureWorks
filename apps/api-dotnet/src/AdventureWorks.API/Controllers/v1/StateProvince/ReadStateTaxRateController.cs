using AdventureWorks.Application.Features.Sales.Queries;
using AdventureWorks.Models.Features.Sales;
using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdventureWorks.API.Controllers.v1.StateProvince;

/// <summary>
/// The controller that coordinates retrieving the tax rates of a state.
/// </summary>
/// <remarks>
/// Separate from <see cref="ReadStateProvinceController"/> because that controller is
/// <c>[AllowAnonymous]</c>, which would override <c>[Authorize]</c> on an action inside it.
/// </remarks>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[ApiExplorerSettings(GroupName = "State Province")]
[Produces("application/json")]
[Route("api/v{version:apiVersion}/states", Name = "ReadStateTaxRateControllerV1")]
public sealed class ReadStateTaxRateController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// The controller that coordinates retrieving the tax rates of a state.
    /// </summary>
    public ReadStateTaxRateController(IMediator mediator)
    {
        ArgumentNullException.ThrowIfNull(mediator);
        _mediator = mediator;
    }

    /// <summary>
    /// List a state's tax rates, ordered by tax type.
    /// </summary>
    /// <remarks>
    /// `taxRate` is a percentage, so 8.8 means 8.8%. A state with no rates returns an empty list
    /// with `isTaxConfigured` false.
    /// </remarks>
    /// <param name="id">the state or province identifier</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <returns>The state's tax rates</returns>
    [HttpGet("{id:int}/tax-rates")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(StateTaxRatesModel))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTaxRatesAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            return BadRequest("A valid state province id must be specified.");
        }

        return Ok(await _mediator.Send(
            new ReadStateTaxRateListQuery { StateProvinceId = id }, cancellationToken));
    }
}
