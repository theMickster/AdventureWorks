using AdventureWorks.Application.Features.Production.Queries;
using AdventureWorks.Models.Features.Production;
using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdventureWorks.API.Controllers.v1.Products;

/// <summary>
/// The controller that coordinates listing the assemblies that use a product.
/// </summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[ApiExplorerSettings(GroupName = "Products")]
[Produces("application/json")]
[Route("api/v{version:apiVersion}/products", Name = "ReadProductWhereUsedControllerV1")]
public sealed class ReadProductWhereUsedController(IMediator mediator) : ControllerBase
{
    private readonly IMediator _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));

    /// <summary>
    /// Lists every assembly that uses a product, directly or through another assembly.
    /// </summary>
    /// <remarks>
    /// There is one row per path, so an assembly that uses the product through two subassemblies appears twice.
    /// A product that nothing uses returns an empty list.
    /// </remarks>
    /// <param name="id">the unique product identifier</param>
    /// <param name="asOf">the date the bill of materials must be effective on; defaults to today (UTC)</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    [HttpGet("{id:int}/where-used", Name = "GetProductWhereUsed")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(List<ProductWhereUsedModel>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GetWhereUsedAsync(
        int id,
        [FromQuery] DateTime? asOf,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            return BadRequest("A valid product id must be specified.");
        }

        var models = await _mediator.Send(
            new ReadProductWhereUsedListQuery { ProductId = id, AsOf = asOf },
            cancellationToken);

        return Ok(models);
    }
}
