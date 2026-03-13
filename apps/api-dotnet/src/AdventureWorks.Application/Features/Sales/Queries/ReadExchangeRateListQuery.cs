using AdventureWorks.Common.Filtering;
using AdventureWorks.Models.Features.Sales;
using MediatR;

namespace AdventureWorks.Application.Features.Sales.Queries;

/// <summary>
/// Query for one page of a currency pair's rate history.
/// </summary>
public sealed class ReadExchangeRateListQuery : IRequest<ExchangeRateSearchResultModel>
{
    /// <summary>
    /// The pair, date range and page.
    /// </summary>
    public required ExchangeRateParameter Parameters { get; set; }
}
