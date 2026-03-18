using AdventureWorks.Application.Features.AddressManagement.Commands;
using AdventureWorks.Application.Features.AddressManagement.Queries;
using AdventureWorks.Common.Constants;
using AdventureWorks.Models.Features.AddressManagement;
using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdventureWorks.API.Controllers.v1.Address;

/// <summary>
/// The controller that coordinates updating Address information.
/// </summary>
/// <remarks>
/// Sales may update an address unless it belongs to an employee. Changing an employee's address takes
/// the HR or Admin role, as the employee address routes do.
/// </remarks>
[ApiController]
[Authorize(Policy = AuthorizationConstants.HrOrSalesPolicy)]
[ApiVersion("1.0")]
[ApiExplorerSettings(GroupName = "Address")]
[Produces("application/json")]
[Route("api/v{version:apiVersion}/addresses", Name = "UpdateAddressControllerV1")]
public sealed class UpdateAddressController : ControllerBase
{
    private readonly IAuthorizationService _authorizationService;
    private readonly ILogger<UpdateAddressController> _logger;
    private readonly IMediator _mediator;

    public UpdateAddressController(
        ILogger<UpdateAddressController> logger,
        IMediator mediator,
        IAuthorizationService authorizationService)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(mediator);
        ArgumentNullException.ThrowIfNull(authorizationService);
        _logger = logger;
        _mediator = mediator;
        _authorizationService = authorizationService;
    }

    /// <summary>
    /// Update an address record
    /// </summary>
    /// <param name="addressId"></param>
    /// <param name="inputModel"></param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns></returns>
    /// <response code="403">
    /// Forbidden - the Sales, HR or Admin role is required, and HR or Admin for an employee's address.
    /// </response>
    [HttpPut("{addressId:int}")]
    [Produces(typeof(AddressModel))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> PutAsync(
        int addressId,
        [FromBody] AddressUpdateModel? inputModel,
        CancellationToken cancellationToken = default)
    {
        if (inputModel == null)
        {
            return BadRequest("The address input model cannot be null.");
        }

        if (addressId < 0)
        {
            return BadRequest("The address id must be a positive integer.");
        }

        if (addressId != inputModel.Id)
        {
            return BadRequest("The address id parameter must match the id of the address update request payload.");
        }

        if (!await CanUpdateAddressAsync(addressId, cancellationToken))
        {
            return Forbid();
        }

        var cmd = new UpdateAddressCommand { Model = inputModel, ModifiedDate = DateTime.UtcNow };
        await _mediator.Send(cmd, cancellationToken);
        var model = await _mediator.Send(new ReadAddressQuery { Id = addressId }, cancellationToken);

        return Ok(model);
    }

    private async Task<bool> CanUpdateAddressAsync(int addressId, CancellationToken cancellationToken)
    {
        var hr = await _authorizationService.AuthorizeAsync(User, AuthorizationConstants.HrPolicy);

        return hr.Succeeded
            || !await _mediator.Send(
                new ReadAddressBelongsToEmployeeQuery { AddressId = addressId }, cancellationToken);
    }
}