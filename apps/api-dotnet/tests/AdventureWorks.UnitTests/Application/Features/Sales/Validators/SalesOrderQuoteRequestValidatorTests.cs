using AdventureWorks.Application.Features.Sales.Validators;
using AdventureWorks.Models.Features.Sales;

namespace AdventureWorks.UnitTests.Application.Features.Sales.Validators;

[ExcludeFromCodeCoverage]
public sealed class SalesOrderQuoteRequestValidatorTests
{
    private readonly SalesOrderQuoteRequestValidator _sut = new();

    [Theory]
    [InlineData(1)]
    [InlineData(short.MaxValue)]
    public async Task Validate_accepts_a_quantity_the_order_column_can_hold(int quantity)
    {
        var result = await ValidateAsync(Request(1, Line(782, quantity)));

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Validate_rejects_a_customer_id_that_is_not_positive(int customerId)
    {
        var result = await ValidateAsync(Request(customerId, Line(782, 1)));

        result.Errors.Should().ContainSingle().Which.Should().BeEquivalentTo(
            new { ErrorCode = "Rule-01", PropertyName = "CustomerId" });
    }

    [Fact]
    public async Task Validate_rejects_a_request_with_no_lines()
    {
        var result = await ValidateAsync(Request(1));

        result.Errors.Should().ContainSingle().Which.ErrorCode.Should().Be("Rule-02");
    }

    [Fact]
    public async Task Validate_rejects_null_lines()
    {
        var result = await ValidateAsync(new SalesOrderQuoteRequestModel { CustomerId = 1, Lines = null! });

        result.Errors.Should().ContainSingle().Which.ErrorCode.Should().Be("Rule-02");
    }

    [Fact]
    public async Task Validate_accepts_the_most_lines_allowed()
    {
        var lines = Enumerable.Range(1, SalesOrderQuoteRequestValidator.MaxLines).Select(id => Line(id, 1));

        var result = await ValidateAsync(Request(1, [.. lines]));

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task Validate_rejects_too_many_lines_without_reporting_each_one()
    {
        var lines = Enumerable.Range(0, SalesOrderQuoteRequestValidator.MaxLines + 1).Select(_ => Line(0, 0));

        var result = await ValidateAsync(Request(1, [.. lines]));

        result.Errors.Should().ContainSingle().Which.ErrorCode.Should().Be("Rule-03");
    }

    [Fact]
    public async Task Validate_rejects_a_null_line()
    {
        var result = await ValidateAsync(Request(1, Line(782, 1), null!));

        result.Errors.Should().ContainSingle().Which.Should().BeEquivalentTo(
            new { ErrorCode = "Rule-04", PropertyName = "Lines[1]" });
    }

    [Theory]
    [InlineData(0, 1, "Rule-05", "Lines[0].ProductId")]
    [InlineData(-1, 1, "Rule-05", "Lines[0].ProductId")]
    [InlineData(782, 0, "Rule-06", "Lines[0].Quantity")]
    [InlineData(782, -1, "Rule-06", "Lines[0].Quantity")]
    [InlineData(782, short.MaxValue + 1, "Rule-06", "Lines[0].Quantity")]
    public async Task Validate_rejects_an_invalid_line(
        int productId, int quantity, string errorCode, string propertyName)
    {
        var result = await ValidateAsync(Request(1, Line(productId, quantity)));

        result.Errors.Should().ContainSingle().Which.Should().BeEquivalentTo(
            new { ErrorCode = errorCode, PropertyName = propertyName });
    }

    private Task<FluentValidation.Results.ValidationResult> ValidateAsync(SalesOrderQuoteRequestModel request) =>
        _sut.ValidateAsync(request, TestContext.Current.CancellationToken);

    private static SalesOrderQuoteRequestModel Request(
        int customerId, params SalesOrderQuoteLineRequestModel[] lines) =>
        new() { CustomerId = customerId, Lines = [.. lines] };

    private static SalesOrderQuoteLineRequestModel Line(int productId, int quantity) =>
        new() { ProductId = productId, Quantity = quantity };
}
