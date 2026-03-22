using AdventureWorks.Common.Filtering;
using AdventureWorks.Connections;
using AdventureWorks.Infrastructure.Persistence.DbContexts;
using AdventureWorks.Infrastructure.Persistence.Repositories.Sales;
using AdventureWorks.Models.Features.Sales;
using FluentAssertions;
using FluentAssertions.Execution;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.Diagnostics.CodeAnalysis;

namespace AdventureWorks.IntegrationTests.Persistence;

/// <summary>
/// Checks the radius of the nearby store search on SQL Server against the AdventureWorks sample stores.
/// Only reads.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class StoreRepositoryNearbySqlTests
{
    private const string SkipReason = "ConnectionStrings:AdventureWorks_Integration is not set.";
    private const double SeattleLatitude = 47.6062;
    private const double SeattleLongitude = -122.3321;

    private static readonly string? ConnectionString = new ConfigurationBuilder()
        .AddUserSecrets(typeof(StoreRepositoryNearbySqlTests).Assembly, optional: true)
        .AddEnvironmentVariables()
        .Build()
        .GetConnectionString(ConnectionNames.AdventureWorks_Integration);

    public static bool IsConfigured => !string.IsNullOrWhiteSpace(ConnectionString);

    [Fact(Skip = SkipReason, SkipUnless = nameof(IsConfigured))]
    public async Task SearchNearbyStoresAsync_returns_only_stores_in_the_radius_nearest_first()
    {
        const double radiusKm = 100;
        const int pageSize = 50;

        var (results, totalCount) = await SearchAsync(new NearbyStoreParameter
        {
            Latitude = SeattleLatitude,
            Longitude = SeattleLongitude,
            RadiusKm = radiusKm,
            PageSize = pageSize
        });

        using (new AssertionScope())
        {
            totalCount.Should().BeGreaterThan(1);
            results.Should().HaveCount(Math.Min(totalCount, pageSize));
            results.Should().OnlyContain(x => x.DistanceKm <= radiusKm);
            results.Select(x => x.DistanceKm).Should().BeInAscendingOrder();
            results.Should().OnlyContain(x => Math.Abs(x.DistanceKm - HaversineKm(x)) <= 0.01 * x.DistanceKm);
        }
    }

    [Fact(Skip = SkipReason, SkipUnless = nameof(IsConfigured))]
    public async Task SearchNearbyStoresAsync_returns_nothing_in_the_middle_of_the_pacific()
    {
        var (results, totalCount) = await SearchAsync(new NearbyStoreParameter { Latitude = 0, Longitude = -150 });

        totalCount.Should().Be(0);
        results.Should().BeEmpty();
    }

    private static async Task<(IReadOnlyList<NearbyStoreModel> Results, int TotalCount)> SearchAsync(
        NearbyStoreParameter parameters)
    {
        var options = new DbContextOptionsBuilder<AdventureWorksDbContext>()
            .UseSqlServer(ConnectionString, sqlOptions => sqlOptions.UseNetTopologySuite())
            .Options;
        await using var context = new AdventureWorksDbContext(options);

        return await new StoreRepository(context).SearchNearbyStoresAsync(
            parameters, TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Distance from Seattle on a sphere. It differs from SQL Server's ellipsoid by less than 1%.
    /// </summary>
    private static double HaversineKm(NearbyStoreModel store)
    {
        const double earthRadiusKm = 6371;
        var latitude = double.DegreesToRadians(store.Latitude);
        var seattleLatitude = double.DegreesToRadians(SeattleLatitude);
        var halfLatitude = (latitude - seattleLatitude) / 2;
        var halfLongitude = double.DegreesToRadians(store.Longitude - SeattleLongitude) / 2;
        var a = Math.Pow(Math.Sin(halfLatitude), 2)
            + Math.Cos(latitude) * Math.Cos(seattleLatitude) * Math.Pow(Math.Sin(halfLongitude), 2);

        return 2 * earthRadiusKm * Math.Asin(Math.Sqrt(a));
    }
}
