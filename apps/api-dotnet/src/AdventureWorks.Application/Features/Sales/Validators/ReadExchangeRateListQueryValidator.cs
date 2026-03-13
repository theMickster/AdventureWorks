using AdventureWorks.Application.Features.Sales.Queries;
using AdventureWorks.Application.PersistenceContracts.Repositories;
using FluentValidation;

namespace AdventureWorks.Application.Features.Sales.Validators;

/// <summary>
/// Validator for <see cref="ReadExchangeRateListQuery"/>.
/// </summary>
public sealed class ReadExchangeRateListQueryValidator : AbstractValidator<ReadExchangeRateListQuery>
{
    public ReadExchangeRateListQueryValidator(ICurrencyRepository currencyRepository)
    {
        ArgumentNullException.ThrowIfNull(currencyRepository);

        RuleFor(x => x.Parameters.From)
            .MustBeKnownCurrency(currencyRepository)
            .OverridePropertyName("from")
            .WithErrorCode("Rule-01")
            .WithMessage(MessageFrom);

        RuleFor(x => x.Parameters.To)
            .MustBeKnownCurrency(currencyRepository)
            .OverridePropertyName("to")
            .WithErrorCode("Rule-02")
            .WithMessage(MessageTo);

        RuleFor(x => x.Parameters.StartDate)
            .LessThanOrEqualTo(x => x.Parameters.EndDate)
            .When(x => x.Parameters.StartDate.HasValue && x.Parameters.EndDate.HasValue)
            .OverridePropertyName("startDate")
            .WithErrorCode("Rule-03")
            .WithMessage(MessageDateRange);
    }

    public static string MessageFrom => "From must be a known currency code.";
    public static string MessageTo => "To must be a known currency code.";
    public static string MessageDateRange => "StartDate must be on or before EndDate.";
}
