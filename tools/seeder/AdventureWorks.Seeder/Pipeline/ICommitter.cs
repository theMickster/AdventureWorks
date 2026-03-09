namespace AdventureWorks.Seeder.Pipeline;

/// <summary>
/// Saves the entities of a run. It is the only part of a run that writes to the database.
/// </summary>
public interface ICommitter
{
    /// <returns>The number of rows saved per entity type.</returns>
    Task<IReadOnlyDictionary<Type, int>> CommitAsync(SeederContext context, CancellationToken ct);
}
