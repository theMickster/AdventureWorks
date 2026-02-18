namespace AdventureWorks.Models.Features.Purchasing;

/// <summary>
/// A person who is a contact for a vendor.
/// </summary>
public sealed class VendorContactModel
{
    /// <summary>
    /// The contact's person ID.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// The person's courtesy title.
    /// </summary>
    public string? Title { get; set; }

    /// <summary>
    /// The person's first name.
    /// </summary>
    public string FirstName { get; set; } = string.Empty;

    /// <summary>
    /// The person's middle name.
    /// </summary>
    public string? MiddleName { get; set; }

    /// <summary>
    /// The person's last name.
    /// </summary>
    public string LastName { get; set; } = string.Empty;

    /// <summary>
    /// The person's name suffix.
    /// </summary>
    public string? Suffix { get; set; }

    /// <summary>
    /// The contact type ID.
    /// </summary>
    public int ContactTypeId { get; set; }

    /// <summary>
    /// The contact type name.
    /// </summary>
    public string ContactTypeName { get; set; } = string.Empty;

    /// <summary>
    /// The vendor the person is a contact for.
    /// </summary>
    public int VendorId { get; set; }
}
