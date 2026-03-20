using System.Reflection;
using System.Text.Json;
using AdventureWorks.Seeder.Exceptions;
using AdventureWorks.Seeder.Pipeline;

namespace AdventureWorks.Seeder.Presets;

/// <summary>
/// Turns the JSON presets embedded in an assembly into recipes.
/// A preset's name is its path under <c>Presets/</c>, with dots for separators and no extension.
/// </summary>
public sealed class PresetLoader
{
    private const string ResourcePrefix = "Presets/";
    private const string ResourceExtension = ".json";

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerOptions.Strict)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private readonly Assembly _presetAssembly;
    private readonly Dictionary<string, string> _resourceNames;
    private readonly Dictionary<string, RecipeRegistration> _recipes;

    public PresetLoader(Assembly presetAssembly, IEnumerable<RecipeRegistration> recipes)
    {
        ArgumentNullException.ThrowIfNull(presetAssembly);
        ArgumentNullException.ThrowIfNull(recipes);
        _presetAssembly = presetAssembly;
        _resourceNames = presetAssembly.GetManifestResourceNames()
            .Where(resource => resource.StartsWith(ResourcePrefix, StringComparison.Ordinal))
            .ToDictionary(ToPresetName);
        _recipes = recipes.ToDictionary(recipe => recipe.Name);
    }

    public IReadOnlyCollection<string> PresetNames => _resourceNames.Keys;

    /// <summary>
    /// Creates the recipe that a preset describes.
    /// </summary>
    /// <exception cref="PresetException">The preset or one of its recipes does not exist, or its JSON is not valid.</exception>
    /// <exception cref="InvalidOperationException">The preset has no recipes.</exception>
    public Recipe Load(string presetName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(presetName);

        if (!_resourceNames.TryGetValue(presetName, out var resourceName))
        {
            throw new PresetException(
                presetName, $"Preset '{presetName}' does not exist. Valid presets: {Describe(PresetNames)}.");
        }

        try
        {
            var definition = Read(resourceName);
            var builder = new RecipeBuilder(presetName, definition.DefaultSeed);

            foreach (var recipe in definition.Recipes)
            {
                FindRecipe(presetName, recipe.Name).AddSteps(builder, recipe.Arguments, SerializerOptions);
            }

            return builder.Build();
        }
        catch (JsonException ex)
        {
            throw new PresetException(presetName, $"Preset '{presetName}' is not valid. {ex.Message}", ex);
        }
    }

    private PresetDefinition Read(string resourceName)
    {
        using var stream = _presetAssembly.GetManifestResourceStream(resourceName)!;
        var definition = JsonSerializer.Deserialize<PresetDefinition>(stream, SerializerOptions);

        // The serializer accepts a null file and null list items, even with the strict options.
        if (definition is null || definition.Recipes.Contains(null!))
        {
            throw new JsonException("The preset and its recipes cannot be null.");
        }

        return definition;
    }

    private RecipeRegistration FindRecipe(string presetName, string recipeName) =>
        _recipes.GetValueOrDefault(recipeName)
            ?? throw new PresetException(
                presetName,
                $"Preset '{presetName}' uses the unknown recipe '{recipeName}'. Valid recipes: {Describe(_recipes.Keys)}.");

    // A Windows build embeds the folders with backslashes.
    private static string ToPresetName(string resourceName) =>
        resourceName[ResourcePrefix.Length..^ResourceExtension.Length].Replace('\\', '.').Replace('/', '.');

    private static string Describe(IReadOnlyCollection<string> names) =>
        names.Count == 0 ? "none" : string.Join(", ", names.Order(StringComparer.Ordinal));
}
