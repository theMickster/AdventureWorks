using AdventureWorks.Common.Constants;
using AdventureWorks.Domain.Entities.Person;
using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.Models.Features.Sales;
using AutoMapper;

namespace AdventureWorks.Application.Features.Sales.Profiles;

/// <summary>
/// AutoMapper profile for mapping SalesOrderHeader to SalesOrderDetailModel and its child DTOs.
/// </summary>
public sealed class SalesOrderDetailEntityToModelProfile : Profile
{
    /// <summary>
    /// Registers AutoMapper maps for <see cref="SalesOrderHeader"/> → <see cref="SalesOrderDetailModel"/> and its child DTOs.
    /// </summary>
    public SalesOrderDetailEntityToModelProfile()
    {
        CreateMap<SalesOrderHeader, SalesOrderDetailModel>()
            .ForMember(dest => dest.StatusDescription, opt => opt.MapFrom<DetailStatusDescriptionResolver>())
            .ForMember(dest => dest.SalesPersonId, opt => opt.MapFrom(src => src.SalesPersonId))
            .ForMember(dest => dest.SalesPersonName, opt => opt.MapFrom<DetailSalesPersonNameResolver>())
            .ForMember(dest => dest.CustomerName, opt => opt.MapFrom<DetailCustomerNameResolver>())
            .ForMember(dest => dest.CustomerId, opt => opt.MapFrom(src => src.CustomerEntity != null ? src.CustomerEntity.CustomerId : 0))
            .ForMember(dest => dest.TerritoryName, opt => opt.MapFrom(src => src.TerritoryEntity != null ? src.TerritoryEntity.Name : null))
            .ForMember(dest => dest.BillToAddress, opt => opt.MapFrom(src => src.BillToAddressEntity))
            .ForMember(dest => dest.ShipToAddress, opt => opt.MapFrom(src => src.ShipToAddressEntity))
            .ForMember(dest => dest.LineItems, opt => opt.MapFrom(src => src.SalesOrderDetails))
            .ForMember(dest => dest.ShipMethodName, opt => opt.MapFrom(src => src.ShipMethod != null ? src.ShipMethod.Name : string.Empty))
            .ForMember(dest => dest.CurrencyCode, opt => opt.MapFrom(src => src.CurrencyRate != null ? src.CurrencyRate.ToCurrencyCode : CurrencyConstants.Usd))
            .ForMember(dest => dest.ExchangeRate, opt => opt.MapFrom(src => src.CurrencyRate != null ? (decimal?)src.CurrencyRate.EndOfDayRate : null))
            .ForMember(dest => dest.ExchangeRateDate, opt => opt.MapFrom(src => src.CurrencyRate != null ? (DateTime?)src.CurrencyRate.CurrencyRateDate : null))
            .ForMember(dest => dest.SalesReasons, opt => opt.MapFrom(src => src.SalesOrderHeaderSalesReasons.Select(x => x.SalesReason)))
            // The card fields come from the repository projection, so the card entity is never loaded.
            .ForMember(dest => dest.CardType, opt => opt.Ignore())
            .ForMember(dest => dest.CardLastFourDigits, opt => opt.Ignore());

        CreateMap<SalesOrderDetail, SalesOrderLineItemModel>()
            .ForMember(dest => dest.ProductName, opt => opt.MapFrom(src => src.Product != null ? src.Product.Name : string.Empty))
            .ForMember(dest => dest.ProductNumber, opt => opt.MapFrom(src => src.Product != null ? src.Product.ProductNumber : string.Empty))
            .ForMember(dest => dest.SpecialOfferDescription, opt => opt.MapFrom(src =>
                src.SpecialOfferProduct != null && src.SpecialOfferProduct.SpecialOffer != null
                    ? src.SpecialOfferProduct.SpecialOffer.Description
                    : string.Empty))
            .ForMember(dest => dest.UnitPriceDiscount, opt => opt.MapFrom(src => src.UnitPriceDiscount));

        CreateMap<AddressEntity, SalesOrderAddressModel>()
            .ForMember(dest => dest.StateProvince, opt => opt.MapFrom(src => src.StateProvince != null ? src.StateProvince.Name : string.Empty));
    }
}

/// <summary>
/// Resolves the human-readable description for a sales order status code.
/// </summary>
internal sealed class DetailStatusDescriptionResolver : IValueResolver<SalesOrderHeader, SalesOrderDetailModel, string>
{
    /// <summary>
    /// Resolves the status description for the destination model from the source entity's status byte.
    /// </summary>
    /// <param name="src">the source sales order header entity</param>
    /// <param name="dest">the destination detail model being constructed</param>
    /// <param name="destMember">the current destination member value</param>
    /// <param name="context">the current AutoMapper resolution context</param>
    /// <returns>A human-readable order status string</returns>
    public string Resolve(SalesOrderHeader src, SalesOrderDetailModel dest, string destMember, ResolutionContext context) =>
        SalesOrderResolverHelpers.GetStatusDescription(src.Status);
}

/// <summary>
/// Resolves the customer display name from the sales order entity.
/// </summary>
internal sealed class DetailCustomerNameResolver : IValueResolver<SalesOrderHeader, SalesOrderDetailModel, string>
{
    /// <summary>
    /// Resolves the customer's full name from the source entity graph, returning an empty string when unavailable.
    /// </summary>
    /// <param name="src">the source sales order header entity</param>
    /// <param name="dest">the destination detail model being constructed</param>
    /// <param name="destMember">the current destination member value</param>
    /// <param name="context">the current AutoMapper resolution context</param>
    /// <returns>A "FirstName LastName" string for individuals, the store name for store customers, or empty string</returns>
    public string Resolve(SalesOrderHeader src, SalesOrderDetailModel dest, string destMember, ResolutionContext context)
    {
        var customer = src.CustomerEntity;
        if (customer is null)
        {
            return string.Empty;
        }

        if (customer.Person is not null)
        {
            var firstName = customer.Person.FirstName ?? string.Empty;
            var lastName = customer.Person.LastName ?? string.Empty;
            return $"{firstName} {lastName}".Trim();
        }

        return customer.StoreEntity?.Name ?? string.Empty;
    }
}

/// <summary>
/// Resolves the sales person's full name from the sales order entity.
/// </summary>
internal sealed class DetailSalesPersonNameResolver : IValueResolver<SalesOrderHeader, SalesOrderDetailModel, string?>
{
    /// <summary>
    /// Resolves the sales person's full name from the source entity graph, returning null when unassigned.
    /// </summary>
    /// <param name="src">the source sales order header entity</param>
    /// <param name="dest">the destination detail model being constructed</param>
    /// <param name="destMember">the current destination member value</param>
    /// <param name="context">the current AutoMapper resolution context</param>
    /// <returns>A "FirstName LastName" string, or null if the order has no assigned sales person</returns>
    public string? Resolve(SalesOrderHeader src, SalesOrderDetailModel dest, string? destMember, ResolutionContext context) =>
        SalesOrderResolverHelpers.GetSalesPersonName(src.SalesPerson);
}
