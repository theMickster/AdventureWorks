using AdventureWorks.Application.Features.Sales.Queries;
using FluentValidation;

namespace AdventureWorks.Application.Features.Sales.Validators;

/// <summary>
/// Validator for <see cref="ReadEligibleOfferListQuery"/>.
/// </summary>
public sealed class ReadEligibleOfferListQueryValidator : AbstractValidator<ReadEligibleOfferListQuery>
{
    public ReadEligibleOfferListQueryValidator()
    {
        RuleFor(x => x.ProductId)
            .GreaterThan(0)
            .WithErrorCode("Rule-01")
            .WithMessage(MessageProductId);

        RuleFor(x => x.Quantity)
            .GreaterThan(0)
            .WithErrorCode("Rule-02")
            .WithMessage(MessageQuantity);
    }

    public static string MessageProductId => "ProductId must be greater than 0.";
    public static string MessageQuantity => "Quantity must be greater than 0.";
}
