using AdventureWorks.Application.Features.Production.Queries;
using AdventureWorks.Application.Features.Production.Validators;
using FluentAssertions;

namespace AdventureWorks.UnitTests.Application.Features.Production.Validators;

public sealed class ReadWorkCenterWorkloadQueryValidatorTests
{
    private readonly ReadWorkCenterWorkloadQueryValidator _sut = new();

    [Theory]
    [InlineData(null, null)]
    [InlineData("2012-01-01", null)]
    [InlineData(null, "2012-01-01")]
    [InlineData("2012-01-01", "2012-01-01")]
    [InlineData("2012-01-01", "2012-12-31")]
    public async Task Validation_succeeds_for_open_equal_and_ordered_ranges(string? startDate, string? endDate)
    {
        var query = new ReadWorkCenterWorkloadQuery
        {
            StartDate = startDate is null ? null : DateTime.Parse(startDate),
            EndDate = endDate is null ? null : DateTime.Parse(endDate)
        };

        var result = await _sut.ValidateAsync(query, TestContext.Current.CancellationToken);

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task Validation_fails_when_start_date_is_after_end_date()
    {
        var query = new ReadWorkCenterWorkloadQuery
        {
            StartDate = new DateTime(2012, 1, 2),
            EndDate = new DateTime(2012, 1, 1)
        };

        var result = await _sut.ValidateAsync(query, TestContext.Current.CancellationToken);

        result.Errors.Should().ContainSingle(x => x.ErrorCode == "Rule-01");
    }
}
