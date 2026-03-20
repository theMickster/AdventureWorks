using AdventureWorks.Seeder.Exceptions;
using AdventureWorks.Seeder.Presets;
using AdventureWorks.Seeder.Tests.Support;
using FluentAssertions;
using Xunit;

namespace AdventureWorks.Seeder.Tests.Presets;

public sealed class PresetLoaderTests
{
    private readonly PresetLoader _loader = new(typeof(PresetLoaderTests).Assembly, [FakeRecipe.Registration]);

    [Fact]
    public void Load_MisspelledArgument_ThrowsNamingThePresetAndTheProperty()
    {
        var act = () => _loader.Load("invalid.misspelled-argument");

        act.Should().Throw<PresetException>()
            .WithMessage("*'invalid.misspelled-argument'*'cuont'*")
            .Which.PresetName.Should().Be("invalid.misspelled-argument");
    }

    [Fact]
    public void Load_UnknownPreset_ThrowsListingTheValidNames()
    {
        var act = () => _loader.Load("unit-test.smal");

        act.Should().Throw<PresetException>()
            .WithMessage("*'unit-test.smal'*Valid presets:*unit-test.small*")
            .Which.PresetName.Should().Be("unit-test.smal");
    }

    [Fact]
    public void Load_UnknownRecipe_ThrowsListingTheValidNames()
    {
        var act = () => _loader.Load("invalid.unknown-recipe");

        act.Should().Throw<PresetException>()
            .WithMessage($"*'missing-recipe'*Valid recipes: {FakeRecipe.Name}.")
            .Which.PresetName.Should().Be("invalid.unknown-recipe");
    }
}
