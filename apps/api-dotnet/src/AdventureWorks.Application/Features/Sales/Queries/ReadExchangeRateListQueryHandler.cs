using AdventureWorks.Application.PersistenceContracts.Repositories.Sales;
using AdventureWorks.Models.Features.Sales;
using FluentValidation;
using MediatR;

namespace AdventureWorks.Application.Features.Sales.Queries;

/// <summary>
/// Handles <see cref="ReadExchangeRateListQuery"/>.
/// </summary>
public sealed class ReadExchangeRateListQueryHandler(
    ICurrencyRateRepository currencyRateRepository,
    IValidator<ReadExchangeRateListQuery> validator)
    : IRequestHandler<ReadExchangeRateListQuery, ExchangeRateSearchResultModel>
{
    private readonly ICurrencyRateRepository _currencyRateRepository = currencyRateRepository
        ?? throw new ArgumentNullException(nameof(currencyRateRepository));

    private readonly IValidator<ReadExchangeRateListQuery> _validator = validator
        ?? throw new ArgumentNullException(nameof(validator));

    /// <summary>
    /// Reads one page of rates. A pair with no stored rates is an empty page.
    /// </summary>
    /// <param name="request">the query</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <exception cref="ValidationException">Thrown when a currency or the date range is invalid</exception>
    public async Task<ExchangeRateSearchResultModel> Handle(
        ReadExchangeRateListQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await _validator.ValidateAndThrowAsync(request, cancellationToken);

        var (rates, totalCount) = await _currencyRateRepository.SearchRatesAsync(
            request.Parameters, cancellationToken);

        return new ExchangeRateSearchResultModel
        {
            PageNumber = request.Parameters.PageNumber,
            PageSize = request.Parameters.PageSize,
            TotalRecords = totalCount,
            Results = rates.ToList()
        };
    }
}
