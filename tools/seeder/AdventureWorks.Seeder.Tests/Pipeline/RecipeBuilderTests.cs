using AdventureWorks.Seeder.Pipeline;
using FluentAssertions;
using Xunit;

namespace AdventureWorks.Seeder.Tests.Pipeline;

public sealed class RecipeBuilderTests
{
    [Fact]
    public void Build_NoSteps_ThrowsNamingTheRecipe()
    {
        var act = () => new RecipeBuilder("empty-recipe").Build();

        act.Should().Throw<InvalidOperationException>().WithMessage("*empty-recipe*");
    }
}
