using AdventureWorks.Application.Features.Sales.Queries;
using AdventureWorks.Application.Features.Sales.Services;
using AdventureWorks.Application.Features.Sales.Validators;
using AdventureWorks.Models.Features.Sales;
using FluentValidation;

namespace AdventureWorks.UnitTests.Application.Features.Sales.Queries;

[ExcludeFromCodeCoverage]
public sealed class ReadSalesOrderQuoteQueryHandlerTests
{
    private readonly Mock<IOrderPricingService> _mockPricingService = new();
    private readonly ReadSalesOrderQuoteQueryHandler _sut;

    public ReadSalesOrderQuoteQueryHandlerTests()
    {
        _sut = new ReadSalesOrderQuoteQueryHandler(
            _mockPricingService.Object, new SalesOrderQuoteRequestValidator());
    }

    [Fact]
    public void Constructor_rejects_null_dependencies()
    {
        using (new AssertionScope())
        {
            ((Action)(() => _ = new ReadSalesOrderQuoteQueryHandler(null!, new SalesOrderQuoteRequestValidator())))
                .Should().Throw<ArgumentNullException>().WithParameterName("pricingService");
            ((Action)(() => _ = new ReadSalesOrderQuoteQueryHandler(_mockPricingService.Object, null!)))
                .Should().Throw<ArgumentNullException>().WithParameterName("validator");
        }
    }

    [Fact]
    public async Task Handle_prices_the_lines_as_of_today_in_utc()
    {
        var model = new SalesOrderQuoteRequestModel
        {
            CustomerId = 11000,
            Lines = [new() { ProductId = 782, Quantity = 1 }]
        };
        var expected = new SalesOrderQuoteModel { CustomerId = 11000 };
        _mockPricingService
            .Setup(x => x.PriceAsync(
                11000, model.Lines, It.IsAny<DateOnly>(), TestContext.Current.CancellationToken))
            .ReturnsAsync(expected);
        var before = DateOnly.FromDateTime(DateTime.UtcNow);

        var result = await _sut.Handle(
            new ReadSalesOrderQuoteQuery { Model = model }, TestContext.Current.CancellationToken);

        var after = DateOnly.FromDateTime(DateTime.UtcNow);
        result.Should().BeSameAs(expected);
        _mockPricingService.Verify(x => x.PriceAsync(
            11000,
            model.Lines,
            It.Is<DateOnly>(date => date == before || date == after),
            TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Handle_rejects_an_invalid_request_before_pricing()
    {
        var act = () => _sut.Handle(
            new ReadSalesOrderQuoteQuery { Model = new SalesOrderQuoteRequestModel { CustomerId = 11000 } },
            TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<ValidationException>();
        _mockPricingService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_rejects_a_null_request()
    {
        var act = () => _sut.Handle(null!, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<ArgumentNullException>();
    }
}
