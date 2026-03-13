using AdventureWorks.Application.Features.Sales.Services;
using AdventureWorks.Models.Features.Sales;
using MediatR;

namespace AdventureWorks.Application.Features.Sales.Queries;

/// <summary>
/// Handles <see cref="ReadStateTaxRateListQuery"/>.
/// </summary>
public sealed class ReadStateTaxRateListQueryHandler(IStateTaxRateService stateTaxRateService)
    : IRequestHandler<ReadStateTaxRateListQuery, StateTaxRatesModel>
{
    private readonly IStateTaxRateService _stateTaxRateService = stateTaxRateService
        ?? throw new ArgumentNullException(nameof(stateTaxRateService));

    /// <summary>
    /// Reads the state's tax rates.
    /// </summary>
    /// <param name="request">the query</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <exception cref="KeyNotFoundException">Thrown when there is no such state</exception>
    public async Task<StateTaxRatesModel> Handle(
        ReadStateTaxRateListQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return await _stateTaxRateService.GetTaxRatesAsync(request.StateProvinceId, cancellationToken)
            ?? throw new KeyNotFoundException($"State province with ID {request.StateProvinceId} not found.");
    }
}
