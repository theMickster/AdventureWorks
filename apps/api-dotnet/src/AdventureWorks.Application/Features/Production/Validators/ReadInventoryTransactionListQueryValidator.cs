using AdventureWorks.Application.Features.Production.Queries;
using FluentValidation;

namespace AdventureWorks.Application.Features.Production.Validators;

/// <summary>
/// Validator for <see cref="ReadInventoryTransactionListQuery"/>.
/// </summary>
public sealed class ReadInventoryTransactionListQueryValidator : AbstractValidator<ReadInventoryTransactionListQuery>
{
    private static readonly HashSet<string?> ValidTransactionTypes = ["P", "S", "W", null];

    public ReadInventoryTransactionListQueryValidator()
    {
        RuleFor(x => x.SearchModel.TransactionType)
            .Must(ValidTransactionTypes.Contains)
            .WithErrorCode("Rule-01")
            .WithMessage(MessageTransactionType);

        RuleFor(x => x.SearchModel.StartDate)
            .LessThanOrEqualTo(x => x.SearchModel.EndDate)
            .When(x => x.SearchModel.StartDate.HasValue && x.SearchModel.EndDate.HasValue)
            .WithErrorCode("Rule-02")
            .WithMessage(MessageDateRange);

        RuleFor(x => x.SearchModel.ProductId)
            .GreaterThan(0)
            .WithErrorCode("Rule-03")
            .WithMessage(MessageProductId);

        RuleFor(x => x.Cursor)
            .GreaterThan(0)
            .WithErrorCode("Rule-04")
            .WithMessage(MessageCursor);
    }

    public static string MessageTransactionType => "Type must be P (purchase order), S (sales order) or W (work order).";
    public static string MessageDateRange => "StartDate must be less than or equal to EndDate.";
    public static string MessageProductId => "ProductId must be greater than 0.";
    public static string MessageCursor => "Cursor must be greater than 0.";
}
