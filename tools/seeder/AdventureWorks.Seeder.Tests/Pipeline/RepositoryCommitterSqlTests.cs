using AdventureWorks.Domain.Entities.Person;
using AdventureWorks.Infrastructure.Persistence.DbContexts;
using AdventureWorks.Seeder.Exceptions;
using AdventureWorks.Seeder.Pipeline;
using AdventureWorks.Seeder.Registration;
using AdventureWorks.Seeder.Tests.Support;
using FluentAssertions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AdventureWorks.Seeder.Tests.Pipeline;

/// <summary>
/// Writes to the integration database and deletes its own rows afterwards.
/// </summary>
public sealed class RepositoryCommitterSqlTests : IAsyncLifetime
{
    private const string SkipReason = "ConnectionStrings:AdventureWorks_Integration is not set.";
    private const int DuplicateKeyErrorNumber = 2601;

    // Marks this test's rows, so it reads and deletes no others.
    private readonly string _tag = $"seeder-test-{Guid.NewGuid():N}";

    private ServiceProvider? _provider;

    public static bool IsConfigured => !string.IsNullOrWhiteSpace(IntegrationDatabase.ConnectionString);

    public ValueTask InitializeAsync()
    {
        if (!IsConfigured)
        {
            return ValueTask.CompletedTask;
        }

        // The guard needs a source entry to compare with. No test opens it.
        var source = new SqlConnectionStringBuilder(IntegrationDatabase.ConnectionString)
        {
            InitialCatalog = SeederTestConfiguration.DevKey,
        };

        var configuration = SeederTestConfiguration.Build(
            ($"ConnectionStrings:{IntegrationDatabase.Key}", IntegrationDatabase.ConnectionString),
            ($"ConnectionStrings:{SeederTestConfiguration.DevKey}", source.ConnectionString));

        _provider = new ServiceCollection()
            .AddSeeder(configuration, new SeederRunOptions { TargetConnectionStringName = IntegrationDatabase.Key })
            .BuildServiceProvider(validateScopes: true);

        return ValueTask.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        if (_provider is null)
        {
            return;
        }

        await using (var scope = _provider.CreateAsyncScope())
        {
            await TaggedAddresses(scope).ExecuteDeleteAsync(CancellationToken.None);
        }

        await _provider.DisposeAsync();
    }

    private IQueryable<AddressEntity> TaggedAddresses(AsyncServiceScope scope) =>
        scope.ServiceProvider.GetRequiredService<AdventureWorksDbContext>()
            .Addresses.Where(address => address.AddressLine1.StartsWith(_tag));

    private AddressEntity Address(int number) => new()
    {
        AddressLine1 = $"{_tag} {number}",
        AddressLine2 = "Suite 1",
        City = "Seattle",
        StateProvinceId = 1,
        PostalCode = "98101",
        Rowguid = Guid.NewGuid(),
        ModifiedDate = new DateTime(2026, 1, 1),
    };

    private async Task<IReadOnlyDictionary<Type, int>> RunAsync(params AddressEntity[] addresses)
    {
        await using var scope = _provider!.CreateAsyncScope();
        var recipe = new RecipeBuilder("addresses").AddStep(new AddEntities(addresses)).Build();

        return await scope.ServiceProvider.GetRequiredService<RecipeExecutor>()
            .RunAsync(recipe, TestContext.Current.CancellationToken);
    }

    private async Task<List<AddressEntity>> ReadTaggedAsync()
    {
        await using var scope = _provider!.CreateAsyncScope();

        return await TaggedAddresses(scope)
            .AsNoTracking()
            .OrderBy(address => address.AddressLine1)
            .ToListAsync(TestContext.Current.CancellationToken);
    }

    [Fact(Skip = SkipReason, SkipUnless = nameof(IsConfigured))]
    public async Task RunAsync_ThreeAddresses_WritesThreeRows()
    {
        AddressEntity[] addresses = [Address(1), Address(2), Address(3)];

        var counts = await RunAsync(addresses);

        counts.Should().BeEquivalentTo(new Dictionary<Type, int> { [typeof(AddressEntity)] = 3 });
        var rows = await ReadTaggedAsync();
        rows.Should().BeEquivalentTo(
            addresses,
            options => options
                .Including(a => a.AddressId)
                .Including(a => a.AddressLine1)
                .Including(a => a.AddressLine2)
                .Including(a => a.City)
                .Including(a => a.StateProvinceId)
                .Including(a => a.PostalCode)
                .Including(a => a.Rowguid)
                .Including(a => a.ModifiedDate));
    }

    [Fact(Skip = SkipReason, SkipUnless = nameof(IsConfigured))]
    public async Task RunAsync_ThirdAddressDuplicatesTheFirst_ReportsTwoSavedAndLeavesThem()
    {
        var act = () => RunAsync(Address(1), Address(2), Address(1));

        var thrown = (await act.Should().ThrowAsync<CommitException>()).Which;
        thrown.EntityType.Should().Be<AddressEntity>();
        thrown.SavedCounts.Should().BeEquivalentTo(new Dictionary<Type, int> { [typeof(AddressEntity)] = 2 });
        thrown.InnerException.Should().BeOfType<DbUpdateException>()
            .Which.InnerException.Should().BeOfType<SqlException>()
            .Which.Number.Should().Be(DuplicateKeyErrorNumber);
        (await ReadTaggedAsync()).Should().HaveCount(2);
    }

    private sealed class AddEntities(IReadOnlyList<AddressEntity> addresses) : IStep
    {
        public void Execute(SeederContext context)
        {
            foreach (var address in addresses)
            {
                context.AddPendingEntity(address);
            }
        }
    }
}
