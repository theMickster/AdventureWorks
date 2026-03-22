using AdventureWorks.Application.Features.Sales.Queries;
using AdventureWorks.Common.Filtering;
using FluentValidation;

namespace AdventureWorks.Application.Features.Sales.Validators;

/// <summary>
/// Validator for <see cref="ReadNearbyStoreListQuery"/>.
/// </summary>
public sealed class ReadNearbyStoreListQueryValidator : AbstractValidator<ReadNearbyStoreListQuery>
{
    private const double MaxLatitude = 90;
    private const double MaxLongitude = 180;

    public ReadNearbyStoreListQueryValidator()
    {
        RuleFor(x => x.Parameters.Latitude)
            .Must(x => x is >= -MaxLatitude and <= MaxLatitude)
            .OverridePropertyName("latitude")
            .WithErrorCode("Rule-01")
            .WithMessage(MessageLatitude);

        RuleFor(x => x.Parameters.Longitude)
            .Must(x => x is >= -MaxLongitude and <= MaxLongitude)
            .OverridePropertyName("longitude")
            .WithErrorCode("Rule-02")
            .WithMessage(MessageLongitude);

        RuleFor(x => x.Parameters.RadiusKm)
            .Must(x => x is > 0 and <= NearbyStoreParameter.MaxRadiusKm)
            .OverridePropertyName("radiusKm")
            .WithErrorCode("Rule-03")
            .WithMessage(MessageRadiusKm);
    }

    public static string MessageLatitude => "Latitude is required and must be between -90 and 90.";
    public static string MessageLongitude => "Longitude is required and must be between -180 and 180.";
    public static string MessageRadiusKm => "RadiusKm must be greater than 0 and at most 500.";
}
