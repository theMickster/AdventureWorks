[assembly: InternalsVisibleTo("AdventureWorks.UnitTests")]
namespace AdventureWorks.API.libs;

/// <summary>
/// Extension methods for configuring which browser origins may call the API.
/// </summary>
internal static class SetupCors
{
    internal const string PolicyName = "AdventureWorksCorsPolicy";

    private const string AllowedOriginsKey = "Cors:AllowedOrigins";

    /// <summary>
    /// Registers a CORS policy that allows the origins in <c>Cors:AllowedOrigins</c>.
    /// The Development environment also allows any localhost origin.
    /// </summary>
    /// <param name="builder">The web application builder.</param>
    /// <returns>The web application builder for chaining.</returns>
    internal static WebApplicationBuilder AddAdventureWorksCors(this WebApplicationBuilder builder)
    {
        var allowedOrigins = builder.Configuration.GetSection(AllowedOriginsKey).Get<string[]>() ?? [];
        var allowLocalhost = builder.Environment.IsDevelopment();

        builder.Services.AddCors(options =>
        {
            options.AddPolicy(PolicyName, policy =>
            {
                policy
                    .SetIsOriginAllowed(origin =>
                        allowedOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase)
                        || (allowLocalhost && new Uri(origin).Host == "localhost"))
                    .AllowAnyMethod()
                    .AllowAnyHeader()
                    .AllowCredentials();
            });
        });

        return builder;
    }
}
