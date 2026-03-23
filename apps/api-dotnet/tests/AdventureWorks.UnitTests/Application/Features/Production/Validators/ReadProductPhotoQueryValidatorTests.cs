using AdventureWorks.Application.Features.Production.Queries;
using AdventureWorks.Application.Features.Production.Validators;
using FluentValidation.TestHelper;

namespace AdventureWorks.UnitTests.Application.Features.Production.Validators;

[ExcludeFromCodeCoverage]
public sealed class ReadProductPhotoQueryValidatorTests
{
    private readonly ReadProductPhotoQueryValidator _sut = new();

    [Theory]
    [InlineData("thumbnail")]
    [InlineData("large")]
    public void Validator_accepts_a_known_size(string size)
    {
        _sut.TestValidate(Query(size: size)).ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("huge")]
    [InlineData("Large")]
    [InlineData("")]
    public void Validator_rejects_an_unknown_size_and_lists_the_sizes(string size)
    {
        _sut.TestValidate(Query(size: size))
            .ShouldHaveValidationErrorFor(x => x.Size)
            .WithErrorCode("Rule-03")
            .WithErrorMessage("Size must be thumbnail or large.");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validator_rejects_a_product_id_that_is_not_positive(int productId)
    {
        _sut.TestValidate(Query(productId: productId))
            .ShouldHaveValidationErrorFor(x => x.ProductId)
            .WithErrorCode("Rule-01")
            .WithErrorMessage(ReadProductPhotoQueryValidator.MessageProductId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validator_rejects_a_photo_id_that_is_not_positive(int photoId)
    {
        _sut.TestValidate(Query(photoId: photoId))
            .ShouldHaveValidationErrorFor(x => x.PhotoId)
            .WithErrorCode("Rule-02")
            .WithErrorMessage(ReadProductPhotoQueryValidator.MessagePhotoId);
    }

    private static ReadProductPhotoQuery Query(int productId = 782, int photoId = 78, string size = "large") =>
        new() { ProductId = productId, PhotoId = photoId, Size = size };
}
