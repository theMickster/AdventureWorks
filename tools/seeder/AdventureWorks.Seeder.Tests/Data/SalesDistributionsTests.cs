using AdventureWorks.Seeder.Data;
using FluentAssertions;
using Xunit;

namespace AdventureWorks.Seeder.Tests.Data;

public sealed class SalesDistributionsTests
{
    // The shares have four decimals, so this many items divides into them without rounding.
    private const int ExactTotal = 10_000;

    [Fact]
    public void Load_EveryDistribution_DoesNotThrow()
    {
        var load = () => new object[]
        {
            SalesDistributions.OnlineOrderFlag,
            SalesDistributions.OnlineLinesPerOrder,
            SalesDistributions.ResellerLinesPerOrder,
            SalesDistributions.OnlineOrdersPerCustomer,
            SalesDistributions.ResellerOrdersPerCustomer,
            SalesDistributions.OnlineOrderTerritoryId,
            SalesDistributions.ResellerOrderTerritoryId
        };

        load.Should().NotThrow();
    }

    [Fact]
    public void OnlineOrderFlag_CountsForTheMeasuredOrders_MatchTheLiveChannelShares()
    {
        const int measuredOrders = 31_465;
        const int measuredOnlineOrders = 27_659;
        const double tolerance = measuredOrders * 0.001;

        var counts = SalesDistributions.OnlineOrderFlag.GetCounts(measuredOrders)
            .ToDictionary(c => c.Value, c => c.Count);

        ((double)counts[true]).Should().BeApproximately(measuredOnlineOrders, tolerance);
        ((double)counts[false]).Should().BeApproximately(measuredOrders - measuredOnlineOrders, tolerance);
    }

    [Fact]
    public void OnlineLinesPerOrder_AverageOfTheRanges_IsNearTheLiveAverage() =>
        AssertAverageIsNear(SalesDistributions.OnlineLinesPerOrder, 2.18);

    [Fact]
    public void ResellerLinesPerOrder_AverageOfTheRanges_IsNearTheLiveAverage() =>
        AssertAverageIsNear(SalesDistributions.ResellerLinesPerOrder, 16.01);

    [Fact]
    public void OnlineOrdersPerCustomer_AverageOfTheRanges_IsNearTheLiveAverage() =>
        AssertAverageIsNear(SalesDistributions.OnlineOrdersPerCustomer, 1.50);

    [Fact]
    public void ResellerOrdersPerCustomer_AverageOfTheRanges_IsNearTheLiveAverage() =>
        AssertAverageIsNear(SalesDistributions.ResellerOrdersPerCustomer, 5.99);

    private static void AssertAverageIsNear(Distribution<(int Min, int Max)> distribution, double liveAverage)
    {
        var average = distribution.GetCounts(ExactTotal)
            .Sum(c => c.Count * (c.Value.Min + c.Value.Max) / 2.0) / ExactTotal;

        average.Should().BeApproximately(liveAverage, liveAverage * 0.02);
    }
}
