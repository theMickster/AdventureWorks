using AdventureWorks.Application.Exceptions;
using AdventureWorks.Application.Features.Production;
using AdventureWorks.Application.PersistenceContracts.Repositories.Production;
using FluentAssertions;

namespace AdventureWorks.UnitTests.Application.Features.Production;

public sealed class BillOfMaterialsWalkerTests
{
    [Fact]
    public void ListComponents_multiplies_quantities_along_each_path()
    {
        var result = BillOfMaterialsWalker.ListComponents(1, [Line(1, 2, 2m), Line(2, 3, 3m), Line(3, 4, 0.5m)], 25);

        result.Select(x => (x.ParentProductId, x.ComponentId, x.Level, x.ExtendedQty))
            .Should().Equal((1, 2, 1, 2m), (2, 3, 2, 6m), (3, 4, 3, 3m));
        result[^1].Path.Should().Equal(1, 2, 3, 4);
        result[^1].PerAssemblyQty.Should().Be(0.5m);
    }

    [Fact]
    public void ListComponents_returns_a_shared_component_once_per_path_in_level_order()
    {
        // Product 9 sits under both subassemblies, which is reuse and not a cycle
        var result = BillOfMaterialsWalker.ListComponents(
            1,
            [Line(3, 9, 5m), Line(1, 3, 1m), Line(2, 9, 4m), Line(1, 2, 2m)],
            25);

        result.Select(x => x.Level).Should().Equal(1, 1, 2, 2);
        result.Select(x => string.Join('/', x.Path)).Should().Equal("1/2", "1/3", "1/2/9", "1/3/9");
        result.Where(x => x.ComponentId == 9).Select(x => x.ExtendedQty).Should().Equal(8m, 5m);
    }

    [Theory]
    [InlineData(1, new[] { 2 })]
    [InlineData(2, new[] { 2, 3 })]
    [InlineData(25, new[] { 2, 3, 4 })]
    public void ListComponents_stops_at_the_requested_depth(int maxDepth, int[] expectedComponents)
    {
        var result = BillOfMaterialsWalker.ListComponents(1, [Line(1, 2), Line(2, 3), Line(3, 4)], maxDepth);

        result.Select(x => x.ComponentId).Should().Equal(expectedComponents);
    }

    [Theory]
    [InlineData(1, 2, 2, 1, 1)] // 1 -> 2 -> 1
    [InlineData(1, 2, 2, 2, 2)] // below the root: 1 -> 2 -> 2
    [InlineData(1, 1, 3, 4, 1)] // a product that contains itself
    public void ListComponents_throws_and_names_the_product_where_the_cycle_closes(
        int firstAssembly,
        int firstComponent,
        int secondAssembly,
        int secondComponent,
        int cycleProduct)
    {
        var act = () => BillOfMaterialsWalker.ListComponents(
            1,
            [Line(firstAssembly, firstComponent), Line(secondAssembly, secondComponent)],
            25);

        act.Should().Throw<ConflictException>()
            .WithMessage($"The bill of materials has a cycle at product {cycleProduct}.");
    }

    private static BillOfMaterialsLine Line(int assemblyId, int componentId, decimal quantity = 1m) =>
        new(assemblyId, componentId, $"Product {componentId}", quantity, "EA", new DateTime(2010, 1, 1), null);
}
