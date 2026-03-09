namespace AdventureWorks.Seeder.Exceptions;

/// <summary>
/// A save failed. The rows saved before it are still in the database.
/// </summary>
public sealed class CommitException : InvalidOperationException
{
    public CommitException(Type entityType, IReadOnlyDictionary<Type, int> savedCounts, Exception innerException)
        : base($"Saving {entityType.Name} failed. Rows saved and still in the database: {Describe(savedCounts)}.", innerException)
    {
        EntityType = entityType;
        SavedCounts = savedCounts;
    }

    public Type EntityType { get; }

    public IReadOnlyDictionary<Type, int> SavedCounts { get; }

    internal static string Describe(IReadOnlyDictionary<Type, int> savedCounts) =>
        savedCounts.Count == 0
            ? "none"
            : string.Join(", ", savedCounts.Select(saved => $"{saved.Key.Name} {saved.Value}"));
}
