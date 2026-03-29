using AdventureWorks.Application.Features.Sales.Commands;
using AdventureWorks.Common.Constants;
using AdventureWorks.Models.Features.Sales;
using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdventureWorks.API.Controllers.v1.SpecialOffer;

/// <summary>
/// The controller that coordinates assigning products to special offers.
/// </summary>
[ApiController]
[Authorize(Policy = AuthorizationConstants.SalesPolicy)]
[ApiVersion("1.0")]
[ApiExplorerSettings(GroupName = "Special Offer")]
[Produces("application/json")]
[Route("api/v{version:apiVersion}/special-offers/{specialOfferId:int}/products", Name = "CreateSpecialOfferProductControllerV1")]
public sealed class CreateSpecialOfferProductController : ControllerBase
{
    private readonly ILogger<CreateSpecialOfferProductController> _logger;
    private readonly IMediator _mediator;

    /// <summary>
    /// The controller that coordinates assigning products to special offers.
    /// </summary>
    public CreateSpecialOfferProductController(
        ILogger<CreateSpecialOfferProductController> logger,
        IMediator mediator)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(mediator);
        _logger = logger;
        _mediator = mediator;
    }

    /// <summary>
    /// Assign products to a special offer
    /// </summary>
    /// <remarks>
    /// A product that is already assigned changes nothing. Either every new product is assigned or none is.
    /// </remarks>
    /// <param name="specialOfferId">the special offer id</param>
    /// <param name="inputModel">the products to assign</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <returns>no content</returns>
    /// <response code="204">Every product is assigned to the offer</response>
    /// <response code="400">Invalid offer id, a missing or oversized list, or a product that does not exist</response>
    /// <response code="403">Forbidden - the Sales or Admin role is required.</response>
    /// <response code="404">Offer not found</response>
    /// <response code="409">Another request assigned one of the products at the same time</response>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> PostAsync(
        int specialOfferId,
        [FromBody] SpecialOfferProductCreateModel? inputModel,
        CancellationToken cancellationToken = default)
    {
        if (specialOfferId <= 0)
        {
            return BadRequest("The special offer id must be a positive integer.");
        }

        if (inputModel == null)
        {
            return BadRequest("The special offer product input model cannot be null.");
        }

        _logger.LogInformation("Assigning products to special offer {SpecialOfferId}", specialOfferId);

        var cmd = new CreateSpecialOfferProductCommand
        {
            SpecialOfferId = specialOfferId,
            Model = inputModel,
            ModifiedDate = DateTime.UtcNow,
            UserName = HttpContext.User.Identity?.Name ?? "unknown"
        };
        await _mediator.Send(cmd, cancellationToken);

        return NoContent();
    }
}
