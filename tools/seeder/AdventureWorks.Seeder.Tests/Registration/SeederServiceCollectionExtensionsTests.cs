using AdventureWorks.Application.PersistenceContracts.Repositories;
using AdventureWorks.Common.Attributes;
using AdventureWorks.Connections;
using AdventureWorks.Domain.Entities.Person;
using AdventureWorks.Infrastructure.Persistence.DbContexts;
using AdventureWorks.Seeder.Mangling;
using AdventureWorks.Seeder.Presets;
using AdventureWorks.Seeder.Registration;
using AdventureWorks.Seeder.Tests.Support;
using FluentAssertions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AdventureWorks.Seeder.Tests.Registration;

public sealed class SeederServiceCollectionExtensionsTests
{
    private static ServiceProvider BuildProvider(
        string connectionStringName = SeederTestConfiguration.E2EKey,
        bool mangle = false) =>
        new ServiceCollection()
            .AddSeeder(
                SeederTestConfiguration.Build(),
                new SeederRunOptions { TargetConnectionStringName = connectionStringName, MangleUniqueValues = mangle })
            .BuildServiceProvider(validateScopes: true);

    private static List<Type> ScopedRepositories() =>
        [.. typeof(AdventureWorksDbContext).Assembly.GetTypes()
            .Where(type => type.IsDefined(typeof(ServiceLifetimeScopedAttribute), inherit: false))];

    [Fact]
    public void AddSeeder_EveryScopedRepository_Resolves()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var repositories = ScopedRepositories();

        repositories.Should().NotBeEmpty();
        foreach (var repository in repositories)
        {
            var contract = repository.GetInterface($"I{repository.Name}")!;
            scope.ServiceProvider.GetRequiredService(contract).Should().BeOfType(repository);
        }
    }

    [Fact]
    public void AddSeeder_EveryWritableRepository_ResolvesAsTheSameAsyncRepository()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var writable = ScopedRepositories()
            .SelectMany(repository => repository.GetInterfaces()
                .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IAsyncRepository<>))
                .Select(i => (Repository: repository, Writable: i)))
            .ToList();

        writable.Should().NotBeEmpty();
        foreach (var (repository, asyncContract) in writable)
        {
            var contract = repository.GetInterface($"I{repository.Name}")!;
            scope.ServiceProvider.GetRequiredService(asyncContract)
                .Should().BeSameAs(scope.ServiceProvider.GetRequiredService(contract));
        }

        scope.ServiceProvider.GetRequiredService<IAsyncRepository<AddressEntity>>()
            .Should().BeSameAs(scope.ServiceProvider.GetRequiredService<IAddressRepository>());
    }

    [Fact]
    public void AddSeeder_ChosenTarget_BuildsTheContextFromItsConnectionString()
    {
        using var provider = BuildProvider(SeederTestConfiguration.LoadKey);
        using var scope = provider.CreateScope();

        // EF Core adds its own Application Name, so compare the parts that pick the database.
        var actual = new SqlConnectionStringBuilder(
            scope.ServiceProvider.GetRequiredService<AdventureWorksDbContext>().Database.GetConnectionString());
        actual.DataSource.Should().Be("test-sql");
        actual.InitialCatalog.Should().Be(SeederTestConfiguration.LoadKey);
    }

    [Fact]
    public void AddSeeder_ContextModel_MapsTheAddressLocationToGeography()
    {
        using var provider = BuildProvider(SeederTestConfiguration.LoadKey);
        using var scope = provider.CreateScope();

        var model = scope.ServiceProvider.GetRequiredService<AdventureWorksDbContext>().Model;

        model.FindEntityType(typeof(AddressEntity))!
            .FindProperty(nameof(AddressEntity.SpatialLocation))!
            .GetColumnType()
            .Should().Be("geography");
    }

    [Theory]
    [InlineData(true, typeof(RunIdMangler))]
    [InlineData(false, typeof(DisabledMangler))]
    public void AddSeeder_MangleFlag_ChoosesTheMangler(bool mangle, Type expected)
    {
        using var provider = BuildProvider(mangle: mangle);
        using var scope = provider.CreateScope();

        scope.ServiceProvider.GetRequiredService<IManglerService>().Should().BeOfType(expected);
    }

    [Fact]
    public void AddSeeder_EveryLibraryPreset_Loads()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var loader = scope.ServiceProvider.GetRequiredService<PresetLoader>();

        // The library has no presets yet, so for now this proves only that the loader resolves.
        foreach (var presetName in loader.PresetNames)
        {
            loader.Load(presetName).Name.Should().Be(presetName);
        }
    }

    [Fact]
    public void AddSeeder_TargetWithoutConnectionString_ThrowsNamingTheKey()
    {
        var act = () => BuildProvider("AdventureWorks_Missing");

        act.Should().Throw<ConnectionNotFoundException>().WithMessage("*'AdventureWorks_Missing'*");
    }

    [Theory]
    [InlineData("DatabaseSafety:SnapshotSource")]
    [InlineData("DatabaseSafety:TargetNamePattern")]
    [InlineData("ConnectionStrings:AdventureWorks_E2E")]
    public void AddSeeder_BlankRequiredSetting_Throws(string key)
    {
        IConfiguration configuration = SeederTestConfiguration.Build((key, " "));

        var act = () => new ServiceCollection()
            .AddSeeder(configuration, new SeederRunOptions { TargetConnectionStringName = SeederTestConfiguration.E2EKey });

        act.Should().Throw<InvalidOperationException>().WithMessage($"*{key.Split(':')[1]}*");
    }
}
