using AdventureWorks.Models.Features.Sales;
using MediatR;

namespace AdventureWorks.Application.Features.Sales.Queries;

/// <summary>
/// Query for the tax rates of a state.
/// </summary>
public sealed class ReadStateTaxRateListQuery : IRequest<StateTaxRatesModel>
{
    public required int StateProvinceId { get; set; }
}
