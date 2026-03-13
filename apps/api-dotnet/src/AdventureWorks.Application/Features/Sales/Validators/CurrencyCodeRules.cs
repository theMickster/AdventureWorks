using AdventureWorks.Application.PersistenceContracts.Repositories;
using FluentValidation;

namespace AdventureWorks.Application.Features.Sales.Validators;

/// <summary>
/// Rules shared by the queries that take currency codes.
/// </summary>
internal static class CurrencyCodeRules
{
    /// <summary>
    /// Requires a code that is in the currency list.
    /// </summary>
    public static IRuleBuilderOptions<T, string?> MustBeKnownCurrency<T>(
        this IRuleBuilder<T, string?> ruleBuilder,
        ICurrencyRepository currencyRepository) =>
        ruleBuilder.MustAsync(async (code, cancellationToken) =>
            !string.IsNullOrWhiteSpace(code)
            && await currencyRepository.GetByIdAsync(code, cancellationToken) is not null);
}
