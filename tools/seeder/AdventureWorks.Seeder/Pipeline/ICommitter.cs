namespace AdventureWorks.Seeder.Pipeline;

/// <summary>
/// Saves the entities of a run. It is the only part of a run that writes to the database.
/// </summary>
public interface ICommitter
{
    Task CommitAsync(SeederContext context, CancellationToken ct);
}
