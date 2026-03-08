using AdventureWorks.API.Messaging;
using AdventureWorks.Application.PersistenceContracts.DbContext;
using AdventureWorks.Infrastructure.Persistence.DbContexts;
using AdventureWorks.IntegrationTests.AuthGate;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace AdventureWorks.IntegrationTests.Setup;

/// <summary>
/// In-process test host for the AdventureWorks API.
/// Replaces the SQL Server database with an isolated EF Core InMemory store and substitutes
/// <see cref="TestAuthHandler"/> for the production JWT Bearer scheme so tests run without
/// network dependencies or real credentials.
/// </summary>
/// <remarks>
/// Registered as an xUnit <see cref="ICollectionFixture{T}"/> via
/// <see cref="IntegrationTestCollection"/>, so one instance is shared across all test classes
/// in the <c>"Integration Tests"</c> collection. The InMemory database name is unique per
/// factory instance to prevent seed collisions when xUnit creates multiple factory instances
/// within the same process.
/// </remarks>
[ExcludeFromCodeCoverage]
public sealed class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"AdventureWorks_{Guid.NewGuid():N}";

    /// <summary>
    /// The domain events the API has published.
    /// </summary>
    public RecordingDomainEventPublisher DomainEvents { get; } = new();

    /// <summary>
    /// Configures the test host to use InMemory persistence and a no-op authentication scheme.
    /// </summary>
    /// <remarks>
    /// EF Core 8+ registers <c>IDbContextOptionsConfiguration&lt;T&gt;</c> accumulatively via
    /// <c>AddSingleton</c>. Removing only <c>DbContextOptions&lt;T&gt;</c> leaves the SQL Server
    /// lambda active; both providers would then be applied simultaneously, causing a dual-provider
    /// error. All four related service registrations are removed before the InMemory provider is
    /// added.
    /// </remarks>
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        // Placeholders so the API's real Bearer options resolve without user secrets or a tenant.
        builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AzureAd:Instance"] = "https://login.microsoftonline.com/",
                ["AzureAd:TenantId"] = "11111111-1111-1111-1111-111111111111",
                ["AzureAd:ClientId"] = "22222222-2222-2222-2222-222222222222",
            }));

        builder.ConfigureServices(services =>
        {
            var toRemove = services
                .Where(d =>
                    d.ServiceType == typeof(DbContextOptions<AdventureWorksDbContext>) ||
                    d.ServiceType == typeof(IDbContextOptionsConfiguration<AdventureWorksDbContext>) ||
                    d.ServiceType == typeof(AdventureWorksDbContext) ||
                    d.ServiceType == typeof(IAdventureWorksDbContext))
                .ToList();
            foreach (var descriptor in toRemove)
                services.Remove(descriptor);

            services.AddDbContext<AdventureWorksDbContext>(options =>
            {
                options.UseInMemoryDatabase(_databaseName);
                options.ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning));
            });

            services.AddScoped<IAdventureWorksDbContext>(
                provider => provider.GetRequiredService<AdventureWorksDbContext>());

            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
            })
            .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
                TestAuthHandler.SchemeName, _ => { });

            services.AddControllers()
                .AddApplicationPart(typeof(RolePolicyTestController).Assembly);

            services.AddSingleton<IDomainEventPublisher>(DomainEvents);
        });
    }

    /// <summary>
    /// Builds the host and seeds the InMemory database with baseline test data before any test
    /// in the collection executes.
    /// </summary>
    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        SeedDatabaseAsync(host).GetAwaiter().GetResult();
        return host;
    }

    /// <summary>
    /// Creates an <see cref="HttpClient"/> that presents valid test credentials on every request.
    /// The <see cref="TestAuthHandler"/> will authenticate the request and controllers protected
    /// by <c>[Authorize]</c> will proceed normally.
    /// </summary>
    public HttpClient CreateAuthenticatedClient() =>
        CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    /// <summary>
    /// Creates an <see cref="HttpClient"/> that sends the <see cref="TestAuthHandler.AnonymousHeader"/>
    /// on every request, causing <see cref="TestAuthHandler"/> to return
    /// <see cref="AuthenticateResult.NoResult"/> and controllers protected by <c>[Authorize]</c>
    /// to respond with HTTP 401.
    /// </summary>
    public HttpClient CreateAnonymousClient()
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Add(TestAuthHandler.AnonymousHeader, "true");
        return client;
    }

    /// <summary>
    /// Creates an <see cref="HttpClient"/> for a signed-in user with exactly the given roles.
    /// Pass none for a user with no role.
    /// </summary>
    public HttpClient CreateClientWithRoles(params string[] roles)
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        // The trailing comma keeps the value non-empty when there are no roles. An empty header does
        // not reach the server, and the handler would then give the caller the default Admin role.
        client.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, string.Join(',', roles) + ',');
        return client;
    }

    private static async Task SeedDatabaseAsync(IHost host)
    {
        await using var scope = host.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AdventureWorksDbContext>();
        await context.Database.EnsureCreatedAsync();
        await TestDataSeeder.SeedAsync(context);
    }
}
