using AdventureWorks.Application.Features.Production.Queries;
using AdventureWorks.Common.Constants;
using FluentValidation;

namespace AdventureWorks.Application.Features.Production.Validators;

/// <summary>
/// Validator for <see cref="ReadProductPhotoQuery"/>.
/// </summary>
public sealed class ReadProductPhotoQueryValidator : AbstractValidator<ReadProductPhotoQuery>
{
    private static readonly HashSet<string> ValidSizes =
        [ProductPhotoSizeConstants.Thumbnail, ProductPhotoSizeConstants.Large];

    public ReadProductPhotoQueryValidator()
    {
        RuleFor(x => x.ProductId)
            .GreaterThan(0)
            .WithErrorCode("Rule-01")
            .WithMessage(MessageProductId);

        RuleFor(x => x.PhotoId)
            .GreaterThan(0)
            .WithErrorCode("Rule-02")
            .WithMessage(MessagePhotoId);

        RuleFor(x => x.Size)
            .Must(ValidSizes.Contains)
            .WithErrorCode("Rule-03")
            .WithMessage(MessageSize);
    }

    public static string MessageProductId => "ProductId must be greater than 0.";
    public static string MessagePhotoId => "PhotoId must be greater than 0.";
    public static string MessageSize =>
        $"Size must be {ProductPhotoSizeConstants.Thumbnail} or {ProductPhotoSizeConstants.Large}.";
}
