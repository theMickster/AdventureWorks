using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.Infrastructure.Persistence.Repositories.Production;
using AdventureWorks.UnitTests.Setup;
using FluentAssertions;

namespace AdventureWorks.UnitTests.Persistence.Repositories.Production;

[ExcludeFromCodeCoverage]
public sealed class BillOfMaterialsRepositoryTests : PersistenceUnitTestBase
{
    private static readonly DateTime AsOf = new(2010, 6, 1);

    private readonly BillOfMaterialsRepository _sut;

    public BillOfMaterialsRepositoryTests()
    {
        _sut = new BillOfMaterialsRepository(DbContext);
    }

    [Fact]
    public async Task GetEffectiveLinesAsync_returns_rows_from_the_start_date_up_to_but_excluding_the_end_date()
    {
        SeedRow(componentId: 2, startDate: AsOf, endDate: null);
        SeedRow(componentId: 3, startDate: AsOf.AddDays(-30), endDate: AsOf.AddDays(1));
        SeedRow(componentId: 4, startDate: AsOf.AddDays(-30), endDate: AsOf);
        SeedRow(componentId: 5, startDate: AsOf.AddDays(-30), endDate: AsOf.AddDays(-1));
        SeedRow(componentId: 6, startDate: AsOf.AddDays(1), endDate: null);
        await DbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _sut.GetEffectiveLinesAsync(AsOf, TestContext.Current.CancellationToken);

        result.Select(x => x.ComponentId).Should().BeEquivalentTo([2, 3]);
    }

    [Fact]
    public async Task GetEffectiveLinesAsync_skips_rows_without_an_assembly_and_fills_the_product_names()
    {
        DbContext.Products.Add(new Product { ProductId = 1, Name = "Product 1" });
        SeedRow(componentId: 2, startDate: AsOf, endDate: null);
        SeedRow(componentId: 3, startDate: AsOf, endDate: null, assemblyId: null);
        await DbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _sut.GetEffectiveLinesAsync(AsOf, TestContext.Current.CancellationToken);

        var line = result.Should().ContainSingle().Subject;
        line.AssemblyId.Should().Be(1);
        line.AssemblyName.Should().Be("Product 1");
        line.ComponentName.Should().Be("Product 2");
        line.PerAssemblyQty.Should().Be(2.5m);
        line.UnitMeasureCode.Should().Be("EA");
    }

    private void SeedRow(int componentId, DateTime startDate, DateTime? endDate, int? assemblyId = 1)
    {
        DbContext.Products.Add(new Product { ProductId = componentId, Name = $"Product {componentId}" });
        DbContext.BillsOfMaterials.Add(new BillOfMaterials
        {
            BillOfMaterialsId = componentId,
            ProductAssemblyId = assemblyId,
            ComponentId = componentId,
            PerAssemblyQty = 2.5m,
            UnitMeasureCode = "EA",
            StartDate = startDate,
            EndDate = endDate
        });
    }
}
