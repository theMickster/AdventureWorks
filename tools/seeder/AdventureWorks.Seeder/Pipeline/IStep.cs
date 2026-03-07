namespace AdventureWorks.Seeder.Pipeline;

/// <summary>
/// A synchronous unit of work in a recipe.
/// </summary>
public interface IStep
{
    void Execute(SeederContext context);
}
