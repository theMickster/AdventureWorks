using AdventureWorks.Application.PersistenceContracts.Repositories;
using AdventureWorks.Application.PersistenceContracts.Repositories.Sales;
using AdventureWorks.Common.Attributes;
using AdventureWorks.Models.Features.Sales;
using AutoMapper;

namespace AdventureWorks.Application.Features.Sales.Services;

/// <inheritdoc />
[ServiceLifetimeScoped]
public sealed class StateTaxRateService(
    IMapper mapper,
    ISalesTaxRateRepository salesTaxRateRepository,
    IStateProvinceRepository stateProvinceRepository)
        : IStateTaxRateService
{
    private readonly IMapper _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));

    private readonly ISalesTaxRateRepository _salesTaxRateRepository = salesTaxRateRepository
        ?? throw new ArgumentNullException(nameof(salesTaxRateRepository));

    private readonly IStateProvinceRepository _stateProvinceRepository = stateProvinceRepository
        ?? throw new ArgumentNullException(nameof(stateProvinceRepository));

    /// <inheritdoc />
    public async Task<StateTaxRatesModel?> GetTaxRatesAsync(
        int stateProvinceId,
        CancellationToken cancellationToken = default)
    {
        var rates = await _salesTaxRateRepository.ListByStateAsync(stateProvinceId, cancellationToken);

        // A rate row proves the state exists, so the state is read only when there are none.
        if (rates.Count == 0
            && await _stateProvinceRepository.GetByIdAsync(stateProvinceId, cancellationToken) is null)
        {
            return null;
        }

        return new StateTaxRatesModel
        {
            StateProvinceId = stateProvinceId,
            IsTaxConfigured = rates.Count > 0,
            TaxRates = _mapper.Map<List<StateTaxRateModel>>(rates)
        };
    }
}
