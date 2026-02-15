using AdventureWorks.Application.Features.Production.Queries;
using AdventureWorks.Application.Features.Production.Validators;
using FluentAssertions;

namespace AdventureWorks.UnitTests.Application.Features.Production.Validators;

public sealed class ReadProductComponentListQueryValidatorTests
{
    private readonly ReadProductComponentListQueryValidator _sut = new();

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(25, true)]
    [InlineData(26, false)]
    public async Task Validation_accepts_a_depth_from_1_to_25(int depth, bool expected)
    {
        var query = new ReadProductComponentListQuery { ProductId = 1, Depth = depth };

        var result = await _sut.ValidateAsync(query, TestContext.Current.CancellationToken);

        result.IsValid.Should().Be(expected);
        result.Errors.Should().OnlyContain(x => x.ErrorCode == "Rule-01");
    }
}
