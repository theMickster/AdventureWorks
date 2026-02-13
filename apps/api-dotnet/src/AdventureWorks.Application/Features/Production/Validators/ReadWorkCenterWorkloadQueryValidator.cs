using AdventureWorks.Application.Features.Production.Queries;
using FluentValidation;

namespace AdventureWorks.Application.Features.Production.Validators;

/// <summary>
/// Validator for ReadWorkCenterWorkloadQuery.
/// </summary>
public sealed class ReadWorkCenterWorkloadQueryValidator : AbstractValidator<ReadWorkCenterWorkloadQuery>
{
    private const string DateRangeMessage = "StartDate must be less than or equal to EndDate";

    public ReadWorkCenterWorkloadQueryValidator()
    {
        RuleFor(x => x.StartDate)
            .LessThanOrEqualTo(x => x.EndDate)
            .When(x => x.StartDate.HasValue && x.EndDate.HasValue)
            .WithErrorCode("Rule-01")
            .WithMessage(DateRangeMessage);
    }
}
