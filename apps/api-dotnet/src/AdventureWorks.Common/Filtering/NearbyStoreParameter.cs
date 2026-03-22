using AdventureWorks.Common.Filtering.Base;

namespace AdventureWorks.Common.Filtering;

/// <summary>
/// The search point, radius and page for stores near a location
/// (<c>GET /api/v1/stores/nearby</c>). Results are always nearest first.
/// </summary>
public sealed class NearbyStoreParameter : QueryStringParamsBase
{
    /// <summary>
    /// The radius in kilometers used when the caller does not send one.
    /// </summary>
    public const double DefaultRadiusKm = 50;

    /// <summary>
    /// The largest radius in kilometers a caller may ask for.
    /// </summary>
    public const double MaxRadiusKm = 500;

    /// <summary>
    /// Degrees north of the equator. Nullable so that a missing value fails validation instead of becoming 0.
    /// </summary>
    public double? Latitude { get; init; }

    /// <summary>
    /// Degrees east of the prime meridian. Nullable so that a missing value fails validation instead of becoming 0.
    /// </summary>
    public double? Longitude { get; init; }

    /// <summary>
    /// The search radius in kilometers.
    /// </summary>
    public double RadiusKm { get; init; } = DefaultRadiusKm;
}
