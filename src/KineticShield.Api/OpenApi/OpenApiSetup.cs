using Scalar.AspNetCore;

namespace KineticShield.Api.OpenApi;

/// <summary>
/// Publishes the OpenAPI document that ASP.NET Core builds from the endpoints, and the Scalar UI to browse it.
/// The design-first contract is docs/api/openapi.yaml. A test checks that the two agree.
/// </summary>
public static class OpenApiSetup
{
    public static IServiceCollection AddKineticShieldOpenApi(this IServiceCollection services) =>
        services.AddOpenApi(options => options.AddDocumentTransformer((document, _, _) =>
        {
            document.Info.Title = "Kinetic Shield API";
            document.Info.Version = "0.1.0";
            return Task.CompletedTask;
        }));

    /// <summary>Serves /openapi/v1.json and /scalar. Only call this in development.</summary>
    public static IEndpointRouteBuilder MapKineticShieldOpenApi(this IEndpointRouteBuilder app)
    {
        app.MapOpenApi().AllowAnonymous();
        app.MapScalarApiReference(options => options
                .WithTitle("Kinetic Shield API")
                // Keep the page local: no usage tracking, AI chat, or tools that upload the document to Scalar.
                .DisableTelemetry()
                .DisableAgent()
                .DisableMcp()
                .HideDeveloperTools())
            .AllowAnonymous();
        return app;
    }
}
