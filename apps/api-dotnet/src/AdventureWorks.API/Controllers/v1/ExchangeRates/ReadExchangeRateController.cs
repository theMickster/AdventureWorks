using AdventureWorks.API.libs.InternalHelpers;
using AdventureWorks.Application.Features.Sales.Queries;
using AdventureWorks.Common.Filtering;
using AdventureWorks.Models.Features.Sales;
using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdventureWorks.API.Controllers.v1.ExchangeRates;

/// <summary>
/// The controller that coordinates retrieving and applying exchange rates.
/// </summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[ApiExplorerSettings(GroupName = "ExchangeRate")]
[Produces("application/json")]
[Route("api/v{version:apiVersion}/exchange-rates", Name = "ReadExchangeRateControllerV1")]
public sealed class ReadExchangeRateController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// The controller that coordinates retrieving and applying exchange rates.
    /// </summary>
    public ReadExchangeRateController(IMediator mediator)
    {
        ArgumentNullException.ThrowIfNull(mediator);
        _mediator = mediator;
    }

    /// <summary>
    /// Read the rate history of a currency pair, newest rate date first.
    /// </summary>
    /// <remarks>
    /// Rates are stored from USD only and are not inverted here, so a pair with another source
    /// currency returns an empty page.
    /// </remarks>
    /// <param name="from">the currency code the rates convert from</param>
    /// <param name="to">the currency code the rates convert to</param>
    /// <param name="startDate">first rate date to include, as `yyyy-MM-dd`</param>
    /// <param name="endDate">last rate date to include, as `yyyy-MM-dd`</param>
    /// <param name="pageNumber">page number, 1-based</param>
    /// <param name="pageSize">rates per page, 25 by default and 50 at most</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <returns>A page of rates; empty when none match</returns>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ExchangeRateSearchResultModel))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetHistoryAsync(
        [FromQuery] string? from,
        [FromQuery] string? to,
        [FromQuery] string? startDate,
        [FromQuery] string? endDate,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = ExchangeRateParameter.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        // The automatic model state filter is off, so an unparsable value would otherwise be ignored.
        if (!ModelState.IsValid
            || !QueryDateParser.TryParse(startDate, out var start)
            || !QueryDateParser.TryParse(endDate, out var end))
        {
            return BadRequest("A filter or paging value could not be read. Dates must be in yyyy-MM-dd form.");
        }

        var parameters = new ExchangeRateParameter
        {
            From = NormalizeCode(from),
            To = NormalizeCode(to),
            StartDate = start,
            EndDate = end,
            PageNumber = pageNumber,
            PageSize = pageSize
        };

        var page = await _mediator.Send(
            new ReadExchangeRateListQuery { Parameters = parameters }, cancellationToken);

        return Ok(page);
    }

    /// <summary>
    /// Convert an amount between USD and another currency at a historical rate.
    /// </summary>
    /// <remarks>
    /// Uses the end-of-day rate of the latest rate date on or before `date`, so a date after the
    /// last stored rate uses that rate. Converting to USD divides by the rate. The same currency on
    /// both sides converts at 1, with a null `rateId` and the requested date as `rateDate`.
    /// </remarks>
    /// <param name="amount">the amount to convert, 0 or more, with a decimal point and no separators</param>
    /// <param name="from">the currency code of the amount</param>
    /// <param name="to">the currency code to convert to</param>
    /// <param name="date">the date to convert at, as `yyyy-MM-dd`; today in UTC when omitted</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <returns>The converted amount and the rate that was used</returns>
    [HttpGet("convert")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(CurrencyConversionModel))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetConversionAsync(
        [FromQuery] decimal? amount,
        [FromQuery] string? from,
        [FromQuery] string? to,
        [FromQuery] string? date,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid || !QueryDateParser.TryParse(date, out var rateDate))
        {
            return BadRequest("A value could not be read. The date must be in yyyy-MM-dd form.");
        }

        var query = new ConvertCurrencyQuery
        {
            Amount = amount,
            From = NormalizeCode(from),
            To = NormalizeCode(to),
            Date = rateDate
        };

        return Ok(await _mediator.Send(query, cancellationToken));
    }

    private static string? NormalizeCode(string? code) => code?.Trim().ToUpperInvariant();
}
