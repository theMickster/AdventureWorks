using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace AdventureWorks.Seeder.Presets;

/// <summary>
/// The contents of a preset file. A field added here also goes in <c>preset.schema.json</c>.
/// </summary>
internal sealed record PresetDefinition
{
    [JsonPropertyName("$schema")]
    public required string Schema { get; init; }

    public required string Description { get; init; }

    public required int DefaultSeed { get; init; }

    public required IReadOnlyList<PresetRecipe> Recipes { get; init; }
}

/// <summary>
/// A recipe that a preset runs. The arguments stay as JSON until the recipe's argument type is known.
/// </summary>
internal sealed record PresetRecipe
{
    public required string Name { get; init; }

    public required JsonObject Arguments { get; init; }
}
