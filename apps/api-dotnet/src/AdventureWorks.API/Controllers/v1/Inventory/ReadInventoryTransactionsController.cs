using AdventureWorks.Application.Features.Production.Queries;
using AdventureWorks.Common.Filtering;
using AdventureWorks.Models.Features.Production;
using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;

namespace AdventureWorks.API.Controllers.v1.Inventory;

/// <summary>
/// The controller that coordinates paging through the inventory ledger.
/// </summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[ApiExplorerSettings(GroupName = "Inventory")]
[Produces("application/json")]
[Route("api/v{version:apiVersion}/inventory", Name = "ReadInventoryTransactionsControllerV1")]
public sealed class ReadInventoryTransactionsController(IMediator mediator) : ControllerBase
{
    private readonly IMediator _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));

    /// <summary>
    /// Pages through the inventory transactions of all products, newest first, back to the first record.
    /// </summary>
    /// <remarks>
    /// Pass the returned `nextCursor` as `cursor`, with the same filters, to read the next page; it is null on
    /// the last page. Archived transactions follow the live ones. Filters that match nothing, including an
    /// unknown product, return an empty page.
    ///
    /// The ledger records activity; it is not a stock balance. A purchase order (`P`) row is written when a
    /// purchase order line is created or changed, not when goods arrive.
    /// </remarks>
    /// <param name="type">`P` purchase order, `S` sales order or `W` work order; omit for all</param>
    /// <param name="productId">only this product's transactions</param>
    /// <param name="startDate">first transaction date to include, as `yyyy-MM-dd`</param>
    /// <param name="endDate">last transaction date to include, up to the end of that day, as `yyyy-MM-dd`</param>
    /// <param name="cursor">the `nextCursor` of the previous page; omit for the first page</param>
    /// <param name="pageSize">transactions per page, 25 by default and 100 at most</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    [HttpGet("transactions", Name = "GetInventoryTransactions")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ProductTransactionPageModel))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetTransactionsAsync(
        [FromQuery] string? type,
        [FromQuery] int? productId,
        [FromQuery] string? startDate,
        [FromQuery] string? endDate,
        [FromQuery] int? cursor,
        [FromQuery] int pageSize = ReadProductTransactionListQuery.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        // The automatic model state filter is off, so an unparsable filter would otherwise read as no filter.
        if (!ModelState.IsValid
            || !TryParseDate(startDate, out var from)
            || !TryParseDate(endDate, out var through))
        {
            return BadRequest(
                "The productId, cursor and pageSize must be whole numbers, and dates must be in yyyy-MM-dd form.");
        }

        var page = await _mediator.Send(
            new ReadInventoryTransactionListQuery
            {
                SearchModel = new InventoryTransactionSearchModel
                {
                    ProductId = productId,
                    TransactionType = type,
                    StartDate = from,
                    EndDate = through
                },
                Cursor = cursor,
                PageSize = pageSize
            },
            cancellationToken);

        return Ok(page);
    }

    // DateOnly model binding accepts a value with a time part and silently drops the time, so dates are parsed here.
    private static bool TryParseDate(string? value, out DateOnly? date)
    {
        date = null;

        if (value is null)
        {
            return true;
        }

        if (!DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            return false;
        }

        date = parsed;
        return true;
    }
}
