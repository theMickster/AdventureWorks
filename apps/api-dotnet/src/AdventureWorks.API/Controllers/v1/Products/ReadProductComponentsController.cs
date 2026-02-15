using AdventureWorks.Application.Features.Production.Queries;
using AdventureWorks.Models.Features.Production;
using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdventureWorks.API.Controllers.v1.Products;

/// <summary>
/// The controller that coordinates listing the components of an assembly.
/// </summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[ApiExplorerSettings(GroupName = "Products")]
[Produces("application/json")]
[Route("api/v{version:apiVersion}/products", Name = "ReadProductComponentsControllerV1")]
public sealed class ReadProductComponentsController(IMediator mediator) : ControllerBase
{
    private readonly IMediator _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));

    /// <summary>
    /// Lists every component of an assembly by level.
    /// </summary>
    /// <remarks>
    /// There is one row per path, so a component used in two subassemblies appears twice.
    /// A product that is not an assembly returns an empty list.
    /// </remarks>
    /// <param name="id">the unique product identifier</param>
    /// <param name="asOf">the date the bill of materials must be effective on; defaults to today (UTC)</param>
    /// <param name="depth">the deepest level to return, from 1 to 25</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    [HttpGet("{id:int}/components", Name = "GetProductComponents")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(List<ProductComponentModel>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GetComponentsAsync(
        int id,
        [FromQuery] DateTime? asOf,
        [FromQuery] int depth = ReadProductComponentListQuery.MaxDepth,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            return BadRequest("A valid product id must be specified.");
        }

        var models = await _mediator.Send(
            new ReadProductComponentListQuery { ProductId = id, AsOf = asOf, Depth = depth },
            cancellationToken);

        return Ok(models);
    }
}
