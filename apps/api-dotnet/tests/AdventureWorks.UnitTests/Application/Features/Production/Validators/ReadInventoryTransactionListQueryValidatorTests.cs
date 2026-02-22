using AdventureWorks.Application.Features.Production.Queries;
using AdventureWorks.Application.Features.Production.Validators;
using AdventureWorks.Common.Filtering;
using FluentValidation.TestHelper;

namespace AdventureWorks.UnitTests.Application.Features.Production.Validators;

public sealed class ReadInventoryTransactionListQueryValidatorTests
{
    private readonly ReadInventoryTransactionListQueryValidator _sut = new();

    [Theory]
    [InlineData("P")]
    [InlineData("S")]
    [InlineData("W")]
    [InlineData(null)]
    public void Validator_accepts_a_known_type_or_none(string? type)
    {
        var result = _sut.TestValidate(Query(new() { TransactionType = type }));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("X")]
    [InlineData("w")]
    public void Validator_rejects_an_unknown_type_and_lists_the_codes(string type)
    {
        var result = _sut.TestValidate(Query(new() { TransactionType = type }));

        result.ShouldHaveValidationErrorFor(x => x.SearchModel.TransactionType)
            .WithErrorCode("Rule-01")
            .WithErrorMessage(ReadInventoryTransactionListQueryValidator.MessageTransactionType);
    }

    [Fact]
    public void Validator_rejects_a_start_date_after_the_end_date()
    {
        var result = _sut.TestValidate(Query(new()
        {
            StartDate = new DateOnly(2013, 7, 2),
            EndDate = new DateOnly(2013, 7, 1)
        }));

        result.ShouldHaveValidationErrorFor(x => x.SearchModel.StartDate).WithErrorCode("Rule-02");
    }

    [Fact]
    public void Validator_accepts_a_single_day_range()
    {
        var result = _sut.TestValidate(Query(new()
        {
            StartDate = new DateOnly(2013, 7, 1),
            EndDate = new DateOnly(2013, 7, 1)
        }));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validator_rejects_a_zero_product_id_and_cursor()
    {
        var result = _sut.TestValidate(new ReadInventoryTransactionListQuery
        {
            SearchModel = new() { ProductId = 0 },
            Cursor = 0
        });

        result.ShouldHaveValidationErrorFor(x => x.SearchModel.ProductId).WithErrorCode("Rule-03");
        result.ShouldHaveValidationErrorFor(x => x.Cursor).WithErrorCode("Rule-04");
    }

    private static ReadInventoryTransactionListQuery Query(InventoryTransactionSearchModel searchModel) =>
        new() { SearchModel = searchModel };
}
