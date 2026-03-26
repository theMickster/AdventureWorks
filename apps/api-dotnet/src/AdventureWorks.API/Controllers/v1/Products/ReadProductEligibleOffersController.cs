using AdventureWorks.API.libs.InternalHelpers;
using AdventureWorks.Application.Features.Sales.Queries;
using AdventureWorks.Models.Features.Sales;
using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdventureWorks.API.Controllers.v1.Products;

/// <summary>
/// The controller that coordinates listing the special offers a product qualifies for.
/// </summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[ApiExplorerSettings(GroupName = "Products")]
[Produces("application/json")]
[Route("api/v{version:apiVersion}/products", Name = "ReadProductEligibleOffersControllerV1")]
public sealed class ReadProductEligibleOffersController(IMediator mediator) : ControllerBase
{
    private readonly IMediator _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));

    /// <summary>
    /// Lists the special offers that apply to a product, highest discount first.
    /// </summary>
    /// <remarks>
    /// An offer applies when the product is assigned to it, `asOf` is within its start and end
    /// dates, and `quantity` is within its minimum and maximum. Offers of every category are
    /// returned. `discountPct` is a fraction, so 0.02 means 2%. A product with no matching offer
    /// returns an empty list.
    /// </remarks>
    /// <param name="id">the unique product identifier</param>
    /// <param name="asOf">the date the offers must be valid on, as `yyyy-MM-dd`; today in UTC when omitted</param>
    /// <param name="quantity">the quantity being ordered, 1 or more</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <returns>The offers that apply</returns>
    [HttpGet("{id:int}/eligible-offers", Name = "GetProductEligibleOffers")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(List<EligibleOfferModel>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetEligibleOffersAsync(
        int id,
        [FromQuery] string? asOf,
        [FromQuery] int quantity = ReadEligibleOfferListQuery.DefaultQuantity,
        CancellationToken cancellationToken = default)
    {
        // The automatic model state filter is off, so an unparsable quantity would otherwise be ignored.
        if (!ModelState.IsValid || !QueryDateParser.TryParse(asOf, out var date))
        {
            return BadRequest(
                "A value could not be read. The asOf date must be in yyyy-MM-dd form and the quantity must be a whole number.");
        }

        var models = await _mediator.Send(
            new ReadEligibleOfferListQuery { ProductId = id, AsOf = date, Quantity = quantity },
            cancellationToken);

        return Ok(models);
    }
}
