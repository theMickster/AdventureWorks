namespace AdventureWorks.Seeder.Pipeline;

/// <summary>
/// A named list of steps. <see cref="RecipeBuilder"/> creates it.
/// </summary>
public sealed class Recipe
{
    internal Recipe(string name, int defaultSeed, IReadOnlyList<RecipeStep> steps)
    {
        Name = name;
        DefaultSeed = defaultSeed;
        Steps = steps;
    }

    public string Name { get; }

    internal int DefaultSeed { get; }

    internal IReadOnlyList<RecipeStep> Steps { get; }
}
