using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace KineticShield.Api.Health;

/// <summary>
/// The health endpoint from the OpenAPI contract (operationId getHealth).
/// Built on ASP.NET Core Health Checks. The database check is registered by the
/// Infrastructure layer, because only that layer knows the database is PostgreSQL.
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
            // Proves the process is up and serving requests.
            .AddCheck("self", () => HealthCheckResult.Healthy(), tags: ["live"]);
        return services;
    }

    public static IEndpointRouteBuilder MapKineticShieldHealth(this IEndpointRouteBuilder app)
    {
        // A normal endpoint, because MapHealthChecks endpoints do not appear in the OpenAPI document.
        app.MapGet(ApiPath, GetHealth)
            .WithName("getHealth")
            .WithTags("Health")
            .WithSummary("Liveness and database check")
            .Produces<HealthResponse>()
            .Produces<HealthResponse>(StatusCodes.Status503ServiceUnavailable)
            .AllowAnonymous();

        app.MapHealthChecks(ProbePath, new HealthCheckOptions
            {
                ResponseWriter = (context, report) => ToResult(context, report).ExecuteAsync(context),
            })
            .AllowAnonymous();
        return app;
    }

    private static async Task<JsonHttpResult<HealthResponse>> GetHealth(
        HttpContext context,
        HealthCheckService healthChecks,
        CancellationToken cancellationToken) =>
        ToResult(context, await healthChecks.CheckHealthAsync(cancellationToken));

    private static JsonHttpResult<HealthResponse> ToResult(HttpContext context, HealthReport report)
    {
        // No caching: a stale "Healthy" from a proxy would hide an outage.
        context.Response.Headers.CacheControl = "no-store";

        return TypedResults.Json(
            new HealthResponse(
                report.Status.ToString(),
                report.Entries.ToDictionary(entry => entry.Key, entry => entry.Value.Status.ToString())),
            statusCode: report.Status == HealthStatus.Unhealthy
                ? StatusCodes.Status503ServiceUnavailable
                : StatusCodes.Status200OK);
    }
}

/// <summary>Matches the Health schema in docs/api/openapi.yaml.</summary>
/// <param name="Status">Healthy, Degraded or Unhealthy.</param>
/// <param name="Checks">Each check's name and its status.</param>
public sealed record HealthResponse(string Status, IReadOnlyDictionary<string, string> Checks);
