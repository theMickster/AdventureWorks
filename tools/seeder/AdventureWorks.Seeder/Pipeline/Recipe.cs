namespace AdventureWorks.Seeder.Pipeline;

/// <summary>
/// A named list of steps. <see cref="RecipeBuilder"/> creates it.
/// </summary>
public sealed class Recipe
{
    internal Recipe(string name, IReadOnlyList<RecipeStep> steps)
    {
        Name = name;
        Steps = steps;
    }

    public string Name { get; }

    internal IReadOnlyList<RecipeStep> Steps { get; }
}
