using System.Net;
using System.Net.Http.Json;
using KineticShield.Api.Health;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace KineticShield.Api.Tests.Health;

/// <summary>What the API does when the database is down or was never configured.</summary>
public sealed class DatabaseFailureTests
{
    [Fact]
    public async Task Get_health_returns_503_without_leaking_details_when_the_database_is_unreachable()
    {
        // Nothing listens on port 1, so the connection is refused straight away.
        await using var factory = CreateFactory("Host=127.0.0.1;Port=1;Username=app;Password=not-a-real-secret");
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(HealthEndpoints.ApiPath, UriKind.Relative));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<HealthResponse>();
        Assert.NotNull(body);
        Assert.Equal("Unhealthy", body.Status);
        Assert.Equal("Healthy", body.Checks["self"]);
        Assert.Equal("Unhealthy", body.Checks["database"]);

        var json = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("127.0.0.1", json, StringComparison.Ordinal);
        Assert.DoesNotContain("not-a-real-secret", json, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Startup_fails_with_a_helpful_message_when_the_connection_string_is_missing()
    {
        await using var factory = CreateFactory(connectionString: "");

        var error = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());

        Assert.Contains("ConnectionStrings__Database", error.Message, StringComparison.Ordinal);
    }

    private static WebApplicationFactory<Program> CreateFactory(string connectionString) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            // In development, startup applies migrations, so it would fail before /health could answer.
            .UseEnvironment("Production")
            .UseTestSigningKey()
            .UseSetting("ConnectionStrings:Database", connectionString));
}
