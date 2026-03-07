using AdventureWorks.Seeder.Data;
using FluentAssertions;
using Xunit;

namespace AdventureWorks.Seeder.Tests.Data;

public sealed class DistributionTests
{
    private static readonly Distribution<string> FiftyThirtyTwenty = new(("a", 0.5m), ("b", 0.3m), ("c", 0.2m));

    private static IEnumerable<string> SelectAll(Distribution<string> distribution, int total) =>
        Enumerable.Range(0, total).Select(index => distribution.Select(index, total));

    [Fact]
    public void Select_EveryIndexOfTen_MatchesThePercentages()
    {
        SelectAll(FiftyThirtyTwenty, 10).CountBy(v => v).Should().Equal(
            new KeyValuePair<string, int>("a", 5),
            new KeyValuePair<string, int>("b", 3),
            new KeyValuePair<string, int>("c", 2));
    }

    [Fact]
    public void GetCounts_TotalThatDoesNotDivide_GivesLeftOverToLargestFraction()
    {
        FiftyThirtyTwenty.GetCounts(7).Should().Equal(("a", 4), ("b", 2), ("c", 1));
    }

    [Fact]
    public void GetCounts_TiedFractions_FavoursThePairListedFirst()
    {
        new Distribution<string>(("a", 0.5m), ("b", 0.5m)).GetCounts(3).Should().Equal(("a", 2), ("b", 1));
    }

    [Fact]
    public void GetCounts_ZeroShare_GetsNothing()
    {
        new Distribution<string>(("none", 0m), ("a", 0.5m), ("b", 0.5m)).GetCounts(1)
            .Should().Equal(("none", 0), ("a", 1), ("b", 0));
    }

    [Theory]
    [InlineData(-1, 10)]
    [InlineData(10, 10)]
    [InlineData(0, 0)]
    public void Select_IndexOutOfRange_Throws(int index, int total)
    {
        var act = () => FiftyThirtyTwenty.Select(index, total);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Theory]
    [InlineData("0.4")]
    [InlineData("0.501")]
    public void Constructor_SharesNotTotallingOne_Throws(string secondShare)
    {
        var share = decimal.Parse(secondShare, System.Globalization.CultureInfo.InvariantCulture);

        var act = () => new Distribution<string>(("a", 0.5m), ("b", share));

        act.Should().Throw<ArgumentException>().WithMessage("*total*");
    }

    [Fact]
    public void Constructor_NegativeShare_Throws()
    {
        var act = () => new Distribution<string>(("a", 1.5m), ("b", -0.5m));

        act.Should().Throw<ArgumentException>().WithMessage("*negative*");
    }
}
