using AdventureWorks.Application.Features.Sales.Validators;
using AdventureWorks.Models.Features.Sales;
using FluentValidation.TestHelper;
using System.Globalization;

namespace AdventureWorks.UnitTests.Application.Features.Sales.Validators;

[ExcludeFromCodeCoverage]
public sealed class CreateSpecialOfferValidatorTests : UnitTestBase
{
    private readonly CreateSpecialOfferValidator _sut = new();

    [Fact]
    public async Task Validator_accepts_a_valid_offer()
    {
        var result = await ValidateAsync(ValidModel());

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task Validator_rejects_an_empty_description(string? description)
    {
        var model = ValidModel();
        model.Description = description!;

        var result = await ValidateAsync(model);

        result.ShouldHaveValidationErrorFor(x => x.Description).WithErrorCode("Rule-01");
    }

    [Theory]
    [InlineData(255, true)]
    [InlineData(256, false)]
    public async Task Validator_limits_the_description_length(int length, bool isValid)
    {
        var model = ValidModel();
        model.Description = new string('a', length);

        var result = await ValidateAsync(model);

        result.IsValid.Should().Be(isValid);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("0.125")]
    [InlineData("0.0375")]
    [InlineData("0.50000")]
    [InlineData("1")]
    public async Task Validator_accepts_a_discount_from_0_to_1(string discount)
    {
        var model = ValidModel();
        model.DiscountPct = decimal.Parse(discount, CultureInfo.InvariantCulture);

        var result = await ValidateAsync(model);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("-0.01", "Rule-03")]
    [InlineData("1.01", "Rule-03")]
    [InlineData("15", "Rule-03")]
    [InlineData("0.12345", "Rule-04")]
    public async Task Validator_rejects_a_discount_outside_its_limits(string discount, string errorCode)
    {
        var model = ValidModel();
        model.DiscountPct = decimal.Parse(discount, CultureInfo.InvariantCulture);

        var result = await ValidateAsync(model);

        result.ShouldHaveValidationErrorFor(x => x.DiscountPct).WithErrorCode(errorCode).Only();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task Validator_rejects_an_empty_type(string? type)
    {
        var model = ValidModel();
        model.Type = type!;

        var result = await ValidateAsync(model);

        result.ShouldHaveValidationErrorFor(x => x.Type).WithErrorCode("Rule-05");
    }

    [Theory]
    [InlineData(50, true)]
    [InlineData(51, false)]
    public async Task Validator_limits_the_type_length(int length, bool isValid)
    {
        var model = ValidModel();
        model.Type = new string('a', length);

        var result = await ValidateAsync(model);

        result.IsValid.Should().Be(isValid);
    }

    [Theory]
    [InlineData("Reseller")]
    [InlineData("Customer")]
    public async Task Validator_accepts_the_categories_the_order_quote_uses(string category)
    {
        var model = ValidModel();
        model.Category = category;

        var result = await ValidateAsync(model);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("reseller")]
    [InlineData("No Discount")]
    [InlineData("")]
    [InlineData(null)]
    public async Task Validator_rejects_any_other_category(string? category)
    {
        var model = ValidModel();
        model.Category = category!;

        var result = await ValidateAsync(model);

        result.ShouldHaveValidationErrorFor(x => x.Category).WithErrorCode("Rule-07");
    }

    [Fact]
    public async Task Validator_rejects_a_missing_start_date()
    {
        var model = ValidModel();
        model.StartDate = default;

        var result = await ValidateAsync(model);

        result.ShouldHaveValidationErrorFor(x => x.StartDate).WithErrorCode("Rule-08");
    }

    [Fact]
    public async Task Validator_accepts_the_earliest_date_the_column_holds()
    {
        var model = ValidModel();
        model.StartDate = new DateTime(1753, 1, 1);

        var result = await ValidateAsync(model);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task Validator_accepts_an_offer_that_ends_on_its_start_date()
    {
        var model = ValidModel();
        model.EndDate = model.StartDate;

        var result = await ValidateAsync(model);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task Validator_rejects_an_end_date_before_the_start_date()
    {
        var model = ValidModel();
        model.EndDate = model.StartDate.AddDays(-1);

        var result = await ValidateAsync(model);

        result.ShouldHaveValidationErrorFor(x => x.EndDate).WithErrorCode("Rule-09");
    }

    [Fact]
    public async Task Validator_rejects_a_negative_minimum_quantity()
    {
        var model = ValidModel();
        model.MinQty = -1;

        var result = await ValidateAsync(model);

        result.ShouldHaveValidationErrorFor(x => x.MinQty).WithErrorCode("Rule-10");
    }

    [Theory]
    [InlineData(0, null)]
    [InlineData(5, 5)]
    [InlineData(5, 6)]
    public async Task Validator_accepts_no_maximum_or_one_at_least_the_minimum(int minQty, int? maxQty)
    {
        var model = ValidModel();
        model.MinQty = minQty;
        model.MaxQty = maxQty;

        var result = await ValidateAsync(model);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task Validator_rejects_a_maximum_below_the_minimum()
    {
        var model = ValidModel();
        model.MinQty = 5;
        model.MaxQty = 4;

        var result = await ValidateAsync(model);

        result.ShouldHaveValidationErrorFor(x => x.MaxQty).WithErrorCode("Rule-11");
    }

    private Task<TestValidationResult<SpecialOfferCreateModel>> ValidateAsync(SpecialOfferCreateModel model) =>
        _sut.TestValidateAsync(model, cancellationToken: TestContext.Current.CancellationToken);

    private static SpecialOfferCreateModel ValidModel() => new()
    {
        Description = "Spring Sale",
        DiscountPct = 0.15m,
        Type = "Seasonal Discount",
        Category = "Customer",
        StartDate = new DateTime(2027, 3, 1),
        EndDate = new DateTime(2027, 3, 31),
        MinQty = 0,
        MaxQty = null
    };
}
