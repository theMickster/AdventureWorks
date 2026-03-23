using AdventureWorks.API.Controllers.v1.Products;
using AdventureWorks.Application.Features.Production.Queries;
using AdventureWorks.Models.Features.Production;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AdventureWorks.UnitTests.API.Controllers.v1.Products;

[ExcludeFromCodeCoverage]
public sealed class ReadProductPhotoControllerTests
{
    private const string ETag = "\"78-large-1\"";

    private readonly Mock<IMediator> _mockMediator = new();
    private readonly DefaultHttpContext _httpContext = new();
    private readonly ReadProductPhotoController _sut;
    private ReadProductPhotoQuery? _sentQuery;

    public ReadProductPhotoControllerTests()
    {
        _sut = new ReadProductPhotoController(_mockMediator.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = _httpContext }
        };
    }

    [Fact]
    public void Constructor_rejects_a_null_mediator()
    {
        ((Action)(() => _ = new ReadProductPhotoController(null!)))
            .Should().Throw<ArgumentNullException>().WithParameterName("mediator");
    }

    [Fact]
    public async Task GetPhotoAsync_returns_the_image_as_a_gif()
    {
        SetupPhoto([1, 2, 3]);

        var result = await _sut.GetPhotoAsync(782, 78, cancellationToken: TestContext.Current.CancellationToken);

        using (new AssertionScope())
        {
            var file = result.Should().BeOfType<FileContentResult>().Subject;
            file.FileContents.Should().Equal(1, 2, 3);
            file.ContentType.Should().Be("image/gif");
            _sentQuery.Should().BeEquivalentTo(new { ProductId = 782, PhotoId = 78, Size = "large", IfNoneMatch = Array.Empty<string>() });
            AssertCachingHeaders();
        }
    }

    [Fact]
    public async Task GetPhotoAsync_returns_not_modified_when_there_is_no_content()
    {
        SetupPhoto(null);

        var result = await _sut.GetPhotoAsync(782, 78, cancellationToken: TestContext.Current.CancellationToken);

        using (new AssertionScope())
        {
            result.Should().BeOfType<StatusCodeResult>().Which.StatusCode.Should().Be(StatusCodes.Status304NotModified);
            AssertCachingHeaders();
        }
    }

    [Fact]
    public async Task GetPhotoAsync_passes_every_client_tag_without_the_weak_prefix()
    {
        SetupPhoto(null);
        _httpContext.Request.Headers.IfNoneMatch = $"W/{ETag}, \"other\"";

        await _sut.GetPhotoAsync(782, 78, "thumbnail", TestContext.Current.CancellationToken);

        _sentQuery!.Size.Should().Be("thumbnail");
        _sentQuery.IfNoneMatch.Should().Equal(ETag, "\"other\"");
    }

    private void SetupPhoto(byte[]? content) =>
        _mockMediator.Setup(x => x.Send(It.IsAny<ReadProductPhotoQuery>(), It.IsAny<CancellationToken>()))
            .Callback<IRequest<ProductPhotoContentModel>, CancellationToken>((query, _) => _sentQuery = (ReadProductPhotoQuery)query)
            .ReturnsAsync(new ProductPhotoContentModel { ETag = ETag, Content = content });

    private void AssertCachingHeaders()
    {
        _httpContext.Response.Headers.ETag.ToString().Should().Be(ETag);
        _httpContext.Response.Headers.CacheControl.ToString().Should().Be("no-cache, private");
    }
}
