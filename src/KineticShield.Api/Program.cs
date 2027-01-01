using KineticShield.Api.Auth;
using KineticShield.Api.Errors;
using KineticShield.Api.Health;
using KineticShield.Api.Logging;
using KineticShield.Api.OpenApi;
using KineticShield.Api.Security;
using KineticShield.Application;
using KineticShield.Infrastructure;
using KineticShield.Infrastructure.Identity;
using KineticShield.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddKineticShieldLogging(builder.Configuration)
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddKineticShieldHealthChecks()
    .AddKineticShieldOpenApi()
    .AddKineticShieldAuthorization()
    .AddLoginRateLimit()
    .AddValidation()
    .AddKineticShieldProblemDetails();

var app = builder.Build();

app.UseKineticShieldRequestLogging();

if (!app.Environment.IsDevelopment())
{
    // Hides exception details from callers. In development, ASP.NET Core's developer
    // exception page is on by default and includes the stack trace instead.
    app.UseExceptionHandler();
}

// Gives empty error responses, such as a 404 for an unknown path, a Problem Details body too.
app.UseStatusCodePages();

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapKineticShieldHealth();
app.MapKineticShieldAuth();

if (app.Environment.IsDevelopment())
{
    app.MapKineticShieldOpenApi();
    await app.Services.MigrateDatabaseAsync();
    await app.Services.SeedDevelopmentAuditorAsync();
}

await app.RunAsync();

/// <summary>
/// Made public so the integration tests can boot the API in memory with WebApplicationFactory.
/// </summary>
public partial class Program;
