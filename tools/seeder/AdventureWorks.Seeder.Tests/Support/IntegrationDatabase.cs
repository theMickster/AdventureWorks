using AdventureWorks.Connections;
using Microsoft.Extensions.Configuration;

namespace AdventureWorks.Seeder.Tests.Support;

/// <summary>
/// The SQL Server database the tests may write to, from user secrets or environment variables.
/// </summary>
internal static class IntegrationDatabase
{
    public const string Key = ConnectionNames.AdventureWorks_Integration;

    public static string? ConnectionString { get; } = new ConfigurationBuilder()
        .AddUserSecrets(typeof(IntegrationDatabase).Assembly, optional: true)
        .AddEnvironmentVariables()
        .Build()
        .GetConnectionString(Key);
}
