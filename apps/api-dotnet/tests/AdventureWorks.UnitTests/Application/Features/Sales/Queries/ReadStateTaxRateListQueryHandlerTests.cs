using AdventureWorks.Application.Features.Sales.Queries;
using AdventureWorks.Application.Features.Sales.Services;
using AdventureWorks.Models.Features.Sales;

namespace AdventureWorks.UnitTests.Application.Features.Sales.Queries;

[ExcludeFromCodeCoverage]
public sealed class ReadStateTaxRateListQueryHandlerTests
{
    private readonly Mock<IStateTaxRateService> _mockService = new();
    private readonly ReadStateTaxRateListQueryHandler _sut;

    public ReadStateTaxRateListQueryHandlerTests()
    {
        _sut = new ReadStateTaxRateListQueryHandler(_mockService.Object);
    }

    [Fact]
    public async Task Handle_returns_the_state_rates()
    {
        var expected = new StateTaxRatesModel { StateProvinceId = 57 };
        _mockService
            .Setup(x => x.GetTaxRatesAsync(57, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var result = await _sut.Handle(
            new ReadStateTaxRateListQuery { StateProvinceId = 57 }, TestContext.Current.CancellationToken);

        result.Should().BeSameAs(expected);
    }

    [Fact]
    public async Task Handle_throws_not_found_for_an_unknown_state()
    {
        var act = () => _sut.Handle(
            new ReadStateTaxRateListQuery { StateProvinceId = 9999999 }, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<KeyNotFoundException>().WithMessage("*9999999*");
    }
}
