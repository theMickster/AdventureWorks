using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.IntegrationTests.Setup;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Text.Json;

namespace AdventureWorks.IntegrationTests.Endpoints;

/// <summary>
/// Integration tests for GET /api/v1/products/{id}/components.
/// </summary>
/// <remarks>
/// The database is shared, so the IDs from 910000 to 910999 belong to this class alone.
/// </remarks>
[ExcludeFromCodeCoverage]
public sealed class ProductComponentsEndpointTests(CustomWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task GetAsync_Assembly_Returns200WithOneRowPerPath()
    {
        // 910001 = 2 x 910002, which holds 3 x 910003
        await SeedProductsAsync(910001, 910002, 910003);
        await SeedRowsAsync(
            Row(910001, 910001, 910002, quantity: 2m),
            Row(910002, 910002, 910003, quantity: 3m, endDate: new DateTime(2030, 1, 1)));

        var rows = await GetRowsAsync("/api/v1.0/products/910001/components");

        rows.GetArrayLength().Should().Be(2);
        var row = rows[1];
        row.GetProperty("parentProductId").GetInt32().Should().Be(910002);
        row.GetProperty("componentId").GetInt32().Should().Be(910003);
        row.GetProperty("componentName").GetString().Should().Be("Component Test 910003");
        row.GetProperty("level").GetInt32().Should().Be(2);
        row.GetProperty("path").EnumerateArray().Select(x => x.GetInt32()).Should().Equal(910001, 910002, 910003);
        row.GetProperty("perAssemblyQty").GetDecimal().Should().Be(3m);
        row.GetProperty("extendedQty").GetDecimal().Should().Be(6m);
        row.GetProperty("unitMeasureCode").GetString().Should().Be("EA");
        row.GetProperty("startDate").GetDateTime().Should().Be(new DateTime(2010, 3, 4));
        row.GetProperty("endDate").GetDateTime().Should().Be(new DateTime(2030, 1, 1));
    }

    [Fact]
    public async Task GetAsync_WithDepthAndAsOf_LimitsTheRows()
    {
        await SeedProductsAsync(910011, 910012, 910013);
        await SeedRowsAsync(Row(910011, 910011, 910012), Row(910012, 910012, 910013));

        var direct = await GetRowsAsync("/api/v1.0/products/910011/components?depth=1");
        var beforeStart = await GetRowsAsync("/api/v1.0/products/910011/components?asOf=2010-03-03");

        direct.EnumerateArray().Should().ContainSingle()
            .Which.GetProperty("componentId").GetInt32().Should().Be(910012);
        beforeStart.GetArrayLength().Should().Be(0);
    }

    [Fact]
    public async Task GetAsync_ProductWithoutComponents_Returns200WithEmptyArray()
    {
        await SeedProductsAsync(910021);

        var rows = await GetRowsAsync("/api/v1.0/products/910021/components");

        rows.GetArrayLength().Should().Be(0);
    }

    [Fact]
    public async Task GetAsync_Cycle_Returns409NamingTheProduct()
    {
        await SeedProductsAsync(910031, 910032);
        await SeedRowsAsync(Row(910031, 910031, 910032), Row(910032, 910032, 910031));

        var response = await CreateAuthenticatedClient()
            .GetAsync("/api/v1.0/products/910031/components", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))
            .Should().Contain("cycle at product 910031");
    }

    [Theory]
    [InlineData("9999999/components", HttpStatusCode.NotFound)]
    [InlineData("0/components", HttpStatusCode.BadRequest)]
    [InlineData("9999999/components?depth=26", HttpStatusCode.BadRequest)]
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
            .GetAsync("/api/v1.0/products/910001/components", TestContext.Current.CancellationToken);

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
        context.Products.AddRange(productIds.Select(id => new Product { ProductId = id, Name = $"Component Test {id}" }));
        return Task.CompletedTask;
    });

    private Task SeedRowsAsync(params BillOfMaterials[] rows) => SeedAsync(context =>
    {
        context.BillsOfMaterials.AddRange(rows);
        return Task.CompletedTask;
    });

    private static BillOfMaterials Row(
        int id,
        int assemblyId,
        int componentId,
        decimal quantity = 1m,
        DateTime? endDate = null) => new()
        {
            BillOfMaterialsId = id,
            ProductAssemblyId = assemblyId,
            ComponentId = componentId,
            PerAssemblyQty = quantity,
            UnitMeasureCode = "EA",
            StartDate = new DateTime(2010, 3, 4),
            EndDate = endDate
        };
}
