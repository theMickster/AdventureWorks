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

    [Fact]
    public void ListAssemblies_returns_direct_and_indirect_parents_with_the_path_from_the_assembly_down()
    {
        var result = BillOfMaterialsWalker.ListAssemblies(3, [Line(1, 2, 2m), Line(2, 3, 3m), Line(3, 4)]);

        result.Select(x => (x.AssemblyId, x.AssemblyName, x.Level, x.ExtendedQty))
            .Should().Equal((2, "Product 2", 1, 3m), (1, "Product 1", 2, 6m));
        result[0].Path.Should().Equal(2, 3);
        result[1].Path.Should().Equal(1, 2, 3);
    }

    [Fact]
    public void ListAssemblies_returns_every_component_path_with_the_same_quantity()
    {
        // Product 9 is used twice by assembly 1 through subassemblies, and once directly
        BillOfMaterialsLine[] lines =
            [Line(1, 2, 2m), Line(1, 3, 3m), Line(2, 9, 4m), Line(3, 9, 5m), Line(1, 9, 7m), Line(9, 10, 0.5m)];

        var components = BillOfMaterialsWalker.ListComponents(1, lines, 25);

        foreach (var componentId in components.Select(x => x.ComponentId).Distinct())
        {
            var expected = components.Where(x => x.ComponentId == componentId)
                .Select(x => (string.Join('/', x.Path), x.ExtendedQty));

            var actual = BillOfMaterialsWalker.ListAssemblies(componentId, lines)
                .Where(x => x.AssemblyId == 1)
                .Select(x => (string.Join('/', x.Path), x.ExtendedQty));

            actual.Should().BeEquivalentTo(expected);
        }
    }

    [Fact]
    public void ListAssemblies_throws_and_names_the_product_where_the_cycle_closes()
    {
        var act = () => BillOfMaterialsWalker.ListAssemblies(3, [Line(1, 2), Line(2, 1), Line(2, 3)]);

        act.Should().Throw<ConflictException>().WithMessage("The bill of materials has a cycle at product 2.");
    }

    private static BillOfMaterialsLine Line(int assemblyId, int componentId, decimal quantity = 1m) =>
        new(assemblyId, $"Product {assemblyId}", componentId, $"Product {componentId}", quantity, "EA", new DateTime(2010, 1, 1), null);
}
