using AdventureWorks.API.libs;
using AdventureWorks.Common.Constants;
using AdventureWorks.Common.Settings;
using AdventureWorks.Connections;
using AdventureWorks.Domain.Entities.Person;
using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.Infrastructure.Persistence.DbContexts;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace AdventureWorks.UnitTests.API.libs;

[ExcludeFromCodeCoverage]
public sealed class RegisterServicesTests : UnitTestBase
{
    [Fact]
    public void GetActiveConnectionString_when_load_testing_name_selected_returns_load_testing_connection()
    {
        var configuration = new ConfigurationManager();
        configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            [$"{EntityFrameworkCoreSettings.SettingsRootName}:{ConfigurationConstants.CurrentConnectionStringNameKey}"] =
                ConnectionNames.AdventureWorks_Load,
            [$"ConnectionStrings:{ConnectionNames.AdventureWorks}"] =
                "Server=(local);Database=AdventureWorks_Default;Application Name=AdventureWorks.UnitTests;",
            [$"ConnectionStrings:{ConnectionNames.AdventureWorks_Load}"] =
                "Server=(local);Database=AdventureWorks_Load;Application Name=AdventureWorks.UnitTests;"
        });

        var result = InvokeGetActiveConnectionString(configuration);

        result.Should().Contain("AdventureWorks_Load");
    }

    [Fact]
    public void GetActiveConnectionString_when_playwright_testing_name_selected_returns_playwright_testing_connection()
    {
        var configuration = new ConfigurationManager();
        configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            [$"{EntityFrameworkCoreSettings.SettingsRootName}:{ConfigurationConstants.CurrentConnectionStringNameKey}"] =
                ConnectionNames.AdventureWorks_E2E,
            [$"ConnectionStrings:{ConnectionNames.AdventureWorks}"] =
                "Server=(local);Database=AdventureWorks_Default;Application Name=AdventureWorks.UnitTests;",
            [$"ConnectionStrings:{ConnectionNames.AdventureWorks_E2E}"] =
                "Server=(local);Database=AdventureWorks_Playwright;Application Name=AdventureWorks.UnitTests;"
        });

        var result = InvokeGetActiveConnectionString(configuration);

        result.Should().Contain("AdventureWorks_Playwright");
    }

    [Fact]
    public void RegisterAdventureWorksDbContexts_maps_the_address_location_to_geography()
    {
        var model = BuildRegisteredModel();

        model.FindEntityType(typeof(AddressEntity))!
            .FindProperty(nameof(AddressEntity.SpatialLocation))!
            .GetColumnType()
            .Should().Be("geography");
    }

    [Fact]
    public void RegisterAdventureWorksDbContexts_maps_the_offer_discount_to_smallmoney()
    {
        var model = BuildRegisteredModel();

        model.FindEntityType(typeof(SpecialOffer))!
            .FindProperty(nameof(SpecialOffer.DiscountPct))!
            .GetColumnType()
            .Should().Be("smallmoney");
    }

    private static IModel BuildRegisteredModel()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            [$"{EntityFrameworkCoreSettings.SettingsRootName}:{ConfigurationConstants.CurrentConnectionStringNameKey}"] =
                ConnectionNames.AdventureWorks,
            [$"ConnectionStrings:{ConnectionNames.AdventureWorks}"] =
                "Server=(local);Database=AdventureWorks_Default;Application Name=AdventureWorks.UnitTests;"
        });
        builder.RegisterAdventureWorksDbContexts();

        using var provider = builder.Services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        return scope.ServiceProvider.GetRequiredService<AdventureWorksDbContext>().Model;
    }

    private static string InvokeGetActiveConnectionString(IConfiguration configuration)
    {
        var method = typeof(RegisterServices).GetMethod("GetActiveConnectionString",
            BindingFlags.NonPublic | BindingFlags.Static);

        method.Should().NotBeNull();
        var result = method!.Invoke(null, [configuration]);

        result.Should().NotBeNull();
        return result!.As<string>();
    }
}
