using System.Reflection;
using AdventureWorks.Application.PersistenceContracts.Repositories;
using AdventureWorks.Common.Attributes;
using AdventureWorks.Connections;
using AdventureWorks.DatabaseSafety;
using AdventureWorks.Infrastructure.Persistence.DbContexts;
using AdventureWorks.Seeder.Mangling;
using AdventureWorks.Seeder.Pipeline;
using AdventureWorks.Seeder.Presets;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AdventureWorks.Seeder.Registration;

public static class SeederServiceCollectionExtensions
{
    private const string SafetySectionName = "DatabaseSafety";

    /// <summary>
    /// Registers the database, the repositories, the committer, the preset loader and the recipe executor for one target.
    /// Use one DI scope per run.
    /// </summary>
    /// <exception cref="ConnectionNotFoundException">The target key has no connection string.</exception>
    /// <exception cref="InvalidOperationException">A required safety setting or the target's connection string is blank.</exception>
    public static IServiceCollection AddSeeder(
        this IServiceCollection services,
        IConfiguration configuration,
        SeederRunOptions options)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentException.ThrowIfNullOrWhiteSpace(options.TargetConnectionStringName);

        var safety = ReadSafetyOptions(configuration);

        var catalog = new ConnectionCatalogBuilder()
            .Add(options.TargetConnectionStringName, ConnectionKind.Sql)
            .Add(safety.SnapshotSource, ConnectionKind.Sql)
            .Build(configuration);
        var target = catalog.Get(options.TargetConnectionStringName, ConnectionKind.Sql);
        ConnectionValidation.EnsureNonEmpty(target);
        catalog.TryGet(safety.SnapshotSource, out var source);

        services.AddLogging();
        services.AddSingleton(target);
        services.AddDbContext<AdventureWorksDbContext>((provider, builder) =>
            builder.UseSqlServer(
                provider.GetRequiredService<ResolvedConnection>().Value,
                sqlOptions => sqlOptions.UseNetTopologySuite()));
        services.AddRepositories();
        services.AddScoped<ICommitter, RepositoryCommitter>();

        services.AddSingleton(safety);
        services.AddSingleton<ISourceMarkerProbe, SqlSourceMarkerProbe>();
        services.AddSingleton<DualRoleSafetyValidator>();
        services.AddSingleton<DatabaseTargetGuard>();

        if (options.MangleUniqueValues)
        {
            services.AddScoped<IManglerService, RunIdMangler>();
        }
        else
        {
            services.AddScoped<IManglerService, DisabledMangler>();
        }

        services.AddScoped(provider => new RecipeExecutor(
            new SeederTargetGuard(
                provider.GetRequiredService<DatabaseTargetGuard>(),
                provider.GetRequiredService<ResolvedConnection>(),
                source,
                options.AllowDevDatabaseForRun),
            provider.GetRequiredService<ICommitter>(),
            provider.GetRequiredService<IManglerService>(),
            options.Seed));

        services.AddScoped(provider => new PresetLoader(
            typeof(PresetLoader).Assembly,
            provider.GetServices<RecipeRegistration>()));

        return services;
    }

    private static DatabaseSafetyOptions ReadSafetyOptions(IConfiguration configuration)
    {
        var safety = configuration.GetSection(SafetySectionName).Get<DatabaseSafetyOptions>()
            ?? new DatabaseSafetyOptions();

        if (string.IsNullOrWhiteSpace(safety.SnapshotSource))
        {
            throw new InvalidOperationException($"{SafetySectionName}:{nameof(safety.SnapshotSource)} is required.");
        }

        // A blank pattern matches every database name.
        if (string.IsNullOrWhiteSpace(safety.TargetNamePattern))
        {
            throw new InvalidOperationException($"{SafetySectionName}:{nameof(safety.TargetNamePattern)} is required.");
        }

        return safety;
    }

    private static void AddRepositories(this IServiceCollection services)
    {
        // The assembly is named because a scan of loaded assemblies can miss it.
        var repositories = typeof(AdventureWorksDbContext).Assembly
            .GetTypes()
            .Where(type => type.IsDefined(typeof(ServiceLifetimeScopedAttribute), inherit: false));

        foreach (var repository in repositories)
        {
            var contract = repository.GetInterface($"I{repository.Name}")
                ?? throw new InvalidOperationException($"{repository.Name} has no I{repository.Name} interface.");
            services.AddScoped(contract, repository);

            var writableContracts = repository.GetInterfaces().Where(i =>
                i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IAsyncRepository<>));

            foreach (var writable in writableContracts)
            {
                services.AddScoped(writable, provider => provider.GetRequiredService(contract));
            }
        }
    }
}
