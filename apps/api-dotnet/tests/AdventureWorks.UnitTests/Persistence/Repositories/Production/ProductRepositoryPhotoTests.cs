using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.Infrastructure.Persistence.Repositories.Production;

namespace AdventureWorks.UnitTests.Persistence.Repositories.Production;

[ExcludeFromCodeCoverage]
public sealed class ProductRepositoryPhotoTests : PersistenceUnitTestBase
{
    private const int ProductId = 782;
    private const int OtherProductId = 749;
    private const int ProductWithoutPhotoId = 3;
    private const int PhotoId = 78;
    private const int SecondPhotoId = 79;
    private const int OtherProductPhotoId = 126;

    private static readonly DateTime PhotoModifiedDate = new(2012, 4, 30);
    private static readonly byte[] ThumbnailImage = [4, 5];
    private static readonly byte[] LargeImage = [1, 2, 3];

    private readonly ProductRepository _sut;

    public ProductRepositoryPhotoTests()
    {
        _sut = new ProductRepository(DbContext);

        DbContext.Products.AddRange(
            new Product { ProductId = ProductId, Name = "Mountain-200 Black, 38" },
            new Product { ProductId = OtherProductId, Name = "Road-150 Red, 62" },
            new Product { ProductId = ProductWithoutPhotoId, Name = "BB Ball Bearing" });
        DbContext.ProductPhotos.AddRange(Photo(PhotoId), Photo(SecondPhotoId), Photo(OtherProductPhotoId));
        // The second photo comes first, so a test can see that photos are ordered by ID.
        DbContext.ProductProductPhotos.AddRange(
            new ProductProductPhoto { ProductId = ProductId, ProductPhotoId = SecondPhotoId, Primary = false },
            new ProductProductPhoto { ProductId = ProductId, ProductPhotoId = PhotoId, Primary = true },
            new ProductProductPhoto { ProductId = OtherProductId, ProductPhotoId = OtherProductPhotoId, Primary = true });
        DbContext.SaveChanges();
        DbContext.ChangeTracker.Clear();
    }

    [Fact]
    public async Task GetProductPhotoModifiedDateAsync_returns_the_date_of_the_photo()
    {
        var result = await _sut.GetProductPhotoModifiedDateAsync(ProductId, PhotoId, TestContext.Current.CancellationToken);

        result.Should().Be(PhotoModifiedDate);
    }

    [Theory]
    [InlineData(ProductId, OtherProductPhotoId)]
    [InlineData(ProductId, 9999999)]
    [InlineData(9999999, PhotoId)]
    public async Task Photo_reads_return_null_when_the_photo_is_not_linked_to_the_product(int productId, int photoId)
    {
        var modifiedDate = await _sut.GetProductPhotoModifiedDateAsync(productId, photoId, TestContext.Current.CancellationToken);
        var content = await _sut.GetProductPhotoContentAsync(productId, photoId, "large", TestContext.Current.CancellationToken);

        using (new AssertionScope())
        {
            modifiedDate.Should().BeNull();
            content.Should().BeNull();
        }
    }

    [Fact]
    public async Task GetProductPhotoContentAsync_returns_the_image_for_the_size()
    {
        var thumbnail = await _sut.GetProductPhotoContentAsync(ProductId, PhotoId, "thumbnail", TestContext.Current.CancellationToken);
        var large = await _sut.GetProductPhotoContentAsync(ProductId, PhotoId, "large", TestContext.Current.CancellationToken);

        using (new AssertionScope())
        {
            thumbnail.Should().Equal(ThumbnailImage);
            large.Should().Equal(LargeImage);
        }
    }

    [Fact]
    public async Task GetProductPhotoContentAsync_rejects_an_unknown_size()
    {
        var act = async () => await _sut.GetProductPhotoContentAsync(ProductId, PhotoId, "huge", TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("size");
    }

    [Fact]
    public async Task GetProductByIdAsync_returns_photo_names_without_the_images()
    {
        var product = await _sut.GetProductByIdAsync(ProductId, TestContext.Current.CancellationToken);

        var photos = product!.ProductProductPhotos;
        using (new AssertionScope())
        {
            photos.Select(x => (x.ProductPhotoId, x.Primary)).Should().Equal((PhotoId, true), (SecondPhotoId, false));
            photos.Select(x => x.ProductPhoto.ThumbnailPhotoFileName).Should().Equal("small_78.gif", "small_79.gif");
            photos.Select(x => x.ProductPhoto.LargePhotoFileName).Should().Equal("large_78.gif", "large_79.gif");
            photos.Should().OnlyContain(x => x.ProductPhoto.ThumbNailPhoto == null && x.ProductPhoto.LargePhoto == null);
        }
    }

    [Fact]
    public async Task GetProductByIdAsync_returns_no_photos_for_a_product_without_one()
    {
        var product = await _sut.GetProductByIdAsync(ProductWithoutPhotoId, TestContext.Current.CancellationToken);

        product!.ProductProductPhotos.Should().BeEmpty();
    }

    [Fact]
    public async Task GetProductByIdAsync_returns_null_for_an_unknown_product()
    {
        var product = await _sut.GetProductByIdAsync(9999999, TestContext.Current.CancellationToken);

        product.Should().BeNull();
    }

    private static ProductPhoto Photo(int id) => new()
    {
        ProductPhotoId = id,
        ThumbNailPhoto = ThumbnailImage,
        ThumbnailPhotoFileName = $"small_{id}.gif",
        LargePhoto = LargeImage,
        LargePhotoFileName = $"large_{id}.gif",
        ModifiedDate = PhotoModifiedDate
    };
}
