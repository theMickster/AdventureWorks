namespace AdventureWorks.Models.Features.Purchasing;

/// <summary>
/// An address of a vendor.
/// </summary>
public sealed class VendorAddressModel
{
    /// <summary>
    /// The address ID.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// The vendor the address belongs to.
    /// </summary>
    public int VendorId { get; set; }

    /// <summary>
    /// The address type ID.
    /// </summary>
    public int AddressTypeId { get; set; }

    /// <summary>
    /// The address type name.
    /// </summary>
    public string AddressTypeName { get; set; } = string.Empty;

    /// <summary>
    /// The first street line.
    /// </summary>
    public string AddressLine1 { get; set; } = string.Empty;

    /// <summary>
    /// The second street line.
    /// </summary>
    public string? AddressLine2 { get; set; }

    /// <summary>
    /// The city.
    /// </summary>
    public string City { get; set; } = string.Empty;

    /// <summary>
    /// The state or province code.
    /// </summary>
    public string StateProvinceCode { get; set; } = string.Empty;

    /// <summary>
    /// The state or province name.
    /// </summary>
    public string StateProvinceName { get; set; } = string.Empty;

    /// <summary>
    /// The country or region code.
    /// </summary>
    public string CountryRegionCode { get; set; } = string.Empty;

    /// <summary>
    /// The country or region name.
    /// </summary>
    public string CountryRegionName { get; set; } = string.Empty;

    /// <summary>
    /// The postal code.
    /// </summary>
    public string PostalCode { get; set; } = string.Empty;

    /// <summary>
    /// When the vendor's link to the address was last changed.
    /// </summary>
    public DateTime ModifiedDate { get; set; }
}
