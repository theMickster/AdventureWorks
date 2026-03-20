namespace AdventureWorks.Seeder.Pipeline;

/// <summary>
/// Collects the steps of a recipe in the order they are added.
/// </summary>
public sealed class RecipeBuilder
{
    private readonly string _name;
    private readonly int _defaultSeed;
    private readonly List<RecipeStep> _steps = [];

    /// <param name="name">The name that errors report.</param>
    /// <param name="defaultSeed">The seed for a run that does not set one.</param>
    public RecipeBuilder(string name, int defaultSeed = 0)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _name = name;
        _defaultSeed = defaultSeed;
    }

    public RecipeBuilder AddStep(IStep step)
    {
        ArgumentNullException.ThrowIfNull(step);
        _steps.Add(new RecipeStep(step.GetType().Name, (context, _) =>
        {
            step.Execute(context);
            return Task.CompletedTask;
        }));
        return this;
    }

    public RecipeBuilder AddAsyncStep(IAsyncStep step)
    {
        ArgumentNullException.ThrowIfNull(step);
        _steps.Add(new RecipeStep(step.GetType().Name, step.ExecuteAsync));
        return this;
    }

    /// <summary>
    /// Creates the recipe. Steps added afterwards do not change it.
    /// </summary>
    /// <exception cref="InvalidOperationException">The recipe has no steps.</exception>
    public Recipe Build()
    {
        if (_steps.Count == 0)
        {
            throw new InvalidOperationException($"Recipe '{_name}' has no steps.");
        }

        return new Recipe(_name, _defaultSeed, [.. _steps]);
    }
}
