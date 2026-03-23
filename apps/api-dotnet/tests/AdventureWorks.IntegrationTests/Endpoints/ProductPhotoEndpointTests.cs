using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.IntegrationTests.Setup;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics.CodeAnalysis;
using System.Net;

namespace AdventureWorks.IntegrationTests.Endpoints;

/// <summary>
/// Integration tests for GET /api/v1/products/{id}/photos/{photoId}.
/// </summary>
/// <remarks>
/// The database is shared, so the IDs from 920000 to 920999 belong to this class alone.
/// </remarks>
[ExcludeFromCodeCoverage]
public sealed class ProductPhotoEndpointTests(CustomWebApplicationFactory factory)
    : IntegrationTestBase(factory), IAsyncLifetime
{
    private const int ProductId = 920001;
    private const int OtherProductId = 920002;
    private const int PhotoId = 920101;
    private const int OtherProductPhotoId = 920102;

    private const string PhotoUrl = "/api/v1.0/products/920001/photos/920101";

    private static readonly byte[] ThumbnailImage = "GIF89a small"u8.ToArray();
    private static readonly byte[] LargeImage = "GIF89a large image"u8.ToArray();

    public async ValueTask InitializeAsync() =>
        await SeedAsync(async context =>
        {
            if (await context.Products.AnyAsync(x => x.ProductId == ProductId))
            {
                return;
            }

            foreach (var (productId, photoId) in new[] { (ProductId, PhotoId), (OtherProductId, OtherProductPhotoId) })
            {
                context.Products.Add(new Product { ProductId = productId, Name = $"Product Photo Test {productId}" });
                context.ProductPhotos.Add(new ProductPhoto
                {
                    ProductPhotoId = photoId,
                    ThumbNailPhoto = ThumbnailImage,
                    LargePhoto = LargeImage,
                    ModifiedDate = new DateTime(2012, 4, 30)
                });
                context.ProductProductPhotos.Add(new ProductProductPhoto
                {
                    ProductId = productId,
                    ProductPhotoId = photoId,
                    Primary = true
                });
            }
        });

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Theory]
    [InlineData("")]
    [InlineData("?size=")]
    [InlineData("?size=large")]
    public async Task GetPhoto_LargeOrNoSize_Returns200WithTheLargeGif(string query)
    {
        var response = await GetAsync(PhotoUrl + query);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("image/gif");
        response.Headers.ETag!.IsWeak.Should().BeFalse();
        response.Headers.CacheControl!.ToString().Should().Be("no-cache, private");
        response.Headers.Contains("X-Correlation-Id").Should().BeTrue();
        (await ReadBytesAsync(response)).Should().Equal(LargeImage);
    }

    [Fact]
    public async Task GetPhoto_Thumbnail_Returns200WithTheThumbnailAndItsOwnETag()
    {
        var large = await GetAsync(PhotoUrl);

        var thumbnail = await GetAsync($"{PhotoUrl}?size=thumbnail");

        thumbnail.StatusCode.Should().Be(HttpStatusCode.OK);
        thumbnail.Headers.ETag.Should().NotBe(large.Headers.ETag);
        (await ReadBytesAsync(thumbnail)).Should().Equal(ThumbnailImage);
    }

    [Theory]
    [InlineData("{0}")]
    [InlineData("W/{0}")]
    [InlineData("\"other\", {0}")]
    [InlineData("*")]
    public async Task GetPhoto_ClientHasThePhoto_Returns304WithNoBody(string ifNoneMatchFormat)
    {
        var etag = (await GetAsync(PhotoUrl)).Headers.ETag!;

        var response = await GetAsync(PhotoUrl, ("If-None-Match", string.Format(ifNoneMatchFormat, etag)));

        response.StatusCode.Should().Be(HttpStatusCode.NotModified);
        response.Headers.ETag.Should().Be(etag);
        response.Headers.CacheControl!.ToString().Should().Be("no-cache, private");
        response.Headers.Contains("X-Correlation-Id").Should().BeTrue();
        (await ReadBytesAsync(response)).Should().BeEmpty();
    }

    [Theory]
    [InlineData("\"other\"")]
    [InlineData("not a tag")]
    public async Task GetPhoto_NoMatchingETag_Returns200(string ifNoneMatch)
    {
        var response = await GetAsync(PhotoUrl, ("If-None-Match", ifNoneMatch));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ReadBytesAsync(response)).Should().Equal(LargeImage);
    }

    /// <summary>
    /// A client that accepts only images must still get the real status, not a 406.
    /// </summary>
    [Theory]
    [InlineData("920001/photos/920102", HttpStatusCode.NotFound, "Photo with ID 920102 not found for product 920001.")]
    [InlineData("9999999/photos/920101", HttpStatusCode.NotFound, "Photo with ID 920101 not found for product 9999999.")]
    [InlineData("920001/photos/920101?size=huge", HttpStatusCode.BadRequest, "Size must be thumbnail or large.")]
    [InlineData("0/photos/920101", HttpStatusCode.BadRequest, "ProductId must be greater than 0.")]
    [InlineData("920001/photos/0", HttpStatusCode.BadRequest, "PhotoId must be greater than 0.")]
    public async Task GetPhoto_InvalidRequest_ReturnsErrorThatIsNotCached(string path, HttpStatusCode expected, string message)
    {
        var response = await GetAsync($"/api/v1.0/products/{path}", ("Accept", "image/gif"));

        response.StatusCode.Should().Be(expected);
        response.Headers.ETag.Should().BeNull();
        response.Headers.CacheControl!.NoStore.Should().BeTrue();
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).Should().Contain(message);
    }

    [Fact]
    public async Task GetPhoto_UserWithNoRole_Returns200()
    {
        var response = await CreateClientWithRoles().GetAsync(PhotoUrl, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetPhoto_WithoutAuth_Returns401()
    {
        var response = await CreateAnonymousClient().GetAsync(PhotoUrl, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private Task<HttpResponseMessage> GetAsync(string url, params (string Name, string Value)[] headers)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        foreach (var (name, value) in headers)
        {
            request.Headers.TryAddWithoutValidation(name, value).Should().BeTrue();
        }

        return CreateAuthenticatedClient().SendAsync(request, TestContext.Current.CancellationToken);
    }

    private static Task<byte[]> ReadBytesAsync(HttpResponseMessage response) =>
        response.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken);
}
