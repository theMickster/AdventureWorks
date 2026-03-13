using AdventureWorks.Common.Constants;
using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.Models.Features.Sales;
using AutoMapper;

namespace AdventureWorks.Application.Features.Sales.Profiles;

/// <summary>
/// Maps a sales tax rate row to its read model.
/// </summary>
public sealed class SalesTaxRateEntityToModelProfile : Profile
{
    public SalesTaxRateEntityToModelProfile()
    {
        CreateMap<SalesTaxRateEntity, StateTaxRateModel>()
            .ForMember(x => x.TypeLabel, o => o.MapFrom(src => SalesTaxTypeConstants.GetLabel(src.TaxType)));
    }
}
