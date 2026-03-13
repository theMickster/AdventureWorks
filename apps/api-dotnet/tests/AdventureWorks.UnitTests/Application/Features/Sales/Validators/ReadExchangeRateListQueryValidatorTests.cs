using AdventureWorks.Application.Features.Sales.Queries;
using AdventureWorks.Application.Features.Sales.Validators;
using AdventureWorks.Application.PersistenceContracts.Repositories;
using AdventureWorks.Common.Filtering;
using AdventureWorks.Domain.Entities.Sales;

namespace AdventureWorks.UnitTests.Application.Features.Sales.Validators;

[ExcludeFromCodeCoverage]
public sealed class ReadExchangeRateListQueryValidatorTests
{
    private readonly ReadExchangeRateListQueryValidator _sut;

    public ReadExchangeRateListQueryValidatorTests()
    {
        var repository = new Mock<ICurrencyRepository>();
        foreach (var code in new[] { "USD", "EUR" })
        {
            repository
                .Setup(x => x.GetByIdAsync(code, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Currency { CurrencyCode = code });
        }

        _sut = new ReadExchangeRateListQueryValidator(repository.Object);
    }

    [Theory]
    [InlineData("USD", "EUR")]
    [InlineData("EUR", "USD")]
    public async Task Validation_succeeds_for_known_currencies(string from, string to)
    {
        var result = await ValidateAsync(new ExchangeRateParameter { From = from, To = to });

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(null, "EUR", "from", "Rule-01")]
    [InlineData("XXX", "EUR", "from", "Rule-01")]
    [InlineData("USD", "", "to", "Rule-02")]
    [InlineData("USD", "XXX", "to", "Rule-02")]
    public async Task Validation_fails_for_a_missing_or_unknown_currency(
        string? from, string? to, string property, string errorCode)
    {
        var result = await ValidateAsync(new ExchangeRateParameter { From = from, To = to });

        result.Errors.Should().ContainSingle()
            .Which.Should().BeEquivalentTo(new { PropertyName = property, ErrorCode = errorCode });
    }

    [Fact]
    public async Task Validation_fails_when_the_dates_are_reversed()
    {
        var result = await ValidateAsync(new ExchangeRateParameter
        {
            From = "USD",
            To = "EUR",
            StartDate = new DateOnly(2013, 2, 1),
            EndDate = new DateOnly(2013, 1, 1)
        });

        result.Errors.Should().ContainSingle().Which.ErrorCode.Should().Be("Rule-03");
    }

    private Task<FluentValidation.Results.ValidationResult> ValidateAsync(ExchangeRateParameter parameters) =>
        _sut.ValidateAsync(
            new ReadExchangeRateListQuery { Parameters = parameters }, TestContext.Current.CancellationToken);
}
