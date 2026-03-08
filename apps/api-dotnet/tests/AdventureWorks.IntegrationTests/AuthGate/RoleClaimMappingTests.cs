using AdventureWorks.Common.Constants;
using AdventureWorks.IntegrationTests.Setup;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Security.Cryptography;

namespace AdventureWorks.IntegrationTests.AuthGate;

/// <summary>
/// Checks that the <c>roles</c> claim of an Entra token reaches the role policies through the API's
/// real Bearer options. <see cref="TestAuthHandler"/> builds its own claims, so the HTTP tests
/// cannot show this.
/// </summary>
public sealed class RoleClaimMappingTests(CustomWebApplicationFactory factory) : IntegrationTestBase(factory)
{
    private const string Issuer = "https://issuer.test";
    private const string Audience = "api://role-claim-mapping-test";

    [Theory]
    [InlineData(AuthorizationConstants.SalesRole, true)]
    [InlineData(AuthorizationConstants.AdminRole, true)]
    [InlineData(AuthorizationConstants.BuyerRole, false)]
    public async Task SalesPolicy_TokenWithRolesClaim_IsDecidedByThatRole(string role, bool expected)
    {
        var principal = await ValidateWithApiBearerOptionsAsync(role);
        await using var scope = Factory.Services.CreateAsyncScope();
        var authorization = scope.ServiceProvider.GetRequiredService<IAuthorizationService>();

        var result = await authorization.AuthorizeAsync(principal, AuthorizationConstants.SalesPolicy);

        result.Succeeded.Should().Be(expected);
    }

    private async Task<ClaimsPrincipal> ValidateWithApiBearerOptionsAsync(string role)
    {
        var options = Factory.Services
            .GetRequiredService<IOptionsMonitor<JwtBearerOptions>>()
            .Get(JwtBearerDefaults.AuthenticationScheme);
        var key = new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(32));

        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Audience,
            Claims = new Dictionary<string, object> { ["roles"] = new[] { role } },
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256),
        });

        // Only the checks that need Entra are replaced. Claim mapping stays as the API configures it.
        var parameters = options.TokenValidationParameters.Clone();
        parameters.ValidIssuer = Issuer;
        parameters.IssuerValidator = null;
        parameters.ValidAudience = Audience;
        parameters.AudienceValidator = null;
        parameters.IssuerSigningKey = key;
        parameters.IssuerSigningKeyValidator = null;
        parameters.IssuerSigningKeyValidatorUsingConfiguration = null;

        var result = await options.TokenHandlers.Single().ValidateTokenAsync(token, parameters);

        result.IsValid.Should().BeTrue(result.Exception?.Message);
        return new ClaimsPrincipal(result.ClaimsIdentity);
    }
}
