namespace AdventureWorks.Seeder.Exceptions;

/// <summary>
/// A step threw. The later steps and the committer did not run.
/// </summary>
public sealed class RecipeStepException : InvalidOperationException
{
    public RecipeStepException(string recipeName, string stepName, int stepNumber, Exception innerException)
        : base($"Step {stepNumber} ({stepName}) of recipe '{recipeName}' failed.", innerException)
    {
        RecipeName = recipeName;
        StepName = stepName;
        StepNumber = stepNumber;
    }

    public string RecipeName { get; }

    public string StepName { get; }

    public int StepNumber { get; }
}
