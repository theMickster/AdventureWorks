using AdventureWorks.Application.Features.Production.Queries;
using AdventureWorks.Models.Features.Production;
using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdventureWorks.API.Controllers.v1.ProductModels;

/// <summary>
/// The controller that coordinates listing a product model's descriptions.
/// </summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[ApiExplorerSettings(GroupName = "Production")]
[Produces("application/json")]
[Route("api/v{version:apiVersion}/product-models", Name = "ReadProductModelDescriptionsControllerV1")]
public sealed class ReadProductModelDescriptionsController(IMediator mediator) : ControllerBase
{
    private readonly IMediator _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));

    /// <summary>
    /// Lists a product model's descriptions, ordered by culture.
    /// </summary>
    /// <remarks>
    /// A culture with no text returns an empty list. Nothing falls back to English.
    /// </remarks>
    /// <param name="id">the unique product model identifier</param>
    /// <param name="culture">a culture such as `fr` or `zh-cht`, in any case; every culture when omitted</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    [HttpGet("{id:int}/descriptions", Name = "GetProductModelDescriptions")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(List<ProductModelDescriptionModel>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDescriptionsAsync(
        int id,
        [FromQuery] string? culture,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            return BadRequest("A valid product model id must be specified.");
        }

        var query = new ReadProductModelDescriptionListQuery
        {
            ProductModelId = id,
            Culture = culture?.Trim().ToLowerInvariant()
        };

        return Ok(await _mediator.Send(query, cancellationToken));
    }
}
