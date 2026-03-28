using AdventureWorks.Application.Features.Sales.Validators;
using AdventureWorks.Models.Features.Sales;
using FluentValidation.TestHelper;

namespace AdventureWorks.UnitTests.Application.Features.Sales.Validators;

[ExcludeFromCodeCoverage]
public sealed class UpdateSpecialOfferValidatorTests : UnitTestBase
{
    private readonly UpdateSpecialOfferValidator _sut = new();

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Validator_rejects_an_id_that_is_not_positive(int id)
    {
        var model = ValidModel(id);

        var result = await _sut.TestValidateAsync(model, cancellationToken: TestContext.Current.CancellationToken);

        result.ShouldHaveValidationErrorFor(x => x.Id).WithErrorCode("Rule-00");
    }

    [Fact]
    public async Task Validator_applies_the_shared_offer_rules()
    {
        var model = ValidModel(2);
        model.Category = "No Discount";

        var result = await _sut.TestValidateAsync(model, cancellationToken: TestContext.Current.CancellationToken);

        result.ShouldHaveValidationErrorFor(x => x.Category).WithErrorCode("Rule-07").Only();
    }

    private static SpecialOfferUpdateModel ValidModel(int id) => new()
    {
        Id = id,
        Description = "Spring Sale",
        DiscountPct = 0.15m,
        Type = "Seasonal Discount",
        Category = "Customer",
        StartDate = new DateTime(2027, 3, 1),
        EndDate = new DateTime(2027, 3, 31)
    };
}
