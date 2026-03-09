using Microsoft.Extensions.Configuration;

namespace AdventureWorks.Seeder.Tests.Support;

/// <summary>
/// Configuration for tests. These connection strings are placeholders that no test opens.
/// </summary>
internal static class SeederTestConfiguration
{
    public const string DevKey = "AdventureWorks";
    public const string E2EKey = "AdventureWorks_E2E";
    public const string LoadKey = "AdventureWorks_Load";

    public static string ConnectionString(string database) =>
        $"Server=test-sql;Database={database};Trusted_Connection=True;";

    public static IConfiguration Build(params (string Key, string? Value)[] overrides)
    {
        var values = new Dictionary<string, string?>
        {
            [$"ConnectionStrings:{DevKey}"] = ConnectionString(DevKey),
            [$"ConnectionStrings:{E2EKey}"] = ConnectionString(E2EKey),
            [$"ConnectionStrings:{LoadKey}"] = ConnectionString(LoadKey),
            ["DatabaseSafety:SnapshotSource"] = DevKey,
            ["DatabaseSafety:TargetNamePattern"] = "^AdventureWorks_(E2E|Test|Load|Integration)([A-Za-z0-9_]*)?$",
        };

        foreach (var (key, value) in overrides)
        {
            values[key] = value;
        }

        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }
}
