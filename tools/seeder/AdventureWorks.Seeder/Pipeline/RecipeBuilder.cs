namespace AdventureWorks.Seeder.Pipeline;

/// <summary>
/// Collects the steps of a recipe in the order they are added.
/// </summary>
public sealed class RecipeBuilder
{
    private readonly string _name;
    private readonly List<RecipeStep> _steps = [];

    public RecipeBuilder(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _name = name;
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

        return new Recipe(_name, [.. _steps]);
    }
}
