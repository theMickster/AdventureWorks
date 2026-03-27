using AdventureWorks.Models.Features.Sales;
using FluentValidation;

namespace AdventureWorks.Application.Features.Sales.Validators;

/// <summary>
/// Validates the shape of a <see cref="SalesOrderQuoteRequestModel"/>. The rules that need data,
/// such as whether a product can be ordered, belong to <c>OrderPricingService</c>.
/// </summary>
public sealed class SalesOrderQuoteRequestValidator : AbstractValidator<SalesOrderQuoteRequestModel>
{
    /// <summary>
    /// Each line costs a database query, so the number of lines in one request is limited.
    /// </summary>
    public const int MaxLines = 100;

    public SalesOrderQuoteRequestValidator()
    {
        RuleFor(x => x.CustomerId)
            .GreaterThan(0)
            .WithErrorCode("Rule-01")
            .WithMessage(MessageCustomerId);

        RuleFor(x => x.Lines)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode("Rule-02")
            .WithMessage(MessageLinesRequired)
            .Must(lines => lines.Count <= MaxLines)
            .WithErrorCode("Rule-03")
            .WithMessage(MessageTooManyLines);

        // An oversized request is not checked line by line, so it cannot produce an oversized response.
        RuleForEach(x => x.Lines)
            .NotNull()
            .WithErrorCode("Rule-04")
            .WithMessage(MessageLineRequired)
            .ChildRules(line =>
            {
                line.RuleFor(x => x.ProductId)
                    .GreaterThan(0)
                    .WithErrorCode("Rule-05")
                    .WithMessage(MessageProductId);

                // SalesOrderDetail.OrderQty is a smallint.
                line.RuleFor(x => x.Quantity)
                    .InclusiveBetween(1, short.MaxValue)
                    .WithErrorCode("Rule-06")
                    .WithMessage(MessageQuantity);
            })
            .When(x => x.Lines is { Count: <= MaxLines });
    }

    public static string MessageCustomerId => "CustomerId must be greater than 0.";
    public static string MessageLinesRequired => "At least one line is required.";
    public static string MessageTooManyLines => $"A quote can have at most {MaxLines} lines.";
    public static string MessageLineRequired => "A line cannot be null.";
    public static string MessageProductId => "ProductId must be greater than 0.";
    public static string MessageQuantity => $"Quantity must be from 1 to {short.MaxValue}.";
}
