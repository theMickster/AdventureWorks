using AdventureWorks.Application.Features.Production.Queries;
using AdventureWorks.Application.PersistenceContracts.Repositories;
using AdventureWorks.Models.Features.Production;

namespace AdventureWorks.UnitTests.Application.Features.Production.Queries;

[ExcludeFromCodeCoverage]
public sealed class ReadProductModelDescriptionListQueryHandlerTests
{
    private readonly Mock<IProductModelRepository> _mockRepository = new();
    private readonly ReadProductModelDescriptionListQueryHandler _sut;

    public ReadProductModelDescriptionListQueryHandlerTests()
    {
        _sut = new ReadProductModelDescriptionListQueryHandler(_mockRepository.Object);
    }

    [Fact]
    public void Constructor_rejects_a_null_repository()
    {
        ((Action)(() => _ = new ReadProductModelDescriptionListQueryHandler(null!)))
            .Should().Throw<ArgumentNullException>().WithParameterName("productModelRepository");
    }

    [Fact]
    public async Task Handle_throws_when_request_is_null()
    {
        var act = async () => await _sut.Handle(null!, CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task Handle_returns_the_descriptions_for_the_model_and_culture()
    {
        using var source = new CancellationTokenSource();
        IReadOnlyList<ProductModelDescriptionModel> descriptions =
            [new() { Culture = "fr", Description = "Gilet classique" }];
        _mockRepository.Setup(x => x.ExistsAsync(1, source.Token)).ReturnsAsync(true);
        _mockRepository.Setup(x => x.GetDescriptionsAsync(1, "fr", source.Token)).ReturnsAsync(descriptions);

        var result = await _sut.Handle(
            new ReadProductModelDescriptionListQuery { ProductModelId = 1, Culture = "fr" }, source.Token);

        result.Should().BeSameAs(descriptions);
    }

    [Fact]
    public async Task Handle_returns_empty_for_a_model_without_descriptions()
    {
        _mockRepository.Setup(x => x.ExistsAsync(128, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _mockRepository.Setup(x => x.GetDescriptionsAsync(128, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var result = await _sut.Handle(
            new ReadProductModelDescriptionListQuery { ProductModelId = 128 }, CancellationToken.None);

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_throws_KeyNotFoundException_for_an_unknown_model_without_reading_descriptions()
    {
        var act = async () => await _sut.Handle(
            new ReadProductModelDescriptionListQuery { ProductModelId = 9999999 }, CancellationToken.None);

        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("Product model with ID 9999999 not found.");
        _mockRepository.Verify(
            x => x.GetDescriptionsAsync(It.IsAny<int>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
