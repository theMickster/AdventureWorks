namespace AdventureWorks.Seeder.Pipeline;

/// <summary>
/// One entry in a recipe, which lets synchronous and asynchronous steps share a list.
/// </summary>
internal sealed record RecipeStep(string Name, Func<SeederContext, CancellationToken, Task> RunAsync);
