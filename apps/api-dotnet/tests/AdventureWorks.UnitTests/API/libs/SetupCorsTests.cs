using AdventureWorks.API.libs;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace AdventureWorks.UnitTests.API.libs;

[ExcludeFromCodeCoverage]
public sealed class SetupCorsTests
{
    private const string WebOrigin = "https://web.example.com";

    [Theory]
    [InlineData("Development", WebOrigin, true)]
    [InlineData("Development", "http://localhost:4200", true)]
    [InlineData("Development", "https://other.example.com", false)]
    [InlineData("Production", WebOrigin, true)]
    [InlineData("Production", "http://localhost:4200", false)]
    [InlineData("Production", "https://other.example.com", false)]
    public void Policy_allows_configured_origins_and_localhost_only_in_development(
        string environmentName, string origin, bool expected)
    {
        var policy = BuildPolicy(environmentName, WebOrigin);

        policy.IsOriginAllowed(origin).Should().Be(expected);
        policy.SupportsCredentials.Should().BeTrue();
    }

    [Fact]
    public void Policy_allows_no_origin_in_production_when_none_is_configured()
    {
        var policy = BuildPolicy("Production", allowedOrigin: null);

        policy.IsOriginAllowed(WebOrigin).Should().BeFalse();
    }

    private static CorsPolicy BuildPolicy(string environmentName, string? allowedOrigin)
    {
        var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions { EnvironmentName = environmentName });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Cors:AllowedOrigins:0"] = allowedOrigin
        });

        builder.AddAdventureWorksCors();

        using var services = builder.Services.BuildServiceProvider();
        return services.GetRequiredService<IOptions<CorsOptions>>().Value.GetPolicy(SetupCors.PolicyName)!;
    }
}
