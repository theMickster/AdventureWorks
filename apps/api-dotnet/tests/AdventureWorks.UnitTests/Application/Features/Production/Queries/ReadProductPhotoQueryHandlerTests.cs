using AdventureWorks.Application.Features.Production.Queries;
using AdventureWorks.Application.Features.Production.Validators;
using AdventureWorks.Application.PersistenceContracts.Repositories.Production;
using FluentValidation;

namespace AdventureWorks.UnitTests.Application.Features.Production.Queries;

[ExcludeFromCodeCoverage]
public sealed class ReadProductPhotoQueryHandlerTests
{
    private const int ProductId = 782;
    private const int PhotoId = 78;

    private static readonly DateTime ModifiedDate = new(2012, 4, 30);
    private static readonly byte[] LargeImage = [1, 2, 3];
    private static readonly byte[] ThumbnailImage = [4, 5];

    private readonly Mock<IProductRepository> _mockProductRepository = new();
    private readonly ReadProductPhotoQueryHandler _sut;

    public ReadProductPhotoQueryHandlerTests()
    {
        SetupModifiedDate(ModifiedDate);
        SetupContent("large", LargeImage);
        SetupContent("thumbnail", ThumbnailImage);

        _sut = new ReadProductPhotoQueryHandler(_mockProductRepository.Object, new ReadProductPhotoQueryValidator());
    }

    [Fact]
    public void Constructor_rejects_null_dependencies()
    {
        using (new AssertionScope())
        {
            ((Action)(() => _ = new ReadProductPhotoQueryHandler(null!, new ReadProductPhotoQueryValidator())))
                .Should().Throw<ArgumentNullException>().WithParameterName("productRepository");
            ((Action)(() => _ = new ReadProductPhotoQueryHandler(_mockProductRepository.Object, null!)))
                .Should().Throw<ArgumentNullException>().WithParameterName("validator");
        }
    }

    [Fact]
    public async Task Handle_returns_the_requested_size_with_a_tag_for_each_size()
    {
        var large = await _sut.Handle(Query(), CancellationToken.None);
        var thumbnail = await _sut.Handle(Query(size: "thumbnail"), CancellationToken.None);

        using (new AssertionScope())
        {
            large.Content.Should().Equal(LargeImage);
            large.ETag.Should().Be($"\"78-large-{ModifiedDate.Ticks:x}\"");
            thumbnail.Content.Should().Equal(ThumbnailImage);
            thumbnail.ETag.Should().Be($"\"78-thumbnail-{ModifiedDate.Ticks:x}\"");
        }
    }

    [Fact]
    public async Task Handle_changes_the_tag_when_the_photo_is_modified()
    {
        var before = await _sut.Handle(Query(), CancellationToken.None);
        SetupModifiedDate(ModifiedDate.AddMilliseconds(10));

        var after = await _sut.Handle(Query(ifNoneMatch: before.ETag), CancellationToken.None);

        after.ETag.Should().NotBe(before.ETag);
        after.Content.Should().Equal(LargeImage);
    }

    [Fact]
    public async Task Handle_does_not_read_the_image_when_one_of_the_client_tags_matches()
    {
        var etag = $"\"78-large-{ModifiedDate.Ticks:x}\"";

        var result = await _sut.Handle(Query(ifNoneMatch: ["\"other\"", etag]), CancellationToken.None);

        result.ETag.Should().Be(etag);
        result.Content.Should().BeNull();
        VerifyImageNotRead();
    }

    [Fact]
    public async Task Handle_does_not_read_the_image_when_the_client_accepts_any_version()
    {
        var result = await _sut.Handle(Query(ifNoneMatch: "*"), CancellationToken.None);

        result.Content.Should().BeNull();
        VerifyImageNotRead();
    }

    [Fact]
    public async Task Handle_reads_the_image_when_the_client_only_has_the_other_size()
    {
        var thumbnail = await _sut.Handle(Query(size: "thumbnail"), CancellationToken.None);

        var result = await _sut.Handle(Query(ifNoneMatch: thumbnail.ETag), CancellationToken.None);

        result.Content.Should().Equal(LargeImage);
    }

    [Fact]
    public async Task Handle_throws_KeyNotFoundException_when_the_photo_is_not_linked_to_the_product()
    {
        SetupModifiedDate(null);

        var act = async () => await _sut.Handle(Query(ifNoneMatch: "*"), CancellationToken.None);

        await act.Should().ThrowAsync<KeyNotFoundException>().WithMessage("Photo with ID 78 not found for product 782.");
        VerifyImageNotRead();
    }

    [Fact]
    public async Task Handle_throws_KeyNotFoundException_when_the_photo_has_no_image_in_that_size()
    {
        SetupContent("large", null);

        var act = async () => await _sut.Handle(Query(), CancellationToken.None);

        await act.Should().ThrowAsync<KeyNotFoundException>().WithMessage("Photo with ID 78 not found for product 782.");
    }

    [Fact]
    public async Task Handle_does_not_touch_the_repository_when_validation_fails()
    {
        var act = async () => await _sut.Handle(Query(size: "huge"), CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
        _mockProductRepository.VerifyNoOtherCalls();
    }

    private static ReadProductPhotoQuery Query(string size = "large", params string[] ifNoneMatch) =>
        new() { ProductId = ProductId, PhotoId = PhotoId, Size = size, IfNoneMatch = ifNoneMatch };

    private void SetupModifiedDate(DateTime? modifiedDate) =>
        _mockProductRepository
            .Setup(x => x.GetProductPhotoModifiedDateAsync(ProductId, PhotoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(modifiedDate);

    private void SetupContent(string size, byte[]? content) =>
        _mockProductRepository
            .Setup(x => x.GetProductPhotoContentAsync(ProductId, PhotoId, size, It.IsAny<CancellationToken>()))
            .ReturnsAsync(content);

    private void VerifyImageNotRead() =>
        _mockProductRepository.Verify(
            x => x.GetProductPhotoContentAsync(
                It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
}
