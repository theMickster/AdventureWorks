using AdventureWorks.Application.Features.Sales.Queries;
using AdventureWorks.Application.PersistenceContracts.Repositories.Sales;
using AdventureWorks.Common.Filtering;
using AdventureWorks.Models.Features.Sales;
using AdventureWorks.UnitTests.Setup.Fakes;
using FluentValidation;

namespace AdventureWorks.UnitTests.Application.Features.Sales.Queries;

[ExcludeFromCodeCoverage]
public sealed class ReadExchangeRateListQueryHandlerTests
{
    private readonly Mock<ICurrencyRateRepository> _mockRepository = new();

    private readonly ReadExchangeRateListQuery _query = new()
    {
        Parameters = new ExchangeRateParameter { From = "USD", To = "EUR", PageNumber = 2, PageSize = 1 }
    };

    [Fact]
    public async Task Handle_returns_the_page_with_its_totals()
    {
        _mockRepository
            .Setup(x => x.SearchRatesAsync(_query.Parameters, It.IsAny<CancellationToken>()))
            .ReturnsAsync(([new ExchangeRateModel { RateId = 7 }], 3));
        var sut = new ReadExchangeRateListQueryHandler(
            _mockRepository.Object, new InlineValidator<ReadExchangeRateListQuery>());

        var result = await sut.Handle(_query, TestContext.Current.CancellationToken);

        result.PageNumber.Should().Be(2);
        result.PageSize.Should().Be(1);
        result.TotalRecords.Should().Be(3);
        result.Results.Should().ContainSingle().Which.RateId.Should().Be(7);
    }

    [Fact]
    public async Task Handle_throws_when_validation_fails()
    {
        var sut = new ReadExchangeRateListQueryHandler(
            _mockRepository.Object,
            new FakeFailureValidator<ReadExchangeRateListQuery>("from", "Invalid currency"));

        var act = () => sut.Handle(_query, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<ValidationException>();
        _mockRepository.VerifyNoOtherCalls();
    }
}
