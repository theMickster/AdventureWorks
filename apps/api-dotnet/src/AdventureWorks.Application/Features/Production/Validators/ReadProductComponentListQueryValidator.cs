using AdventureWorks.Application.Features.Production.Queries;
using FluentValidation;

namespace AdventureWorks.Application.Features.Production.Validators;

/// <summary>
/// Validator for ReadProductComponentListQuery.
/// </summary>
public sealed class ReadProductComponentListQueryValidator : AbstractValidator<ReadProductComponentListQuery>
{
    private static readonly string DepthMessage =
        $"Depth must be between 1 and {ReadProductComponentListQuery.MaxDepth}";

    public ReadProductComponentListQueryValidator()
    {
        RuleFor(x => x.Depth)
            .InclusiveBetween(1, ReadProductComponentListQuery.MaxDepth)
            .WithErrorCode("Rule-01")
            .WithMessage(DepthMessage);
    }
}
