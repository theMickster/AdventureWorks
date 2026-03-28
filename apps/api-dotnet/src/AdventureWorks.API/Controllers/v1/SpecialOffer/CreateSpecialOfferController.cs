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
/// The controller that coordinates creating special offers.
/// </summary>
[ApiController]
[Authorize(Policy = AuthorizationConstants.SalesPolicy)]
[ApiVersion("1.0")]
[ApiExplorerSettings(GroupName = "Special Offer")]
[Produces("application/json")]
[Route("api/v{version:apiVersion}/special-offers", Name = "CreateSpecialOfferControllerV1")]
public sealed class CreateSpecialOfferController : ControllerBase
{
    private readonly ILogger<CreateSpecialOfferController> _logger;
    private readonly IMediator _mediator;

    /// <summary>
    /// The controller that coordinates creating special offers.
    /// </summary>
    public CreateSpecialOfferController(
        ILogger<CreateSpecialOfferController> logger,
        IMediator mediator)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(mediator);
        _logger = logger;
        _mediator = mediator;
    }

    /// <summary>
    /// Create a special offer
    /// </summary>
    /// <param name="inputModel">the offer to create</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <returns>the created offer</returns>
    /// <response code="201">Offer created</response>
    /// <response code="400">Missing or invalid offer</response>
    /// <response code="403">Forbidden - the Sales or Admin role is required.</response>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(SpecialOfferModel))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> PostAsync([FromBody] SpecialOfferCreateModel? inputModel, CancellationToken cancellationToken = default)
    {
        if (inputModel == null)
        {
            return BadRequest("The special offer input model cannot be null.");
        }

        _logger.LogInformation("Creating a special offer");

        var cmd = new CreateSpecialOfferCommand { Model = inputModel, ModifiedDate = DateTime.UtcNow, RowGuid = Guid.NewGuid(), UserName = HttpContext.User.Identity?.Name ?? "unknown" };

        var specialOfferId = await _mediator.Send(cmd, cancellationToken);
        var model = await _mediator.Send(new ReadSpecialOfferQuery { Id = specialOfferId }, cancellationToken);

        return CreatedAtRoute("GetSpecialOfferById", new { id = specialOfferId }, model);
    }
}
