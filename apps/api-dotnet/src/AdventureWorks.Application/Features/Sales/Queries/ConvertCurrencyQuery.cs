using AdventureWorks.Models.Features.Sales;
using MediatR;

namespace AdventureWorks.Application.Features.Sales.Queries;

/// <summary>
/// Query to convert an amount at a historical rate.
/// </summary>
public sealed class ConvertCurrencyQuery : IRequest<CurrencyConversionModel>
{
    public decimal? Amount { get; set; }

    public string? From { get; set; }

    public string? To { get; set; }

    /// <summary>
    /// The date to convert at. Null means today in UTC.
    /// </summary>
    public DateOnly? Date { get; set; }
}
