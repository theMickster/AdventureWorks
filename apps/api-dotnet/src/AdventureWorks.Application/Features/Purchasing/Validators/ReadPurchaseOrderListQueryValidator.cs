using AdventureWorks.Application.Features.Purchasing.Queries;
using AdventureWorks.Common.Constants;
using FluentValidation;

namespace AdventureWorks.Application.Features.Purchasing.Validators;

/// <summary>
/// Validator for <see cref="ReadPurchaseOrderListQuery"/>.
/// </summary>
public sealed class ReadPurchaseOrderListQueryValidator : AbstractValidator<ReadPurchaseOrderListQuery>
{
    private static readonly HashSet<string?> ValidReceiptStatuses =
    [
        PurchaseOrderReceiptStatusConstants.None,
        PurchaseOrderReceiptStatusConstants.Partial,
        PurchaseOrderReceiptStatusConstants.Complete,
        null
    ];

    public ReadPurchaseOrderListQueryValidator()
    {
        RuleFor(x => x.Parameters.Status)
            .InclusiveBetween((byte)1, (byte)4)
            .WithErrorCode("Rule-01")
            .WithMessage(MessageStatus);

        RuleFor(x => x.Parameters.ReceiptStatus)
            .Must(ValidReceiptStatuses.Contains)
            .WithErrorCode("Rule-02")
            .WithMessage(MessageReceiptStatus);

        RuleFor(x => x.Parameters.StartDate)
            .LessThanOrEqualTo(x => x.Parameters.EndDate)
            .When(x => x.Parameters.StartDate.HasValue && x.Parameters.EndDate.HasValue)
            .WithErrorCode("Rule-03")
            .WithMessage(MessageDateRange);

        RuleFor(x => x.Parameters.VendorId)
            .GreaterThan(0)
            .WithErrorCode("Rule-04")
            .WithMessage(MessageVendorId);
    }

    public static string MessageStatus => "Status must be between 1 and 4.";
    public static string MessageReceiptStatus => "ReceiptStatus must be none, partial or complete.";
    public static string MessageDateRange => "StartDate must be on or before EndDate.";
    public static string MessageVendorId => "VendorId must be greater than 0.";
}
