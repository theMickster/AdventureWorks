using AdventureWorks.Common.Constants;
using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.Infrastructure.Persistence.DbContexts;
using AdventureWorks.IntegrationTests.Setup;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;

namespace AdventureWorks.IntegrationTests.AuthGate;

/// <summary>
/// Calls every write endpoint with each role, so a policy that admits the wrong role fails here.
/// </summary>
/// <remarks>
/// The requests in the role tests carry no body and name records that do not exist, so none of them changes data.
/// </remarks>
[ExcludeFromCodeCoverage]
public sealed class WriteEndpointRoleTests(CustomWebApplicationFactory factory) : IntegrationTestBase(factory)
{
    private const string NoRole = "";

    private static readonly string[] _hr = [AuthorizationConstants.HrRole];
    private static readonly string[] _sales = [AuthorizationConstants.SalesRole];
    private static readonly string[] _production = [AuthorizationConstants.ProductionRole];
    private static readonly string[] _hrOrSales = [AuthorizationConstants.HrRole, AuthorizationConstants.SalesRole];

    private static readonly string[] _salesOrProduction =
        [AuthorizationConstants.SalesRole, AuthorizationConstants.ProductionRole];

    private static readonly string[] _callersWithoutAdmin =
    [
        AuthorizationConstants.HrRole,
        AuthorizationConstants.SalesRole,
        AuthorizationConstants.BuyerRole,
        AuthorizationConstants.ProductionRole,
        NoRole,
    ];

    private static readonly (string Method, string Route, string[] Roles)[] _writeEndpoints =
    [
        ("POST", "departments", _hr),
        ("PUT", "departments/999999", _hr),
        ("POST", "employees", _hr),
        ("PUT", "employees/999999", _hr),
        ("PATCH", "employees/999999", _hr),
        ("PUT", "employees/999999/addresses/999999", _hr),
        ("PATCH", "employees/999999/addresses/999999", _hr),
        ("POST", "employees/999999/lifecycle/hire", _hr),
        ("POST", "employees/999999/lifecycle/terminate", _hr),
        ("POST", "employees/999999/lifecycle/rehire", _hr),
        ("POST", "employees/999999/department-transfers", _hr),
        ("POST", "employees/999999/pay-changes", _hr),

        ("POST", "salespersons", _sales),
        ("PUT", "salespersons/999999", _sales),
        ("PATCH", "salespersons/999999/sales-config", _sales),
        ("POST", "stores", _sales),
        ("PUT", "stores/999999", _sales),
        ("PATCH", "stores/999999", _sales),
        ("POST", "stores/999999/addresses", _sales),
        ("PATCH", "stores/999999/addresses/999999/999999", _sales),
        ("DELETE", "stores/999999/addresses/999999/999999", _sales),
        ("POST", "stores/999999/contacts", _sales),
        ("PATCH", "stores/999999/contacts/999999/999999", _sales),
        ("DELETE", "stores/999999/contacts/999999/999999", _sales),
        ("POST", "stores/999999/sales-person-assignments", _sales),
        ("POST", "special-offers", _sales),
        ("PUT", "special-offers/999999", _sales),
        ("POST", "special-offers/999999/products", _sales),
        ("DELETE", "special-offers/999999/products/999999", _sales),

        ("POST", "products", _production),
        ("PUT", "products/999999", _production),

        ("POST", "addresses", _hrOrSales),
        ("PUT", "addresses/999999", _hrOrSales),
        ("POST", "persons/999999/emails", _hrOrSales),
        ("PUT", "persons/999999/emails/999999", _hrOrSales),
        ("DELETE", "persons/999999/emails/999999", _hrOrSales),
        ("POST", "persons/999999/phones", _hrOrSales),
        ("PUT", "persons/999999/phones/999999", _hrOrSales),
        ("DELETE", "persons/999999/phones/999999", _hrOrSales),

        ("POST", "product-reviews", _salesOrProduction),
        ("PUT", "product-reviews/999999", _salesOrProduction),
        ("DELETE", "product-reviews/999999", _salesOrProduction),
    ];

