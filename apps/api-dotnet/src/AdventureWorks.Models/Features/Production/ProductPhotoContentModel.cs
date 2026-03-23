namespace AdventureWorks.Models.Features.Production;

/// <summary>
/// One size of a product photo, with the tag that identifies this version of it.
/// </summary>
public sealed class ProductPhotoContentModel
{
    /// <summary>
    /// The HTTP entity tag, including its quotes.
    /// </summary>
    public required string ETag { get; init; }

    /// <summary>
    /// The image bytes, or null when the client already has this version.
    /// </summary>
    public byte[]? Content { get; init; }
}
