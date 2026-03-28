using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.Models.Features.Sales;
using AutoMapper;

namespace AdventureWorks.Application.Features.Sales.Profiles;

public sealed class SpecialOfferCreateModelToSpecialOfferProfile : Profile
{
    public SpecialOfferCreateModelToSpecialOfferProfile()
    {
        // An offer runs for whole days. The datetime column would round 23:59:59.999 up to the next day,
        // which makes the offer a day longer.
        CreateMap<SpecialOfferCreateModel, SpecialOffer>()
            .ForMember(x => x.SpecialOfferId, o => o.Ignore())
            .ForMember(x => x.StartDate, o => o.MapFrom(s => s.StartDate.Date))
            .ForMember(x => x.EndDate, o => o.MapFrom(s => s.EndDate.Date))
            .ForMember(x => x.Rowguid, o => o.Ignore())
            .ForMember(x => x.ModifiedDate, o => o.Ignore())
            .ForMember(x => x.SpecialOfferProducts, o => o.Ignore());
    }
}
