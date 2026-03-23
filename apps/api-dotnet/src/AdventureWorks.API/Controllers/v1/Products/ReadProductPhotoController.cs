using AdventureWorks.Application.Features.Production.Queries;
using AdventureWorks.Common.Constants;
using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace AdventureWorks.API.Controllers.v1.Products;

/// <summary>
/// The controller that coordinates downloading a product's photo.
/// </summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[ApiExplorerSettings(GroupName = "Products")]
[Route("api/v{version:apiVersion}/products", Name = "ReadProductPhotoControllerV1")]
public sealed class ReadProductPhotoController(IMediator mediator) : ControllerBase
{
    // Every photo in Production.ProductPhoto is a GIF, and the table has no content type column.
    private const string PhotoContentType = "image/gif";

    private readonly IMediator _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));

    /// <summary>
    /// Downloads one size of a product's photo.
    /// </summary>
    /// <remarks>
    /// Send the `ETag` of an earlier response in `If-None-Match` to get a 304 with no body when the photo
    /// has not changed. Photo 1 is a "no image available" picture and is returned like any other photo.
    /// </remarks>
    /// <param name="id">the unique product identifier</param>
    /// <param name="photoId">a photo identifier from the product's detail</param>
    /// <param name="size">`thumbnail` or `large`</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    [HttpGet("{id:int}/photos/{photoId:int}", Name = "GetProductPhoto")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK, PhotoContentType)]
    [ProducesResponseType(StatusCodes.Status304NotModified)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPhotoAsync(
        int id,
        int photoId,
        [FromQuery] string size = ProductPhotoSizeConstants.Large,
        CancellationToken cancellationToken = default)
    {
        var photo = await _mediator.Send(
            new ReadProductPhotoQuery
            {
                ProductId = id,
                PhotoId = photoId,
                Size = size,
                // Tag leaves out the W/ prefix, so a weak tag matches too.
                IfNoneMatch = Request.GetTypedHeaders().IfNoneMatch.Select(x => x.Tag.ToString()).ToList()
            },
            cancellationToken);

        var responseHeaders = Response.GetTypedHeaders();
        responseHeaders.ETag = new EntityTagHeaderValue(photo.ETag);
        // Replaces the API-wide no-store, which would stop a browser from keeping the photo to revalidate.
        responseHeaders.CacheControl = new CacheControlHeaderValue { Private = true, NoCache = true };

        return photo.Content is null
            ? StatusCode(StatusCodes.Status304NotModified)
            : File(photo.Content, PhotoContentType);
    }
}
