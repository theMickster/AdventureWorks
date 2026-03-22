namespace AdventureWorks.Models.Features.Sales;

/// <summary>
/// A store near a searched point, with its Main Office address.
/// </summary>
public sealed class NearbyStoreModel
{
    public int StoreId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string AddressLine1 { get; set; } = string.Empty;

    public string? AddressLine2 { get; set; }

    public string City { get; set; } = string.Empty;

    public string StateProvinceCode { get; set; } = string.Empty;

    public string StateProvinceName { get; set; } = string.Empty;

    public string CountryRegionCode { get; set; } = string.Empty;

    public string CountryRegionName { get; set; } = string.Empty;

    public string PostalCode { get; set; } = string.Empty;

    /// <summary>
    /// Degrees north of the equator.
    /// </summary>
    public double Latitude { get; set; }

    /// <summary>
    /// Degrees east of the prime meridian.
    /// </summary>
    public double Longitude { get; set; }

    /// <summary>
    /// Straight-line distance from the searched point in kilometers.
    /// </summary>
    public double DistanceKm { get; set; }
}
