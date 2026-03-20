namespace AdventureWorks.Seeder.Registration;

/// <summary>
/// The choices made for one run.
/// </summary>
public sealed record SeederRunOptions
{
    public required string TargetConnectionStringName { get; init; }

    /// <summary>
    /// Replaces the recipe's default seed when it is set.
    /// </summary>
    public int? Seed { get; init; }

    public bool MangleUniqueValues { get; init; }

    /// <summary>
    /// Writing to the dev database also needs the setting <c>DatabaseSafety:AllowDevDatabase</c>.
    /// </summary>
    public bool AllowDevDatabaseForRun { get; init; }
}
