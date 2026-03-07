namespace AdventureWorks.Seeder.Pipeline;

/// <summary>
/// An asynchronous unit of work in a recipe.
/// </summary>
public interface IAsyncStep
{
    Task ExecuteAsync(SeederContext context, CancellationToken ct);
}
