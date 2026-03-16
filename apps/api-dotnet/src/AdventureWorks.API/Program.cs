using AdventureWorks.API.libs;
using AdventureWorks.API.libs.Extensions;
using AdventureWorks.Common.Constants;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Identity.Web;

#pragma warning disable S1118

var builder = WebApplication.CreateBuilder(args);

builder.AddAspireTelemetry();

var environment = builder.Environment;

builder.Configuration
    .AddJsonFile("appsettings.json", false, true)
    .AddJsonFile($"appsettings.{environment.EnvironmentName}.json", false, true)
    .AddEnvironmentVariables()
    .AddInMemoryCollection();

builder.Services.AddOptions();

builder.Services.AddHttpContextAccessor();

builder.Services.AddUserContextServices();

builder.AddHttpRequestSender();

builder.Services.AddMemoryCache();

builder.AddAdventureWorksResponseCompression();

builder.Services.AddCorrelationIdServices();

builder.Services.AddHsts(options =>
{
    options.Preload = true;
    options.IncludeSubDomains = true;
    options.MaxAge = TimeSpan.FromMilliseconds(31536000);
});

builder.Configuration
    .AddUserSecrets<Program>()
    .Build();

var skipExternalConfig = !environment.IsEnvironment("Docker") &&
                         !environment.IsEnvironment("Testing") &&
                         !environment.IsEnvironment("LoadTesting") &&
                         !environment.IsEnvironment("PlaywrightTesting");

if (skipExternalConfig)
{
    builder.Configuration.RegisterApplicationConfiguration();
}

builder.Services.AddAdventureWorksLogging(builder.Configuration);

if (skipExternalConfig)
{
    builder.RegisterCommonSettings();
}

builder.Services.AddDefaultHealthCheck();

builder.AddAdventureWorksCors();

// A named AzureAd section (selected per environment, mirroring CurrentConnectionStringName) lets
// test-tenant credentials coexist with the default tenant's in user secrets and env vars.
var azureAdSectionName = builder.Configuration[ConfigurationConstants.AzureAdCurrentSectionNameKey]
                         ?? ConfigurationConstants.AzureAdDefaultSectionName;

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddMicrosoftIdentityWebApi(builder.Configuration, azureAdSectionName);

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("DashboardAccess", policy =>
        policy.RequireAuthenticatedUser());

    options.AddPolicy(AuthorizationConstants.HrPolicy, policy =>
        policy.RequireRole(AuthorizationConstants.HrRole, AuthorizationConstants.AdminRole));
    options.AddPolicy(AuthorizationConstants.SalesPolicy, policy =>
        policy.RequireRole(AuthorizationConstants.SalesRole, AuthorizationConstants.AdminRole));
    options.AddPolicy(AuthorizationConstants.BuyerPolicy, policy =>
        policy.RequireRole(AuthorizationConstants.BuyerRole, AuthorizationConstants.AdminRole));
    options.AddPolicy(AuthorizationConstants.ProductionPolicy, policy =>
        policy.RequireRole(AuthorizationConstants.ProductionRole, AuthorizationConstants.AdminRole));
    options.AddPolicy(AuthorizationConstants.AdminPolicy, policy =>
        policy.RequireRole(AuthorizationConstants.AdminRole));
    options.AddPolicy(AuthorizationConstants.HrOrSalesPolicy, policy =>
        policy.RequireRole(
            AuthorizationConstants.HrRole, AuthorizationConstants.SalesRole, AuthorizationConstants.AdminRole));
    options.AddPolicy(AuthorizationConstants.SalesOrProductionPolicy, policy =>
        policy.RequireRole(
            AuthorizationConstants.SalesRole, AuthorizationConstants.ProductionRole, AuthorizationConstants.AdminRole));
});

builder.Services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
{
    options.Events ??= new JwtBearerEvents();
    // JWT is extracted from the query string for all hub transports (WebSocket, SSE, Long Polling).
    // Browsers cannot set Authorization headers on WebSocket or SSE connections, so the SignalR
    // client appends the token as ?access_token=. Restricting to IsWebSocketRequest breaks SSE.
    // Accepted risk: token appears in server access logs; mitigated by short token lifetimes.
    options.Events.OnMessageReceived = context =>
    {
        var token = context.Request.Query["access_token"];
        if (!string.IsNullOrEmpty(token) &&
            context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
        {
            context.Token = token;
        }
        return Task.CompletedTask;
    };
});

builder.RegisterAdventureWorksDbContexts();

builder.RegisterAspDotNetServices();

builder.RegisterApiVersioning();

builder.AddDomainEventPublisher();

builder.RegisterServicesViaReflection();

builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.SuppressModelStateInvalidFilter = true;
});

var app = builder.Build();

await app.SetupMiddleware().RunAsync();

/// <summary>
/// The entry point for the API.
/// </summary>
/// <remarks>
/// Declared this way to bypass the unit test code coverage analysis
/// </remarks>
[ExcludeFromCodeCoverage]
public partial class Program { }