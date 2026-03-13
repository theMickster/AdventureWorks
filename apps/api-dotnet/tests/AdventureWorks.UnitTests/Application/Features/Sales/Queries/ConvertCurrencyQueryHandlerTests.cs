using AdventureWorks.Application.Features.Sales.Queries;
using AdventureWorks.Application.Features.Sales.Services;
using AdventureWorks.Models.Features.Sales;
using FluentValidation;

namespace AdventureWorks.UnitTests.Application.Features.Sales.Queries;

[ExcludeFromCodeCoverage]
public sealed class ConvertCurrencyQueryHandlerTests
{
    private readonly Mock<ICurrencyConversionService> _mockService = new();
    private readonly ConvertCurrencyQueryHandler _sut;

    public ConvertCurrencyQueryHandlerTests()
    {
        _sut = new ConvertCurrencyQueryHandler(_mockService.Object, new InlineValidator<ConvertCurrencyQuery>());
    }

    [Fact]
    public async Task Handle_converts_at_the_requested_date()
    {
        var expected = new CurrencyConversionModel { ConvertedAmount = 99.62m };
        var date = new DateOnly(2014, 5, 31);
        _mockService
            .Setup(x => x.ConvertAsync(100m, "USD", "EUR", date, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var result = await _sut.Handle(Query(date), TestContext.Current.CancellationToken);

        result.Should().BeSameAs(expected);
    }

    [Fact]
    public async Task Handle_without_a_date_converts_at_today_in_utc()
    {
        var before = DateOnly.FromDateTime(DateTime.UtcNow);
        DateOnly used = default;
        _mockService
            .Setup(x => x.ConvertAsync(100m, "USD", "EUR", It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .Callback<decimal, string, string, DateOnly, CancellationToken>((_, _, _, date, _) => used = date)
            .ReturnsAsync(new CurrencyConversionModel());

        await _sut.Handle(Query(null), TestContext.Current.CancellationToken);

        used.Should().BeOnOrAfter(before).And.BeOnOrBefore(DateOnly.FromDateTime(DateTime.UtcNow));
    }

    [Fact]
    public async Task Handle_throws_not_found_when_there_is_no_rate()
    {
        var act = () => _sut.Handle(Query(new DateOnly(2010, 1, 1)), TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("No rate was found from USD to EUR on or before 2010-01-01.");
    }

    private static ConvertCurrencyQuery Query(DateOnly? date) =>
        new() { Amount = 100m, From = "USD", To = "EUR", Date = date };
}
