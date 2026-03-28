using AdventureWorks.Common.Constants;
using AdventureWorks.Models.Features.Sales;
using FluentValidation;

namespace AdventureWorks.Application.Features.Sales.Validators;

public class SpecialOfferBaseModelValidator<T> : AbstractValidator<T> where T : SpecialOfferBaseModel
{
    // The lengths, the scale and the earliest date are the limits of the columns in Sales.SpecialOffer.
    private const int MaxDescriptionLength = 255;
    private const int MaxTypeLength = 50;
    private const int DiscountDecimalPlaces = 4;

    private static readonly DateTime EarliestDate = new(1753, 1, 1);

    private static readonly HashSet<string?> ValidCategories =
        [SpecialOfferConstants.ResellerCategory, SpecialOfferConstants.CustomerCategory];

    public SpecialOfferBaseModelValidator()
    {
        RuleFor(a => a.Description)
            .NotEmpty()
            .WithErrorCode("Rule-01").WithMessage(MessageDescriptionEmpty)
            .MaximumLength(MaxDescriptionLength)
            .WithErrorCode("Rule-02").WithMessage(MessageDescriptionLength);

        RuleFor(a => a.DiscountPct)
            .InclusiveBetween(0m, 1m)
            .WithErrorCode("Rule-03").WithMessage(MessageDiscountPctRange)
            .Must(discount => decimal.Round(discount, DiscountDecimalPlaces) == discount)
            .WithErrorCode("Rule-04").WithMessage(MessageDiscountPctScale);

        RuleFor(a => a.Type)
            .NotEmpty()
            .WithErrorCode("Rule-05").WithMessage(MessageTypeEmpty)
            .MaximumLength(MaxTypeLength)
            .WithErrorCode("Rule-06").WithMessage(MessageTypeLength);

        RuleFor(a => a.Category)
            .Must(ValidCategories.Contains)
            .WithErrorCode("Rule-07").WithMessage(MessageCategoryInvalid);

        // A date missing from the request arrives as 0001-01-01, so this rule rejects that too.
        RuleFor(a => a.StartDate)
            .GreaterThanOrEqualTo(EarliestDate)
            .WithErrorCode("Rule-08").WithMessage(MessageStartDateInvalid);

        RuleFor(a => a.EndDate)
            .GreaterThanOrEqualTo(a => a.StartDate)
            .WithErrorCode("Rule-09").WithMessage(MessageEndDateInvalid);

        RuleFor(a => a.MinQty)
            .GreaterThanOrEqualTo(0)
            .WithErrorCode("Rule-10").WithMessage(MessageMinQtyInvalid);

        RuleFor(a => a.MaxQty)
            .GreaterThanOrEqualTo(a => a.MinQty)
            .When(a => a.MaxQty.HasValue)
            .WithErrorCode("Rule-11").WithMessage(MessageMaxQtyInvalid);
    }

    public static string MessageDescriptionEmpty => "Description cannot be null, empty, or whitespace";

    public static string MessageDescriptionLength => "Description cannot be greater than 255 characters";

    public static string MessageDiscountPctRange => "Discount must be from 0 to 1";

    public static string MessageDiscountPctScale => "Discount cannot have more than 4 decimal places";

    public static string MessageTypeEmpty => "Type cannot be null, empty, or whitespace";

    public static string MessageTypeLength => "Type cannot be greater than 50 characters";

    public static string MessageCategoryInvalid => "Category must be Reseller or Customer";

    public static string MessageStartDateInvalid => "Start date is required and cannot be before 1753-01-01";

    public static string MessageEndDateInvalid => "End date cannot be before start date";

    public static string MessageMinQtyInvalid => "Minimum quantity must be 0 or more";

    public static string MessageMaxQtyInvalid => "Maximum quantity cannot be less than minimum quantity";
}
