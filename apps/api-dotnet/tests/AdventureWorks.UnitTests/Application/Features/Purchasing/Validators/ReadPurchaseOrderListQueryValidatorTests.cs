using AdventureWorks.Application.Features.Purchasing.Queries;
using AdventureWorks.Application.Features.Purchasing.Validators;
using AdventureWorks.Common.Filtering;
using FluentValidation.TestHelper;

namespace AdventureWorks.UnitTests.Application.Features.Purchasing.Validators;

public sealed class ReadPurchaseOrderListQueryValidatorTests
{
    private readonly ReadPurchaseOrderListQueryValidator _sut = new();

    [Fact]
    public void Validator_accepts_no_filters()
    {
        var result = _sut.TestValidate(Query(new()));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData((byte)1, "none")]
    [InlineData((byte)2, "partial")]
    [InlineData((byte)4, "complete")]
    public void Validator_accepts_valid_values(byte status, string receiptStatus)
    {
        var result = _sut.TestValidate(Query(new()
        {
            VendorId = 1,
            Status = status,
            ReceiptStatus = receiptStatus,
            StartDate = new DateOnly(2014, 1, 1),
            EndDate = new DateOnly(2014, 1, 1)
        }));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData((byte)0)]
    [InlineData((byte)5)]
    public void Validator_rejects_a_status_outside_1_to_4(byte status)
    {
        var result = _sut.TestValidate(Query(new() { Status = status }));

        result.ShouldHaveValidationErrorFor(x => x.Parameters.Status)
            .WithErrorCode("Rule-01")
            .WithErrorMessage(ReadPurchaseOrderListQueryValidator.MessageStatus);
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData("Partial")]
    public void Validator_rejects_an_unknown_receipt_status(string receiptStatus)
    {
        var result = _sut.TestValidate(Query(new() { ReceiptStatus = receiptStatus }));

        result.ShouldHaveValidationErrorFor(x => x.Parameters.ReceiptStatus).WithErrorCode("Rule-02");
    }

    [Fact]
    public void Validator_rejects_a_start_date_after_the_end_date()
    {
        var result = _sut.TestValidate(Query(new()
        {
            StartDate = new DateOnly(2014, 1, 2),
            EndDate = new DateOnly(2014, 1, 1)
        }));

        result.ShouldHaveValidationErrorFor(x => x.Parameters.StartDate).WithErrorCode("Rule-03");
    }

    [Fact]
    public void Validator_rejects_a_zero_vendor_id()
    {
        var result = _sut.TestValidate(Query(new() { VendorId = 0 }));

        result.ShouldHaveValidationErrorFor(x => x.Parameters.VendorId).WithErrorCode("Rule-04");
    }

    private static ReadPurchaseOrderListQuery Query(PurchaseOrderParameter parameters) =>
        new() { Parameters = parameters };
}
