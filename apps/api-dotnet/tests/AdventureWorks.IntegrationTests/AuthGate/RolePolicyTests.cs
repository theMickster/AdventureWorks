using AdventureWorks.Common.Constants;
using AdventureWorks.IntegrationTests.Setup;
using System.Net;

namespace AdventureWorks.IntegrationTests.AuthGate;

public sealed class RolePolicyTests(CustomWebApplicationFactory factory) : IntegrationTestBase(factory)
{
    private static readonly (string Route, string Role)[] _policies =
    [
        ("hr", AuthorizationConstants.HrRole),
        ("sales", AuthorizationConstants.SalesRole),
        ("buyer", AuthorizationConstants.BuyerRole),
        ("production", AuthorizationConstants.ProductionRole),
        ("admin", AuthorizationConstants.AdminRole),
    ];

    public static TheoryData<string> Routes() => new(_policies.Select(policy => policy.Route));

    public static TheoryData<string, string> RoutesWithTheirRole()
    {
        var data = new TheoryData<string, string>();
        foreach (var (route, role) in _policies)
        {
            data.Add(route, role);
        }

        return data;
    }

    public static TheoryData<string, string> RoutesWithAnotherRole()
    {
        var data = new TheoryData<string, string>();
        foreach (var (route, role) in _policies)
        {
            foreach (var (_, otherRole) in _policies)
            {
                if (otherRole != role && otherRole != AuthorizationConstants.AdminRole)
                {
                    data.Add(route, otherRole);
                }
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(RoutesWithTheirRole))]
    public async Task Policy_UserWithItsRole_Returns200(string route, string role)
    {
        var status = await GetStatusAsync(CreateClientWithRoles(role), route);

        status.Should().Be(HttpStatusCode.OK);
    }

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task Policy_UserWithOnlyAdmin_Returns200(string route)
    {
        var status = await GetStatusAsync(CreateClientWithRoles(AuthorizationConstants.AdminRole), route);

        status.Should().Be(HttpStatusCode.OK);
    }

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task Policy_DefaultTestClient_Returns200(string route)
    {
        var status = await GetStatusAsync(CreateAuthenticatedClient(), route);

        status.Should().Be(HttpStatusCode.OK);
    }

    [Theory]
    [MemberData(nameof(RoutesWithAnotherRole))]
    public async Task Policy_UserWithAnotherRole_Returns403(string route, string role)
    {
        var status = await GetStatusAsync(CreateClientWithRoles(role), route);

        status.Should().Be(HttpStatusCode.Forbidden);
    }

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task Policy_UserWithNoRole_Returns403(string route)
    {
        var status = await GetStatusAsync(CreateClientWithRoles(), route);

        status.Should().Be(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData("hr")]
    [InlineData("sales")]
    public async Task Policy_UserWithTwoRoles_Returns200ForEach(string route)
    {
        var client = CreateClientWithRoles(AuthorizationConstants.HrRole, AuthorizationConstants.SalesRole);

        var status = await GetStatusAsync(client, route);

        status.Should().Be(HttpStatusCode.OK);
    }

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task Policy_NoToken_Returns401(string route)
    {
        var status = await GetStatusAsync(CreateAnonymousClient(), route);

        status.Should().Be(HttpStatusCode.Unauthorized);
    }

    private static async Task<HttpStatusCode> GetStatusAsync(HttpClient client, string route)
    {
        var response = await client.GetAsync(
            $"/{RolePolicyTestController.RoutePrefix}/{route}",
            TestContext.Current.CancellationToken);

        return response.StatusCode;
    }
}
