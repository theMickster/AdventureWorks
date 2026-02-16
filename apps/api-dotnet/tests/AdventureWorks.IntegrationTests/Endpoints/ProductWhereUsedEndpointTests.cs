using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.IntegrationTests.Setup;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Text.Json;

namespace AdventureWorks.IntegrationTests.Endpoints;

/// <summary>
/// Integration tests for GET /api/v1/products/{id}/where-used.
/// </summary>
/// <remarks>
/// The database is shared, so the IDs from 911000 to 911999 belong to this class alone.
/// </remarks>
[ExcludeFromCodeCoverage]
public sealed class ProductWhereUsedEndpointTests(CustomWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task GetAsync_UsedProduct_Returns200WithOneRowPerPath()
    {
        // 911001 = 2 x 911002, which holds 3 x 911003
        await SeedProductsAsync(911001, 911002, 911003);
        await SeedRowsAsync(
            Row(911001, 911001, 911002, quantity: 2m),
            Row(911002, 911002, 911003, quantity: 3m));

        var rows = await GetRowsAsync("/api/v1.0/products/911003/where-used");

        rows.GetArrayLength().Should().Be(2);
        rows[0].GetProperty("assemblyId").GetInt32().Should().Be(911002);
        var row = rows[1];
        row.GetProperty("assemblyId").GetInt32().Should().Be(911001);
        row.GetProperty("assemblyName").GetString().Should().Be("Where Used Test 911001");
        row.GetProperty("level").GetInt32().Should().Be(2);
        row.GetProperty("path").EnumerateArray().Select(x => x.GetInt32()).Should().Equal(911001, 911002, 911003);
        row.GetProperty("extendedQty").GetDecimal().Should().Be(6m);
    }

    [Fact]
    public async Task GetAsync_AsOfBeforeTheStartDate_Returns200WithEmptyArray()
    {
        await SeedProductsAsync(911011, 911012);
        await SeedRowsAsync(Row(911011, 911011, 911012));

        var rows = await GetRowsAsync("/api/v1.0/products/911012/where-used?asOf=2010-03-03");

        rows.GetArrayLength().Should().Be(0);
    }

    [Fact]
    public async Task GetAsync_UnusedProduct_Returns200WithEmptyArray()
    {
        await SeedProductsAsync(911021);

        var rows = await GetRowsAsync("/api/v1.0/products/911021/where-used");

        rows.GetArrayLength().Should().Be(0);
    }

    [Fact]
    public async Task GetAsync_Cycle_Returns409NamingTheProduct()
    {
        await SeedProductsAsync(911031, 911032);
        await SeedRowsAsync(Row(911031, 911031, 911032), Row(911032, 911032, 911031));

        var response = await CreateAuthenticatedClient()
            .GetAsync("/api/v1.0/products/911031/where-used", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))
            .Should().Contain("cycle at product 911031");
    }

    [Theory]
    [InlineData("9999999/where-used", HttpStatusCode.NotFound)]
    [InlineData("0/where-used", HttpStatusCode.BadRequest)]
    public async Task GetAsync_InvalidRequest_ReturnsError(string path, HttpStatusCode expected)
    {
        var response = await CreateAuthenticatedClient()
            .GetAsync($"/api/v1.0/products/{path}", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(expected);
    }

    [Fact]
    public async Task GetAsync_WithoutAuth_Returns401()
    {
        var response = await CreateAnonymousClient()
            .GetAsync("/api/v1.0/products/911001/where-used", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private async Task<JsonElement> GetRowsAsync(string url)
    {
        var response = await CreateAuthenticatedClient().GetAsync(url, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private Task SeedProductsAsync(params int[] productIds) => SeedAsync(context =>
    {
        context.Products.AddRange(productIds.Select(id => new Product { ProductId = id, Name = $"Where Used Test {id}" }));
        return Task.CompletedTask;
    });

    private Task SeedRowsAsync(params BillOfMaterials[] rows) => SeedAsync(context =>
    {
        context.BillsOfMaterials.AddRange(rows);
        return Task.CompletedTask;
    });

    private static BillOfMaterials Row(int id, int assemblyId, int componentId, decimal quantity = 1m) => new()
    {
        BillOfMaterialsId = id,
        ProductAssemblyId = assemblyId,
        ComponentId = componentId,
        PerAssemblyQty = quantity,
        UnitMeasureCode = "EA",
        StartDate = new DateTime(2010, 3, 4)
    };
}
