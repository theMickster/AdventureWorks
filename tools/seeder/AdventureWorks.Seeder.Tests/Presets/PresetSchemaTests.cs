using System.Reflection;
using AdventureWorks.Seeder.Presets;
using AdventureWorks.Seeder.Tests.Support;
using FluentAssertions;
using NJsonSchema;
using Xunit;

namespace AdventureWorks.Seeder.Tests.Presets;

public sealed class PresetSchemaTests
{
    private const string PresetPrefix = "Presets/";
    private const string InvalidPresetPrefix = "Presets/invalid/";

    private static readonly Assembly TestAssembly = typeof(PresetSchemaTests).Assembly;

    private static async Task<string> ReadAsync(Assembly assembly, string resourceName)
    {
        await using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"{resourceName} is not embedded in {assembly.GetName().Name}.");
        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync(TestContext.Current.CancellationToken);
    }

    private static async Task<JsonSchema> ReadSchemaAsync() =>
        await JsonSchema.FromJsonAsync(
            await ReadAsync(TestAssembly, "preset.schema.json"), TestContext.Current.CancellationToken);

    [Fact]
    public async Task Schema_EveryValidPreset_Matches()
    {
        var schema = await ReadSchemaAsync();
        var presets = new[] { typeof(PresetLoader).Assembly, TestAssembly }
            .SelectMany(assembly => assembly.GetManifestResourceNames()
                .Where(name => name.StartsWith(PresetPrefix, StringComparison.Ordinal)
                    && !name.StartsWith(InvalidPresetPrefix, StringComparison.Ordinal))
                .Select(name => (Assembly: assembly, Name: name)))
            .ToList();

        presets.Should().NotBeEmpty();
        foreach (var (assembly, name) in presets)
        {
            schema.Validate(await ReadAsync(assembly, name)).Should().BeEmpty($"{name} should match the schema");
        }
    }

    [Theory]
    [InlineData("misspelled-field")]
    [InlineData("missing-default-seed")]
    [InlineData("no-recipes")]
    [InlineData("null-recipe")]
    public async Task Schema_InvalidPreset_IsRejectedByTheSchemaAndTheLoader(string fileName)
    {
        var schema = await ReadSchemaAsync();
        var loader = new PresetLoader(TestAssembly, [FakeRecipe.Registration]);
        var presetName = $"invalid.{fileName}";

        var act = () => loader.Load(presetName);

        schema.Validate(await ReadAsync(TestAssembly, $"{InvalidPresetPrefix}{fileName}.json")).Should().NotBeEmpty();
        act.Should().Throw<InvalidOperationException>().WithMessage($"*'{presetName}'*");
    }
}
