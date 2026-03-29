using AdventureWorks.Application.Features.Sales.Commands;
using AdventureWorks.Common.Constants;
using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdventureWorks.API.Controllers.v1.SpecialOffer;

/// <summary>
/// The controller that coordinates removing products from special offers.
/// </summary>
[ApiController]
[Authorize(Policy = AuthorizationConstants.SalesPolicy)]
[ApiVersion("1.0")]
[ApiExplorerSettings(GroupName = "Special Offer")]
[Produces("application/json")]
[Route("api/v{version:apiVersion}/special-offers/{specialOfferId:int}/products", Name = "DeleteSpecialOfferProductControllerV1")]
public sealed class DeleteSpecialOfferProductController : ControllerBase
{
    private readonly ILogger<DeleteSpecialOfferProductController> _logger;
    private readonly IMediator _mediator;

    /// <summary>
    /// The controller that coordinates removing products from special offers.
    /// </summary>
    public DeleteSpecialOfferProductController(
        ILogger<DeleteSpecialOfferProductController> logger,
        IMediator mediator)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(mediator);
        _logger = logger;
        _mediator = mediator;
    }

    /// <summary>
    /// Remove a product from a special offer
    /// </summary>
    /// <remarks>
    /// A pair that a sales order line uses cannot be removed. No product can be removed from offer 1, "No Discount".
    /// </remarks>
    /// <param name="specialOfferId">the special offer id</param>
    /// <param name="productId">the product to remove</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <returns>no content</returns>
    /// <response code="204">Product removed from the offer</response>
    /// <response code="400">Invalid offer id or product id</response>
    /// <response code="403">Forbidden - the Sales or Admin role is required.</response>
    /// <response code="404">The product is not assigned to the offer</response>
    /// <response code="409">The offer is "No Discount", or a sales order line uses the pair</response>
    [HttpDelete("{productId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteAsync(
        int specialOfferId,
        int productId,
        CancellationToken cancellationToken = default)
    {
        if (specialOfferId <= 0)
        {
            return BadRequest("The special offer id must be a positive integer.");
        }

        if (productId <= 0)
        {
            return BadRequest("The product id must be a positive integer.");
        }

        _logger.LogInformation(
            "Removing product {ProductId} from special offer {SpecialOfferId}", productId, specialOfferId);

        var cmd = new DeleteSpecialOfferProductCommand
        {
            SpecialOfferId = specialOfferId,
            ProductId = productId,
            ModifiedDate = DateTime.UtcNow,
            UserName = HttpContext.User.Identity?.Name ?? "unknown"
        };
        await _mediator.Send(cmd, cancellationToken);

        return NoContent();
    }
}
