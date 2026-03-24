using AdventureWorks.Application.PersistenceContracts.Repositories;
using AdventureWorks.Common.Attributes;
using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace AdventureWorks.UnitTests.Persistence.Repositories;

[ExcludeFromCodeCoverage]
public sealed class ProductModelRepositoryTests : PersistenceUnitTestBase
{
    private readonly ProductModelRepository _sut;

    public ProductModelRepositoryTests()
    {
        _sut = new ProductModelRepository(DbContext);

        DbContext.Set<ProductModel>().AddRange(new List<ProductModel>
        {
            new() { ProductModelId = 1, Name = "Classic Vest", CatalogDescription = "<catalog>vest</catalog>", Rowguid = Guid.NewGuid(), ModifiedDate = new DateTime(2026, 5, 4, 0, 0, 0, DateTimeKind.Utc) },
            new() { ProductModelId = 2, Name = "Long-Sleeve Logo Jersey", CatalogDescription = null!, Rowguid = Guid.NewGuid(), ModifiedDate = new DateTime(2026, 5, 4, 0, 0, 0, DateTimeKind.Utc) },
            new() { ProductModelId = 3, Name = "Mountain Bike Socks", CatalogDescription = null!, Rowguid = Guid.NewGuid(), ModifiedDate = new DateTime(2026, 5, 4, 0, 0, 0, DateTimeKind.Utc) }
        });

        // nchar(6) comes back padded from SQL Server. Model 2 has its own text, so a test can see it is left out.
        DbContext.Set<ProductModelProductDescriptionCulture>().AddRange(
            Link(1, 11, "fr    ", "Gilet classique"),
            Link(1, 12, "en    ", "Classic vest"),
            Link(1, 13, "zh-cht", "經典背心"),
            Link(2, 21, "fr    ", "Maillot"));

        DbContext.SaveChanges();
    }

    [Fact]
    public void Type_has_correct_structure()
    {
        using (new AssertionScope())
        {
            typeof(ProductModelRepository)
                .Should().Implement<IProductModelRepository>();

            typeof(ProductModelRepository)
                .IsDefined(typeof(ServiceLifetimeScopedAttribute), false)
                .Should().BeTrue();
        }
    }

    [Fact]
    public async Task ListAllAsync_returns_correct_count()
    {
        var result = await _sut.ListAllAsync(cancellationToken: TestContext.Current.CancellationToken);

        using (new AssertionScope())
        {
            result.Count.Should().Be(3);
            result.Count(x => x.ProductModelId == 1 && x.Name == "Classic Vest").Should().Be(1);
            result.Count(x => x.ProductModelId == 2 && x.Name == "Long-Sleeve Logo Jersey").Should().Be(1);
        }
    }

    [Fact]
    public async Task ListAllAsync_uses_no_tracking()
    {
        var result = await _sut.ListAllAsync(cancellationToken: TestContext.Current.CancellationToken);

        var entry = DbContext.Entry(result[0]);
        entry.State.Should().Be(EntityState.Detached);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task GetByIdAsync_returns_correct_entity(int id)
    {
        var result = await _sut.GetByIdAsync(id, cancellationToken: TestContext.Current.CancellationToken);

        using (new AssertionScope())
        {
            result.Should().NotBeNull();
            result!.ProductModelId.Should().Be(id);
        }
    }

    [Fact]
    public async Task GetByIdAsync_returns_null_for_nonexistent_id()
    {
        var result = await _sut.GetByIdAsync(9999, cancellationToken: TestContext.Current.CancellationToken);

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetByIdAsync_uses_no_tracking()
    {
        var result = await _sut.GetByIdAsync(1, cancellationToken: TestContext.Current.CancellationToken);

        var entry = DbContext.Entry(result!);
        entry.State.Should().Be(EntityState.Detached);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(3, true)]
    [InlineData(9999, false)]
    public async Task ExistsAsync_says_whether_the_model_exists(int id, bool expected)
    {
        var result = await _sut.ExistsAsync(id, TestContext.Current.CancellationToken);

        result.Should().Be(expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task GetDescriptionsAsync_without_a_culture_returns_the_models_text_ordered_by_culture(string? culture)
    {
        var result = await _sut.GetDescriptionsAsync(1, culture, TestContext.Current.CancellationToken);

        result.Select(x => (x.Culture, x.Description)).Should().Equal(
            ("en", "Classic vest"),
            ("fr", "Gilet classique"),
            ("zh-cht", "經典背心"));
    }

    [Fact]
    public async Task GetDescriptionsAsync_with_a_culture_returns_only_that_culture()
    {
        var result = await _sut.GetDescriptionsAsync(1, "fr", TestContext.Current.CancellationToken);

        result.Should().ContainSingle().Which.Should().BeEquivalentTo(
            new { Culture = "fr", Description = "Gilet classique" });
    }

    [Theory]
    [InlineData(1, "es")]
    [InlineData(1, "fr-fr")]
    [InlineData(3, null)]
    [InlineData(9999, null)]
    public async Task GetDescriptionsAsync_returns_empty_when_there_is_no_text(int id, string? culture)
    {
        var result = await _sut.GetDescriptionsAsync(id, culture, TestContext.Current.CancellationToken);

        result.Should().BeEmpty();
    }

    private static ProductModelProductDescriptionCulture Link(
        int productModelId,
        int productDescriptionId,
        string cultureId,
        string description) => new()
        {
            ProductModelId = productModelId,
            CultureId = cultureId,
            ProductDescription = new ProductDescription
            {
                ProductDescriptionId = productDescriptionId,
                Description = description
            }
        };
}
