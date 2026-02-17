using AdventureWorks.Application.Features.Purchasing.Queries;
using AdventureWorks.Models.Features.Purchasing;
using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdventureWorks.API.Controllers.v1.Products;

/// <summary>
/// The controller that coordinates listing the vendors that supply a product.
/// </summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[ApiExplorerSettings(GroupName = "Products")]
[Produces("application/json")]
[Route("api/v{version:apiVersion}/products", Name = "ReadProductVendorsControllerV1")]
public sealed class ReadProductVendorsController(IMediator mediator) : ControllerBase
{
    private readonly IMediator _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));

    /// <summary>
    /// Lists every vendor that supplies a product, with price, lead time and order limits.
    /// </summary>
    /// <remarks>
    /// Preferred vendors come first, then the lowest standard price, the shortest average lead time
    /// and the lowest vendor id. Inactive vendors are included and flagged. A product with no vendor
    /// returns an empty list.
    /// </remarks>
    /// <param name="id">the unique product identifier</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    [HttpGet("{id:int}/vendors", Name = "GetProductVendors")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(List<ProductVendorModel>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetVendorsAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            return BadRequest("A valid product id must be specified.");
        }

        var models = await _mediator.Send(new ReadProductVendorListQuery { ProductId = id }, cancellationToken);

        return Ok(models);
    }
}
