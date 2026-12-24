using Serilog;
using Serilog.Formatting.Compact;

namespace KineticShield.Api.Logging;

/// <summary>
/// Structured logging: one JSON object per line on the console, ready for a log tool to index.
/// Levels are set in the "Serilog" section of appsettings.json.
/// </summary>
public static class LoggingSetup
{
    public static IServiceCollection AddKineticShieldLogging(this IServiceCollection services, IConfiguration configuration) =>
        services.AddSerilog(
            (provider, logger) => logger
                .ReadFrom.Configuration(configuration)
                // Lets the tests add a sink that records what was logged.
                .ReadFrom.Services(provider)
                // Copies ASP.NET Core's request scope, including RequestId, onto every log line.
                .Enrich.FromLogContext()
                .WriteTo.Console(new RenderedCompactJsonFormatter()),
            // Keep the logger in this app's services, not a static, so parallel tests do not share one.
            preserveStaticLogger: true);

    /// <summary>Writes one summary line per request, with method, path, status code and duration.</summary>
    public static IApplicationBuilder UseKineticShieldRequestLogging(this IApplicationBuilder app) =>
        app.UseSerilogRequestLogging(options =>
            options.Logger = app.ApplicationServices.GetRequiredService<Serilog.ILogger>());
}
