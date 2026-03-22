using AdventureWorks.Application.Features.Sales.Queries;
using AdventureWorks.Application.Features.Sales.Validators;
using AdventureWorks.Common.Filtering;

namespace AdventureWorks.UnitTests.Application.Features.Sales.Validators;

[ExcludeFromCodeCoverage]
public sealed class ReadNearbyStoreListQueryValidatorTests
{
    private readonly ReadNearbyStoreListQueryValidator _sut = new();

    [Theory]
    [InlineData(-90, -180, 0.1)]
    [InlineData(0, 0, 50)]
    [InlineData(90, 180, 500)]
    public async Task Validation_succeeds_inside_the_bounds(double latitude, double longitude, double radiusKm)
    {
        var result = await ValidateAsync(latitude, longitude, radiusKm);

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(null, 0d, 50, "latitude", "Rule-01")]
    [InlineData(91d, 0d, 50, "latitude", "Rule-01")]
    [InlineData(-91d, 0d, 50, "latitude", "Rule-01")]
    [InlineData(double.NaN, 0d, 50, "latitude", "Rule-01")]
    [InlineData(0d, null, 50, "longitude", "Rule-02")]
    [InlineData(0d, 181d, 50, "longitude", "Rule-02")]
    [InlineData(0d, -181d, 50, "longitude", "Rule-02")]
    [InlineData(0d, double.NaN, 50, "longitude", "Rule-02")]
    [InlineData(0d, 0d, 0, "radiusKm", "Rule-03")]
    [InlineData(0d, 0d, 501, "radiusKm", "Rule-03")]
    [InlineData(0d, 0d, double.NaN, "radiusKm", "Rule-03")]
    public async Task Validation_fails_outside_the_bounds(
        double? latitude, double? longitude, double radiusKm, string property, string errorCode)
    {
        var result = await ValidateAsync(latitude, longitude, radiusKm);

        result.Errors.Should().ContainSingle()
            .Which.Should().BeEquivalentTo(new { PropertyName = property, ErrorCode = errorCode });
    }

    [Fact]
    public void Radius_defaults_to_50_km()
    {
        new NearbyStoreParameter().RadiusKm.Should().Be(50);
    }

    private Task<FluentValidation.Results.ValidationResult> ValidateAsync(
        double? latitude, double? longitude, double radiusKm) =>
        _sut.ValidateAsync(
            new ReadNearbyStoreListQuery
            {
                Parameters = new NearbyStoreParameter
                {
                    Latitude = latitude,
                    Longitude = longitude,
                    RadiusKm = radiusKm
                }
            },
            TestContext.Current.CancellationToken);
}
