using AdventureWorks.Application.Features.Sales.Queries;
using AdventureWorks.Models.Features.Sales;
using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdventureWorks.API.Controllers.v1.SalesOrders;

/// <summary>
/// The controller that coordinates pricing an order without saving it.
/// </summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[ApiExplorerSettings(GroupName = "SalesOrder")]
[Produces("application/json")]
[Route("api/v{version:apiVersion}/sales-orders", Name = "ReadSalesOrderQuoteControllerV1")]
public sealed class ReadSalesOrderQuoteController(IMediator mediator) : ControllerBase
{
    private readonly IMediator _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));

    /// <summary>
    /// Prices a list of products for a customer. Saves nothing.
    /// </summary>
    /// <remarks>
    /// POST is used because the lines are supplied in the request body.
    ///
    /// A store customer pays the dealer price, which is 60% of the list price, and an individual pays
    /// the list price. Each line gets one offer: the highest discount that applies today in UTC for its
    /// quantity. `Reseller` offers are for store customers, `Customer` offers for individuals, and
    /// "No Discount" for both. `unitPriceDiscount` is a fraction, so 0.02 means 2%. `subTotal` is
    /// before tax and freight. A request can have at most 100 lines.
    /// </remarks>
    /// <param name="request">the customer and the products and quantities to price</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <returns>The priced lines, in the order requested</returns>
    [HttpPost("quote", Name = "QuoteSalesOrder")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(SalesOrderQuoteModel))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> QuoteAsync(
        [FromBody] SalesOrderQuoteRequestModel? request,
        CancellationToken cancellationToken = default)
    {
        // The automatic model state filter is off, so an unreadable value would otherwise be read as zero.
        if (!ModelState.IsValid || request is null)
        {
            return BadRequest(
                "The request could not be read. Send a customer ID and lines of whole-number product IDs and quantities.");
        }

        return Ok(await _mediator.Send(new ReadSalesOrderQuoteQuery { Model = request }, cancellationToken));
    }
}
