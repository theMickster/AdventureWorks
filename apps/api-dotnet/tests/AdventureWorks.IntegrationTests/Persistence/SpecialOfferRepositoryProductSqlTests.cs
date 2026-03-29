using AdventureWorks.Application.Exceptions;
using AdventureWorks.Application.Features.Sales.Validators;
using AdventureWorks.Common.Constants;
using AdventureWorks.Connections;
using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.Infrastructure.Persistence.DbContexts;
using AdventureWorks.Infrastructure.Persistence.Repositories;
using AdventureWorks.Infrastructure.Persistence.Repositories.Production;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace AdventureWorks.IntegrationTests.Persistence;

/// <summary>
/// Checks how SQL Server treats the pairs of an offer and a product. The InMemory provider enforces
/// no foreign keys and raises no SqlException, so only SQL Server can show this.
/// Writes to the integration database and deletes its own rows afterwards.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class SpecialOfferRepositoryProductSqlTests : IAsyncLifetime
{
    private const string SkipReason = "ConnectionStrings:AdventureWorks_Integration is not set.";
    private const int ForeignKeyViolationErrorNumber = 547;
    private const int MissingProductId = int.MaxValue;

    private static readonly string? ConnectionString = new ConfigurationBuilder()
        .AddUserSecrets(typeof(SpecialOfferRepositoryProductSqlTests).Assembly, optional: true)
        .AddEnvironmentVariables()
        .Build()
        .GetConnectionString(ConnectionNames.AdventureWorks_Integration);

    // Marks this test's offer, so it reads and deletes no other.
    private readonly string _description = $"T1091-{Guid.NewGuid():N}";

    public static bool IsConfigured => !string.IsNullOrWhiteSpace(ConnectionString);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public async ValueTask DisposeAsync()
    {
        if (!IsConfigured)
        {
            return;
        }

        await using var context = CreateContext();
        await context.Set<SpecialOfferProduct>()
            .Where(x => x.SpecialOffer.Description == _description)
            .ExecuteDeleteAsync(CancellationToken.None);
        await context.Set<SpecialOffer>()
            .Where(x => x.Description == _description)
            .ExecuteDeleteAsync(CancellationToken.None);
    }

    [Fact(Skip = SkipReason, SkipUnless = nameof(IsConfigured))]
    public async Task AddProductsAsync_saves_no_pair_when_one_product_does_not_exist()
    {
        var offerId = await AddOfferAsync();

        // EF Core sends a large save in several batches, so the good rows go to the server
        // before the bad one and have to be rolled back.
        var productIds = await ReadProductIdsAsync(100);

        var act = () => AddProductsAsync(offerId, [.. productIds, MissingProductId]);

        (await act.Should().ThrowAsync<DbUpdateException>())
            .Which.InnerException.Should().BeOfType<SqlException>()
            .Which.Number.Should().Be(ForeignKeyViolationErrorNumber);
        (await ReadAssignedAsync(offerId)).Should().BeEmpty();
    }

    [Fact(Skip = SkipReason, SkipUnless = nameof(IsConfigured))]
    public async Task AddProductsAsync_pair_that_exists_throws_a_conflict_and_saves_no_pair()
    {
        var offerId = await AddOfferAsync();
        var productIds = await ReadProductIdsAsync(2);
        await AddProductsAsync(offerId, productIds[0]);

        var act = () => AddProductsAsync(offerId, productIds[1], productIds[0]);

        await act.Should().ThrowAsync<ConflictException>();
        (await ReadAssignedAsync(offerId)).Should().Equal(productIds[0]);
    }

    [Fact(Skip = SkipReason, SkipUnless = nameof(IsConfigured))]
    public async Task ListAssignedProductIdsAsync_accepts_the_largest_allowed_list()
    {
        var offerId = await AddOfferAsync();
        var productIds = await ReadProductIdsAsync(1);
        await AddProductsAsync(offerId, productIds[0]);
        var requested = Enumerable.Range(productIds[0], CreateSpecialOfferProductValidator.MaxProductIds).ToList();

        await using var context = CreateContext();
        var assigned = await new SpecialOfferRepository(context)
            .ListAssignedProductIdsAsync(offerId, requested, TestContext.Current.CancellationToken);
        var products = await new ProductRepository(context)
            .ListByIdsAsync(requested, TestContext.Current.CancellationToken);

        assigned.Should().Equal(productIds[0]);
        products.Select(x => x.ProductId).Should().Contain(productIds[0]);
    }

    [Fact(Skip = SkipReason, SkipUnless = nameof(IsConfigured))]
    public async Task RemoveProductAsync_removes_a_pair_that_no_order_line_uses()
    {
        var offerId = await AddOfferAsync();
        var productIds = await ReadProductIdsAsync(1);
        await AddProductsAsync(offerId, productIds[0]);

        await using var context = CreateContext();
        var repository = new SpecialOfferRepository(context);
        var used = await repository.HasOrderLinesAsync(offerId, productIds[0], TestContext.Current.CancellationToken);
        var pair = await repository.GetProductAsync(offerId, productIds[0], TestContext.Current.CancellationToken);

        await repository.RemoveProductAsync(pair!, TestContext.Current.CancellationToken);

        used.Should().BeFalse();
        (await ReadAssignedAsync(offerId)).Should().BeEmpty();
    }

    [Fact(Skip = SkipReason, SkipUnless = nameof(IsConfigured))]
    public async Task RemoveProductAsync_pair_that_an_order_line_uses_throws_a_conflict_and_keeps_the_pair()
    {
        await using var context = CreateContext();
        var line = await context.Set<SalesOrderDetail>()
            .Select(x => new { x.SpecialOfferId, x.ProductId })
            .FirstAsync(TestContext.Current.CancellationToken);
        var repository = new SpecialOfferRepository(context);

        // This pair is real data, so the transaction is rolled back even if the delete were to succeed.
        await using var transaction = await context.Database.BeginTransactionAsync(TestContext.Current.CancellationToken);
        var used = await repository.HasOrderLinesAsync(
            line.SpecialOfferId, line.ProductId, TestContext.Current.CancellationToken);
        var pair = await repository.GetProductAsync(
            line.SpecialOfferId, line.ProductId, TestContext.Current.CancellationToken);

        var act = () => repository.RemoveProductAsync(pair!, TestContext.Current.CancellationToken);

        used.Should().BeTrue();
        await act.Should().ThrowAsync<ConflictException>();
        var remaining = await repository.GetProductAsync(
            line.SpecialOfferId, line.ProductId, TestContext.Current.CancellationToken);
        remaining.Should().NotBeNull();
        await transaction.RollbackAsync(TestContext.Current.CancellationToken);
    }

    private async Task<int> AddOfferAsync()
    {
        var offer = new SpecialOffer
        {
            Description = _description,
            DiscountPct = 0.1m,
            Type = "Seasonal Discount",
            Category = SpecialOfferConstants.CustomerCategory,
            StartDate = new DateTime(2026, 1, 1),
            EndDate = new DateTime(2026, 1, 31),
            Rowguid = Guid.NewGuid(),
            ModifiedDate = new DateTime(2026, 1, 1)
        };

        await using var context = CreateContext();
        var added = await new SpecialOfferRepository(context).AddAsync(offer, TestContext.Current.CancellationToken);

        return added.SpecialOfferId;
    }

    private static async Task AddProductsAsync(int offerId, params int[] productIds)
    {
        var pairs = productIds
            .Select(productId => new SpecialOfferProduct
            {
                SpecialOfferId = offerId,
                ProductId = productId,
                Rowguid = Guid.NewGuid(),
                ModifiedDate = new DateTime(2026, 1, 1)
            })
            .ToList();

        await using var context = CreateContext();
        await new SpecialOfferRepository(context).AddProductsAsync(pairs, TestContext.Current.CancellationToken);
    }

    private static async Task<List<int>> ReadProductIdsAsync(int count)
    {
        await using var context = CreateContext();

        return await context.Products
            .OrderBy(x => x.ProductId)
            .Select(x => x.ProductId)
            .Take(count)
            .ToListAsync(TestContext.Current.CancellationToken);
    }

    private static async Task<List<int>> ReadAssignedAsync(int offerId)
    {
        await using var context = CreateContext();

        return await context.Set<SpecialOfferProduct>()
            .Where(x => x.SpecialOfferId == offerId)
            .Select(x => x.ProductId)
            .ToListAsync(TestContext.Current.CancellationToken);
    }

    private static AdventureWorksDbContext CreateContext() => new(
        new DbContextOptionsBuilder<AdventureWorksDbContext>()
            .UseSqlServer(ConnectionString, sqlOptions => sqlOptions.UseNetTopologySuite())
            .Options);
}
