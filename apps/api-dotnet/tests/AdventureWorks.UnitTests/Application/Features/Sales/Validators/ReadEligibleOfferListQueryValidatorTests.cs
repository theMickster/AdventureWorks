using AdventureWorks.Application.Features.Sales.Queries;
using AdventureWorks.Application.Features.Sales.Validators;
using FluentValidation.TestHelper;

namespace AdventureWorks.UnitTests.Application.Features.Sales.Validators;

[ExcludeFromCodeCoverage]
public sealed class ReadEligibleOfferListQueryValidatorTests
{
    private readonly ReadEligibleOfferListQueryValidator _sut = new();

    [Theory]
    [InlineData(1)]
    [InlineData(int.MaxValue)]
    public void Validator_accepts_a_positive_quantity(int quantity)
    {
        _sut.TestValidate(Query(quantity: quantity)).ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validator_rejects_a_product_id_that_is_not_positive(int productId)
    {
        _sut.TestValidate(Query(productId: productId))
            .ShouldHaveValidationErrorFor(x => x.ProductId)
            .WithErrorCode("Rule-01")
            .WithErrorMessage(ReadEligibleOfferListQueryValidator.MessageProductId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validator_rejects_a_quantity_that_is_not_positive(int quantity)
    {
        _sut.TestValidate(Query(quantity: quantity))
            .ShouldHaveValidationErrorFor(x => x.Quantity)
            .WithErrorCode("Rule-02")
            .WithErrorMessage(ReadEligibleOfferListQueryValidator.MessageQuantity);
    }

    private static ReadEligibleOfferListQuery Query(int productId = 707, int quantity = 1) =>
        new() { ProductId = productId, Quantity = quantity };
}
