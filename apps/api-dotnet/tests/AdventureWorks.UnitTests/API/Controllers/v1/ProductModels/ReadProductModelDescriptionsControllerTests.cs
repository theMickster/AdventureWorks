using AdventureWorks.API.Controllers.v1.ProductModels;
using AdventureWorks.Application.Features.Production.Queries;
using AdventureWorks.Models.Features.Production;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdventureWorks.UnitTests.API.Controllers.v1.ProductModels;

[ExcludeFromCodeCoverage]
public sealed class ReadProductModelDescriptionsControllerTests
{
    private readonly Mock<IMediator> _mockMediator = new();
    private readonly ReadProductModelDescriptionsController _sut;
    private ReadProductModelDescriptionListQuery? _sentQuery;

    public ReadProductModelDescriptionsControllerTests()
    {
        _sut = new ReadProductModelDescriptionsController(_mockMediator.Object);
    }

    [Fact]
    public void Constructor_rejects_a_null_mediator()
    {
        ((Action)(() => _ = new ReadProductModelDescriptionsController(null!)))
            .Should().Throw<ArgumentNullException>().WithParameterName("mediator");
    }

    [Fact]
    public void Controller_has_authorize_attribute()
    {
        typeof(ReadProductModelDescriptionsController)
            .IsDefined(typeof(AuthorizeAttribute), true)
            .Should().BeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task GetDescriptionsAsync_returns_bad_request_for_an_id_that_is_not_positive(int id)
    {
        var result = await _sut.GetDescriptionsAsync(id, null, TestContext.Current.CancellationToken);

        result.Should().BeOfType<BadRequestObjectResult>()
            .Which.Value.Should().Be("A valid product model id must be specified.");
        _mockMediator.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetDescriptionsAsync_returns_ok_with_the_descriptions()
    {
        IReadOnlyList<ProductModelDescriptionModel> descriptions =
            [new() { Culture = "fr", Description = "Gilet classique" }];
        SetupDescriptions(descriptions);

        var result = await _sut.GetDescriptionsAsync(1, null, TestContext.Current.CancellationToken);

        result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeSameAs(descriptions);
        _sentQuery.Should().BeEquivalentTo(new { ProductModelId = 1, Culture = (string?)null });
    }

    [Theory]
    [InlineData(" ZH-CHT ", "zh-cht")]
    [InlineData("fr    ", "fr")]
    public async Task GetDescriptionsAsync_trims_and_lowercases_the_culture(string culture, string expected)
    {
        SetupDescriptions([]);

        await _sut.GetDescriptionsAsync(1, culture, TestContext.Current.CancellationToken);

        _sentQuery!.Culture.Should().Be(expected);
    }

    private void SetupDescriptions(IReadOnlyList<ProductModelDescriptionModel> descriptions) =>
        _mockMediator.Setup(x => x.Send(It.IsAny<ReadProductModelDescriptionListQuery>(), It.IsAny<CancellationToken>()))
            .Callback<IRequest<IReadOnlyList<ProductModelDescriptionModel>>, CancellationToken>(
                (query, _) => _sentQuery = (ReadProductModelDescriptionListQuery)query)
            .ReturnsAsync(descriptions);
}
