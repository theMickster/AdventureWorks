using System.Text.Json;
using System.Text.Json.Nodes;
using AdventureWorks.Seeder.Pipeline;

namespace AdventureWorks.Seeder.Presets;

/// <summary>
/// A recipe that presets can use by name.
/// </summary>
public sealed class RecipeRegistration
{
    private readonly Action<RecipeBuilder, JsonObject, JsonSerializerOptions> _addSteps;

    private RecipeRegistration(string name, Action<RecipeBuilder, JsonObject, JsonSerializerOptions> addSteps)
    {
        Name = name;
        _addSteps = addSteps;
    }

    public string Name { get; }

    /// <param name="name">The name a preset uses for the recipe.</param>
    /// <param name="addSteps">Adds the recipe's steps, using the arguments from the preset.</param>
    /// <typeparam name="TArguments">The type the preset's arguments are read as.</typeparam>
    public static RecipeRegistration Create<TArguments>(string name, Action<RecipeBuilder, TArguments> addSteps)
        where TArguments : notnull
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(addSteps);

        return new RecipeRegistration(name, (builder, arguments, options) =>
            addSteps(builder, arguments.Deserialize<TArguments>(options)!));
    }

    /// <exception cref="JsonException">The arguments do not match the recipe's argument type.</exception>
    internal void AddSteps(RecipeBuilder builder, JsonObject arguments, JsonSerializerOptions options) =>
        _addSteps(builder, arguments, options);
}
