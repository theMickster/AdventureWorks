using AdventureWorks.Application.Features.Production.Queries;
using AdventureWorks.Models.Features.Production;
using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdventureWorks.API.Controllers.v1.Manufacturing;

/// <summary>
/// Controller for the work center workload report.
/// </summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[ApiExplorerSettings(GroupName = "ManufacturingWorkCenterWorkload")]
[Produces("application/json")]
[Route("api/v{version:apiVersion}/manufacturing", Name = "ReadWorkCenterWorkloadControllerV1")]
public sealed class ReadWorkCenterWorkloadController(IMediator mediator) : ControllerBase
{
    private readonly IMediator _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));

    /// <summary>
    /// Retrieves resource hours totaled by work center, most hours first.
    /// </summary>
    /// <remarks>
    /// Both dates are optional and inclusive, and apply to each operation's actual start date.
    /// A range without operations returns an empty list.
    /// </remarks>
    /// <param name="startDate">earliest actual start date to include</param>
    /// <param name="endDate">latest actual start date to include</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <returns>200 with one row per work center.</returns>
    [HttpGet("work-centers/workload", Name = "GetWorkCenterWorkload")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(List<WorkCenterWorkloadModel>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetWorkloadAsync(
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate,
        CancellationToken cancellationToken)
    {
        var models = await _mediator.Send(
            new ReadWorkCenterWorkloadQuery { StartDate = startDate, EndDate = endDate },
            cancellationToken);

        return Ok(models);
    }
}
