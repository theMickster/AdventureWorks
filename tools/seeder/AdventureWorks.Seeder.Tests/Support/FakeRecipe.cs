using AdventureWorks.Domain.Entities.Person;
using AdventureWorks.Seeder.Pipeline;
using AdventureWorks.Seeder.Presets;

namespace AdventureWorks.Seeder.Tests.Support;

/// <summary>
/// A recipe for the test presets. It adds blank addresses.
/// </summary>
internal static class FakeRecipe
{
    public const string Name = "fake-addresses";

    public static RecipeRegistration Registration { get; } =
        RecipeRegistration.Create<Arguments>(Name, (builder, arguments) => builder.AddStep(new Step(arguments.Count)));

    private sealed record Arguments
    {
        public required int Count { get; init; }
    }

    private sealed class Step(int count) : IStep
    {
        public void Execute(SeederContext context)
        {
            for (var i = 0; i < count; i++)
            {
                context.AddPendingEntity(new AddressEntity());
            }
        }
    }
}
