using AdventureWorks.Common.Constants;
using AdventureWorks.Connections;
using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.Infrastructure.Persistence.DbContexts;
using AdventureWorks.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace AdventureWorks.IntegrationTests.Persistence;

/// <summary>
/// Checks that SQL Server keeps all four decimals of a discount. The InMemory provider has no column types,
/// so only SQL Server can show this.
/// Writes to the integration database and deletes its own rows afterwards.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class SpecialOfferRepositoryWriteSqlTests : IAsyncLifetime
{
    private const string SkipReason = "ConnectionStrings:AdventureWorks_Integration is not set.";

    private static readonly string? ConnectionString = new ConfigurationBuilder()
        .AddUserSecrets(typeof(SpecialOfferRepositoryWriteSqlTests).Assembly, optional: true)
        .AddEnvironmentVariables()
        .Build()
        .GetConnectionString(ConnectionNames.AdventureWorks_Integration);

    // Marks this test's row, so it reads and deletes no other.
    private readonly string _description = $"T1086-{Guid.NewGuid():N}";

    public static bool IsConfigured => !string.IsNullOrWhiteSpace(ConnectionString);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public async ValueTask DisposeAsync()
    {
        if (!IsConfigured)
        {
            return;
        }

        await using var context = CreateContext();
        await context.Set<SpecialOffer>()
            .Where(x => x.Description == _description)
            .ExecuteDeleteAsync(CancellationToken.None);
    }

    [Fact(Skip = SkipReason, SkipUnless = nameof(IsConfigured))]
    public async Task AddAsync_saves_all_four_decimals_of_the_discount()
    {
        var offer = await AddOfferAsync(0.125m);

        offer.SpecialOfferId.Should().BePositive();
        (await ReadDiscountAsync()).Should().Be(0.125m);
    }

    [Fact(Skip = SkipReason, SkipUnless = nameof(IsConfigured))]
    public async Task UpdateAsync_saves_all_four_decimals_of_the_discount()
    {
        var added = await AddOfferAsync(0.1m);

        // The update handler reads without tracking and saves that same object, so the test does too.
        await using var context = CreateContext();
        var repository = new SpecialOfferRepository(context);
        var offer = await repository.GetByIdAsync(added.SpecialOfferId, TestContext.Current.CancellationToken);
        offer!.DiscountPct = 0.0375m;

        await repository.UpdateAsync(offer, TestContext.Current.CancellationToken);

        (await ReadDiscountAsync()).Should().Be(0.0375m);
    }

    private async Task<SpecialOffer> AddOfferAsync(decimal discount)
    {
        var offer = new SpecialOffer
        {
            Description = _description,
            DiscountPct = discount,
            Type = "Seasonal Discount",
            Category = SpecialOfferConstants.CustomerCategory,
            StartDate = new DateTime(2026, 1, 1),
            EndDate = new DateTime(2026, 1, 31),
            Rowguid = Guid.NewGuid(),
            ModifiedDate = new DateTime(2026, 1, 1)
        };

        await using var context = CreateContext();

        return await new SpecialOfferRepository(context).AddAsync(offer, TestContext.Current.CancellationToken);
    }

    private async Task<decimal> ReadDiscountAsync()
    {
        await using var context = CreateContext();

        return await context.Set<SpecialOffer>()
            .Where(x => x.Description == _description)
            .Select(x => x.DiscountPct)
            .SingleAsync(TestContext.Current.CancellationToken);
    }

    private static AdventureWorksDbContext CreateContext() => new(
        new DbContextOptionsBuilder<AdventureWorksDbContext>()
            .UseSqlServer(ConnectionString, sqlOptions => sqlOptions.UseNetTopologySuite())
            .Options);
}
