using AdventureWorks.Application.Features.Sales.Queries;
using AdventureWorks.Application.Features.Sales.Validators;
using AdventureWorks.Application.PersistenceContracts.Repositories;
using AdventureWorks.Common.Constants;
using AdventureWorks.Domain.Entities.Sales;

namespace AdventureWorks.UnitTests.Application.Features.Sales.Validators;

[ExcludeFromCodeCoverage]
public sealed class ConvertCurrencyQueryValidatorTests
{
    private readonly ConvertCurrencyQueryValidator _sut;

    public ConvertCurrencyQueryValidatorTests()
    {
        var repository = new Mock<ICurrencyRepository>();
        foreach (var code in new[] { "USD", "EUR", "GBP" })
        {
            repository
                .Setup(x => x.GetByIdAsync(code, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Currency { CurrencyCode = code });
        }

        _sut = new ConvertCurrencyQueryValidator(repository.Object);
    }

    [Theory]
    [InlineData("USD", "EUR")]
    [InlineData("EUR", "USD")]
    [InlineData("EUR", "EUR")]
    public async Task Validation_succeeds_when_a_side_is_usd_or_both_match(string from, string to)
    {
        var result = await ValidateAsync(100m, from, to);

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(922337203685477)]
    public async Task Validation_succeeds_within_the_amount_range(long amount)
    {
        var result = await ValidateAsync(amount, "USD", "EUR");

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task Validation_fails_without_an_amount()
    {
        var result = await ValidateAsync(null, "USD", "EUR");

        result.Errors.Should().ContainSingle()
            .Which.Should().BeEquivalentTo(new { PropertyName = "amount", ErrorCode = "Rule-01" });
    }

    [Fact]
    public async Task Validation_fails_for_a_negative_amount()
    {
        var result = await ValidateAsync(-0.01m, "USD", "EUR");

        result.Errors.Should().ContainSingle().Which.ErrorCode.Should().Be("Rule-02");
    }

    [Fact]
    public async Task Validation_fails_for_an_amount_above_the_money_maximum()
    {
        var result = await ValidateAsync(CurrencyConstants.MaxAmount + 0.0001m, "USD", "EUR");

        result.Errors.Should().ContainSingle().Which.ErrorCode.Should().Be("Rule-02");
    }

    [Theory]
    [InlineData(null, "USD", "Rule-03")]
    [InlineData("USD", null, "Rule-04")]
    public async Task Validation_fails_for_a_missing_currency(string? from, string? to, string errorCode)
    {
        var result = await ValidateAsync(100m, from, to);

        result.Errors.Should().ContainSingle().Which.ErrorCode.Should().Be(errorCode);
    }

    [Fact]
    public async Task Validation_fails_when_neither_currency_is_usd()
    {
        var result = await ValidateAsync(100m, "EUR", "GBP");

        result.Errors.Should().ContainSingle()
            .Which.Should().BeEquivalentTo(new { PropertyName = "to", ErrorCode = "Rule-05" });
    }

    private Task<FluentValidation.Results.ValidationResult> ValidateAsync(decimal? amount, string? from, string? to) =>
        _sut.ValidateAsync(
            new ConvertCurrencyQuery { Amount = amount, From = from, To = to },
            TestContext.Current.CancellationToken);
}
