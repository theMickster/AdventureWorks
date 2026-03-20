using AdventureWorks.Seeder.Exceptions;
using AdventureWorks.Seeder.Mangling;

namespace AdventureWorks.Seeder.Pipeline;

/// <summary>
/// Runs a recipe: the safety guard, then the steps one at a time, then the committer.
/// </summary>
public sealed class RecipeExecutor
{
    private readonly SeederTargetGuard _guard;
    private readonly ICommitter _committer;
    private readonly IManglerService _mangler;
    private readonly int? _runSeed;

    internal RecipeExecutor(SeederTargetGuard guard, ICommitter committer, IManglerService mangler, int? runSeed)
    {
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(committer);
        ArgumentNullException.ThrowIfNull(mangler);
        _guard = guard;
        _committer = committer;
        _mangler = mangler;
        _runSeed = runSeed;
    }

    /// <summary>
    /// Runs <paramref name="recipe"/> against the registered target.
    /// </summary>
    /// <returns>The number of rows saved per entity type.</returns>
    /// <exception cref="UnsafeTargetException">The safety guard refused the target.</exception>
    /// <exception cref="RecipeStepException">A step threw.</exception>
    /// <exception cref="CommitException">A save failed, and the rows saved before it remain.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="ct"/> was cancelled.</exception>
    public async Task<IReadOnlyDictionary<Type, int>> RunAsync(Recipe recipe, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(recipe);

        await _guard.EnsureSafeAsync(ct);

        var context = new SeederContext(_runSeed ?? recipe.DefaultSeed, _mangler);

        foreach (var (step, stepNumber) in recipe.Steps.Select((step, i) => (step, i + 1)))
        {
            ct.ThrowIfCancellationRequested();

            try
            {
                await step.RunAsync(context, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                throw new RecipeStepException(recipe.Name, step.Name, stepNumber, ex);
            }
        }

        ct.ThrowIfCancellationRequested();
        return await _committer.CommitAsync(context, ct);
    }
}
