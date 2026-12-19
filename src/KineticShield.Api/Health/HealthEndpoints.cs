using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace KineticShield.Api.Health;

/// <summary>
/// The health endpoint from the OpenAPI contract (operationId getHealth).
/// Built on ASP.NET Core Health Checks, so adding a database check on Day 3
/// is one line in <see cref="AddKineticShieldHealthChecks"/>.
/// </summary>
public static class HealthEndpoints
{
    /// <summary>Path from the contract: /health under the /api/v1 server URL.</summary>
    public const string ApiPath = "/api/v1/health";

    /// <summary>Short path for Docker and load balancer probes, which should not need to know the API version.</summary>
    public const string ProbePath = "/health";

    public static IServiceCollection AddKineticShieldHealthChecks(this IServiceCollection services)
    {
        services.AddHealthChecks()
            // Proves the process is up and serving requests. A PostgreSQL check joins it on Day 3.
            .AddCheck("self", () => HealthCheckResult.Healthy(), tags: ["live"]);
        return services;
    }

    public static IEndpointRouteBuilder MapKineticShieldHealth(this IEndpointRouteBuilder app)
    {
        var options = new HealthCheckOptions
        {
            // Defaults already match the contract: Healthy and Degraded give 200, Unhealthy gives 503.
            ResponseWriter = WriteHealthResponse,
        };

        app.MapHealthChecks(ApiPath, options).AllowAnonymous();
        app.MapHealthChecks(ProbePath, options).AllowAnonymous();
        return app;
    }

    private static Task WriteHealthResponse(HttpContext context, HealthReport report)
    {
        var body = new HealthResponse(
            report.Status.ToString(),
            report.Entries.ToDictionary(entry => entry.Key, entry => entry.Value.Status.ToString()));

        context.Response.ContentType = "application/json; charset=utf-8";
        // No caching: a stale "Healthy" from a proxy would hide an outage.
        context.Response.Headers.CacheControl = "no-store";
        return JsonSerializer.SerializeAsync(context.Response.Body, body, JsonSerializerOptions.Web, context.RequestAborted);
    }
}

/// <summary>Matches the Health schema in docs/api/openapi.yaml.</summary>
/// <param name="Status">Healthy, Degraded or Unhealthy.</param>
/// <param name="Checks">Each check's name and its status.</param>
public sealed record HealthResponse(string Status, IReadOnlyDictionary<string, string> Checks);
