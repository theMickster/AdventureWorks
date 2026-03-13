using AdventureWorks.API.Controllers.v1.StateProvince;
using AdventureWorks.Application.Features.Sales.Queries;
using AdventureWorks.Models.Features.Sales;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace AdventureWorks.UnitTests.API.Controllers.v1.StateProvince;

[ExcludeFromCodeCoverage]
public sealed class ReadStateTaxRateControllerTests
{
    private readonly Mock<IMediator> _mockMediator = new();
    private readonly ReadStateTaxRateController _sut;

    public ReadStateTaxRateControllerTests()
    {
        _sut = new ReadStateTaxRateController(_mockMediator.Object);
    }

    [Fact]
    public async Task GetTaxRatesAsync_returns_the_state_rates()
    {
        var expected = new StateTaxRatesModel { StateProvinceId = 57 };
        _mockMediator
            .Setup(x => x.Send(
                It.Is<ReadStateTaxRateListQuery>(q => q.StateProvinceId == 57), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var result = await _sut.GetTaxRatesAsync(57, TestContext.Current.CancellationToken);

        result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeSameAs(expected);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task GetTaxRatesAsync_non_positive_id_returns_bad_request(int id)
    {
        var result = await _sut.GetTaxRatesAsync(id, TestContext.Current.CancellationToken);

        result.Should().BeOfType<BadRequestObjectResult>();
    }
}
