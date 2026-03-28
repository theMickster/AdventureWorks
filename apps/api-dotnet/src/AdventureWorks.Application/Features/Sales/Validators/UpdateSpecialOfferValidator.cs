using AdventureWorks.Models.Features.Sales;
using FluentValidation;

namespace AdventureWorks.Application.Features.Sales.Validators;

public sealed class UpdateSpecialOfferValidator : SpecialOfferBaseModelValidator<SpecialOfferUpdateModel>
{
    public UpdateSpecialOfferValidator()
    {
        RuleFor(a => a.Id)
            .GreaterThan(0)
            .WithErrorCode("Rule-00").WithMessage(MessageSpecialOfferIdInvalid);
    }

    public static string MessageSpecialOfferIdInvalid => "Special offer id must be greater than zero";
}
