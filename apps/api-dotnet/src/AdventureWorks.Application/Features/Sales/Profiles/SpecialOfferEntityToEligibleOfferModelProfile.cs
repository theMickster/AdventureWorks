using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.Models.Features.Sales;
using AutoMapper;

namespace AdventureWorks.Application.Features.Sales.Profiles;

/// <summary>
/// Maps a special offer to the read model of an eligible offer.
/// </summary>
public sealed class SpecialOfferEntityToEligibleOfferModelProfile : Profile
{
    public SpecialOfferEntityToEligibleOfferModelProfile()
    {
        CreateMap<SpecialOffer, EligibleOfferModel>();
    }
}
