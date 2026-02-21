using AdventureWorks.Application.Features.Production.Queries;
using AdventureWorks.Models.Features.Production;
using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdventureWorks.API.Controllers.v1.Products;

/// <summary>
/// The controller that coordinates paging through a product's inventory transactions.
/// </summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[ApiExplorerSettings(GroupName = "Products")]
[Produces("application/json")]
[Route("api/v{version:apiVersion}/products", Name = "ReadProductTransactionsControllerV1")]
public sealed class ReadProductTransactionsController(IMediator mediator) : ControllerBase
{
    private readonly IMediator _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));

    /// <summary>
    /// Pages through a product's inventory transactions, newest first, back to the first record.
    /// </summary>
    /// <remarks>
    /// Pass the returned `nextCursor` as `cursor` to read the next page; it is null on the last page.
    /// Archived transactions follow the live ones. A product with no transactions returns an empty page.
    /// </remarks>
    /// <param name="id">the unique product identifier</param>
    /// <param name="cursor">the `nextCursor` of the previous page; omit for the first page</param>
    /// <param name="pageSize">transactions per page, 25 by default and 100 at most</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    [HttpGet("{id:int}/transactions", Name = "GetProductTransactions")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ProductTransactionPageModel))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTransactionsAsync(
        int id,
        [FromQuery] int? cursor,
        [FromQuery] int pageSize = ReadProductTransactionListQuery.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            return BadRequest("A valid product id must be specified.");
        }

        // The automatic model state filter is off, so an unparsable cursor would otherwise read as no cursor.
        if (!ModelState.IsValid || cursor <= 0)
        {
            return BadRequest("The cursor and page size must be whole numbers, and the cursor must be positive.");
        }

        var page = await _mediator.Send(
            new ReadProductTransactionListQuery { ProductId = id, Cursor = cursor, PageSize = pageSize },
            cancellationToken);

        return Ok(page);
    }
}
