using AdventureWorks.Application.Features.Sales.Queries;
using AdventureWorks.Application.PersistenceContracts.Repositories;
using AdventureWorks.Common.Constants;
using FluentValidation;

namespace AdventureWorks.Application.Features.Sales.Validators;

/// <summary>
/// Validator for <see cref="ConvertCurrencyQuery"/>.
/// </summary>
public sealed class ConvertCurrencyQueryValidator : AbstractValidator<ConvertCurrencyQuery>
{
    public ConvertCurrencyQueryValidator(ICurrencyRepository currencyRepository)
    {
        ArgumentNullException.ThrowIfNull(currencyRepository);

        RuleFor(x => x.Amount)
            .NotNull()
            .OverridePropertyName("amount")
            .WithErrorCode("Rule-01")
            .WithMessage(MessageAmountRequired);

        RuleFor(x => x.Amount)
            .InclusiveBetween(0m, CurrencyConstants.MaxAmount)
            .OverridePropertyName("amount")
            .WithErrorCode("Rule-02")
            .WithMessage(MessageAmountRange);

        RuleFor(x => x.From)
            .MustBeKnownCurrency(currencyRepository)
            .OverridePropertyName("from")
            .WithErrorCode("Rule-03")
            .WithMessage(MessageFrom);

        RuleFor(x => x.To)
            .MustBeKnownCurrency(currencyRepository)
            .OverridePropertyName("to")
            .WithErrorCode("Rule-04")
            .WithMessage(MessageTo);

        RuleFor(x => x.To)
            .Must((query, to) => IsSame(query.From, to)
                || IsSame(query.From, CurrencyConstants.Usd)
                || IsSame(to, CurrencyConstants.Usd))
            .When(x => !string.IsNullOrWhiteSpace(x.From) && !string.IsNullOrWhiteSpace(x.To))
            .OverridePropertyName("to")
            .WithErrorCode("Rule-05")
            .WithMessage(MessageUsdRequired);
    }

    public static string MessageAmountRequired => "Amount is required.";
    public static string MessageAmountRange => $"Amount must be between 0 and {CurrencyConstants.MaxAmount}.";
    public static string MessageFrom => "From must be a known currency code.";
    public static string MessageTo => "To must be a known currency code.";
    public static string MessageUsdRequired => "One of the currencies must be USD.";

    private static bool IsSame(string? first, string? second) =>
        string.Equals(first, second, StringComparison.OrdinalIgnoreCase);
}