    public static TheoryData<string, string> Endpoints()
    {
        var data = new TheoryData<string, string>();
        foreach (var (method, route, _) in _writeEndpoints)
        {
            data.Add(method, route);
        }

        return data;
    }

    public static TheoryData<string, string, string> EndpointsWithAnAllowedRole()
    {
        var data = new TheoryData<string, string, string>();
        foreach (var (method, route, roles) in _writeEndpoints)
        {
            foreach (var role in roles.Append(AuthorizationConstants.AdminRole))
            {
                data.Add(method, route, role);
            }
        }

        return data;
    }

    public static TheoryData<string, string, string> EndpointsWithARefusedRole()
    {
        var data = new TheoryData<string, string, string>();
        foreach (var (method, route, roles) in _writeEndpoints)
        {
            foreach (var role in _callersWithoutAdmin.Except(roles))
            {
                data.Add(method, route, role);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(EndpointsWithAnAllowedRole))]
    public async Task Write_UserWithAnAllowedRole_PassesAuthorization(string method, string route, string role)
    {
        var status = await SendAsync(CreateClientWithRoles(role), method, route);

        status.Should().NotBe(HttpStatusCode.Unauthorized).And.NotBe(HttpStatusCode.Forbidden);
    }

    [Theory]
    [MemberData(nameof(EndpointsWithARefusedRole))]
    public async Task Write_UserWithoutAnAllowedRole_Returns403(string method, string route, string role)
    {
        var status = await SendAsync(CreateClientWithRoles(role), method, route);

        status.Should().Be(HttpStatusCode.Forbidden);
    }

    [Theory]
    [MemberData(nameof(Endpoints))]
    public async Task Write_NoToken_Returns401(string method, string route)
    {
        var status = await SendAsync(CreateAnonymousClient(), method, route);

        status.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("employees/search")]
    [InlineData("products/search")]
    [InlineData("salespersons/search")]
    [InlineData("stores/search")]
    [InlineData("sales-orders/search")]
    [InlineData("sales-orders/analytics")]
    public async Task ReadOnlyPost_UserWithNoRole_Returns200(string route)
    {
        var response = await CreateClientWithRoles().PostAsJsonAsync(
            $"/api/v1.0/{route}", new { }, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task PutProduct_UserWithProductionRole_UpdatesTheProduct()
    {
        const int productId = 916701;
        await SeedProductAsync(productId);

        var response = await PutProductAsync(
            CreateClientWithRoles(AuthorizationConstants.ProductionRole), productId, "Renamed by Production");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ReadProductNameAsync(productId)).Should().Be("Renamed by Production");
    }

    [Fact]
    public async Task PutProduct_UserWithOnlySalesRole_Returns403AndLeavesTheProduct()
    {
        const int productId = 916702;
        await SeedProductAsync(productId);

        var response = await PutProductAsync(
            CreateClientWithRoles(AuthorizationConstants.SalesRole), productId, "Renamed by Sales");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await ReadProductNameAsync(productId)).Should().Be(SeededName(productId));
    }

    private static async Task<HttpStatusCode> SendAsync(HttpClient client, string method, string route)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), $"/api/v1.0/{route}");

        var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        return response.StatusCode;
    }

    private static string SeededName(int productId) => $"Role Test Product {productId}";

    private Task SeedProductAsync(int productId) => SeedAsync(context =>
    {
        context.Products.Add(new Product { ProductId = productId, Name = SeededName(productId) });
        return Task.CompletedTask;
    });

    private static Task<HttpResponseMessage> PutProductAsync(HttpClient client, int productId, string name) =>
        client.PutAsJsonAsync(
            $"/api/v1.0/products/{productId}",
            new
            {
                id = productId,
                name,
                productNumber = $"RT-{productId}",
                safetyStockLevel = 100,
                reorderPoint = 75,
                standardCost = 10m,
                listPrice = 20m,
                daysToManufacture = 1,
                sellStartDate = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            },
            TestContext.Current.CancellationToken);

    private async Task<string> ReadProductNameAsync(int productId)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AdventureWorksDbContext>();

        var product = await context.Products
            .AsNoTracking()
            .SingleAsync(x => x.ProductId == productId, TestContext.Current.CancellationToken);

        return product.Name;
    }
}
