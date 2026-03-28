using AdventureWorks.Application.Features.Sales.Commands;
using AdventureWorks.Application.Features.Sales.Queries;
using AdventureWorks.Common.Constants;
using AdventureWorks.Models.Features.Sales;
using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdventureWorks.API.Controllers.v1.SpecialOffer;

/// <summary>
/// The controller that coordinates updating special offers.
/// </summary>
[ApiController]
[Authorize(Policy = AuthorizationConstants.SalesPolicy)]
[ApiVersion("1.0")]
[ApiExplorerSettings(GroupName = "Special Offer")]
[Produces("application/json")]
[Route("api/v{version:apiVersion}/special-offers", Name = "UpdateSpecialOfferControllerV1")]
public sealed class UpdateSpecialOfferController : ControllerBase
{
    private readonly ILogger<UpdateSpecialOfferController> _logger;
    private readonly IMediator _mediator;

    /// <summary>
    /// The controller that coordinates updating special offers.
    /// </summary>
    public UpdateSpecialOfferController(
        ILogger<UpdateSpecialOfferController> logger,
        IMediator mediator)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(mediator);
        _logger = logger;
        _mediator = mediator;
    }

    /// <summary>
    /// Replace a special offer
    /// </summary>
    /// <remarks>
    /// Existing order lines keep the discount they were saved with. Offer 1, "No Discount", cannot be changed.
    /// </remarks>
    /// <param name="id">the special offer id</param>
    /// <param name="inputModel">the new values of the offer</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <returns>the updated offer</returns>
    /// <response code="200">Offer updated</response>
    /// <response code="400">Missing or invalid offer, or an id that does not match the body</response>
    /// <response code="403">Forbidden - the Sales or Admin role is required.</response>
    /// <response code="404">Offer not found</response>
    /// <response code="409">The offer is "No Discount"</response>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(SpecialOfferModel))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> PutAsync(int id, [FromBody] SpecialOfferUpdateModel? inputModel, CancellationToken cancellationToken = default)
    {
        if (inputModel == null)
        {
            return BadRequest("The special offer input model cannot be null.");
        }

        if (id <= 0)
        {
            return BadRequest("The special offer id must be a positive integer.");
        }

        if (id != inputModel.Id)
        {
            return BadRequest("The special offer id parameter must match the id of the special offer update request payload.");
        }

        _logger.LogInformation("Updating special offer {SpecialOfferId}", id);

        var cmd = new UpdateSpecialOfferCommand { Model = inputModel, ModifiedDate = DateTime.UtcNow, UserName = HttpContext.User.Identity?.Name ?? "unknown" };
        await _mediator.Send(cmd, cancellationToken);
        var model = await _mediator.Send(new ReadSpecialOfferQuery { Id = id }, cancellationToken);

        return Ok(model);
    }
}
