using AdventureWorks.API.libs.InternalHelpers;
using AdventureWorks.Application.Features.Purchasing.Queries;
using AdventureWorks.Common.Filtering;
using AdventureWorks.Models.Features.Purchasing;
using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdventureWorks.API.Controllers.v1.PurchaseOrders;

/// <summary>
/// The controller that coordinates retrieving purchase order information.
/// Authenticated users may read purchase order detail — no additional role restriction per project auth policy.
/// </summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[ApiExplorerSettings(GroupName = "PurchaseOrder")]
[Produces("application/json")]
[Route("api/v{version:apiVersion}/purchase-orders", Name = "ReadPurchaseOrderControllerV1")]
public sealed class ReadPurchaseOrderController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// The controller that coordinates retrieving purchase order information.
    /// </summary>
    public ReadPurchaseOrderController(IMediator mediator)
    {
        ArgumentNullException.ThrowIfNull(mediator);
        _mediator = mediator;
    }

    /// <summary>
    /// Search purchase orders across vendors, newest order date first.
    /// </summary>
    /// <remarks>
    /// ## Filtering
    /// All filters are optional and combine with AND.
    /// - `vendorId`: only this vendor's orders; an unknown vendor returns an empty page
    /// - `status`: 1=Pending, 2=Approved, 3=Rejected, 4=Complete
    /// - `startDate` and `endDate`: order date range as `yyyy-MM-dd`, both days inclusive
    /// - `receiptStatus`: `none` (no line received anything), `complete` (every line received at least
    ///   its ordered quantity) or `partial` (everything else)
    ///
    /// A short line does not mean the order is still open: most short lines are on orders with status 4 (Complete).
    ///
    /// ## Pagination
    /// - `pageNumber`: Page number (1-based). Defaults to 1.
    /// - `pageSize`: Number of records per page (max 50). Defaults to 25.
    /// </remarks>
    /// <param name="vendorId">only this vendor's orders</param>
    /// <param name="status">purchase order status, 1 to 4</param>
    /// <param name="startDate">first order date to include, as `yyyy-MM-dd`</param>
    /// <param name="endDate">last order date to include, up to the end of that day, as `yyyy-MM-dd`</param>
    /// <param name="receiptStatus">`none`, `partial` or `complete`</param>
    /// <param name="pageNumber">page number, 1-based</param>
    /// <param name="pageSize">orders per page, 25 by default and 50 at most</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Paginated purchase orders; empty when none match</returns>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(PurchaseOrderReceiptSearchResultModel))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetPurchaseOrdersAsync(
        [FromQuery] int? vendorId,
        [FromQuery] byte? status,
        [FromQuery] string? startDate,
        [FromQuery] string? endDate,
        [FromQuery] string? receiptStatus,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = PurchaseOrderParameter.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        // The automatic model state filter is off, so an unparsable filter would otherwise read as no filter.
        if (!ModelState.IsValid
            || !QueryDateParser.TryParse(startDate, out var from)
            || !QueryDateParser.TryParse(endDate, out var through))
        {
            return BadRequest("A filter or paging value could not be read. Dates must be in yyyy-MM-dd form.");
        }

        var parameters = new PurchaseOrderParameter
        {
            VendorId = vendorId,
            Status = status,
            StartDate = from,
            EndDate = through,
            ReceiptStatus = receiptStatus,
            PageNumber = pageNumber,
            PageSize = pageSize
        };

        var searchResult = await _mediator.Send(
            new ReadPurchaseOrderListQuery { Parameters = parameters }, cancellationToken);

        return Ok(searchResult);
    }

    /// <summary>
    /// Retrieve a single purchase order's full detail, including line items.
    /// </summary>
    /// <param name="purchaseOrderId">the purchase order primary key</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>The purchase order detail</returns>
    [HttpGet("{purchaseOrderId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(PurchaseOrderDetailModel))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPurchaseOrderDetailAsync(
        [FromRoute] int purchaseOrderId,
        CancellationToken cancellationToken = default)
    {
        if (purchaseOrderId <= 0)
        {
            return BadRequest();
        }

        // A missing purchase order throws KeyNotFoundException, which ExceptionHandlerMiddleware
        // translates to a structured 404 body — deliberately left to bubble up rather than checked here.
        var result = await _mediator.Send(new ReadPurchaseOrderDetailQuery { PurchaseOrderId = purchaseOrderId }, cancellationToken);

        return Ok(result);
    }
}
