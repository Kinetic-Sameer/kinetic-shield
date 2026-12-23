using KineticShield.Api.Health;
using KineticShield.Application;
using KineticShield.Infrastructure;
using KineticShield.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddKineticShieldHealthChecks();

var app = builder.Build();

app.MapKineticShieldHealth();

if (app.Environment.IsDevelopment())
{
    await app.Services.MigrateDatabaseAsync();
}

await app.RunAsync();

/// <summary>
/// Made public so the integration tests can boot the API in memory with WebApplicationFactory.
/// </summary>
public partial class Program;
