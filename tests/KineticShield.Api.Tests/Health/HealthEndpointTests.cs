using System.Net;
using System.Net.Http.Json;
using KineticShield.Api.Health;
using Microsoft.AspNetCore.Mvc.Testing;

namespace KineticShield.Api.Tests.Health;

/// <summary>
/// Boots the real API in memory (no network, no ports) and calls it over HTTP.
/// </summary>
public sealed class HealthEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Theory]
    [InlineData(HealthEndpoints.ApiPath)]
    [InlineData(HealthEndpoints.ProbePath)]
    public async Task Get_health_returns_200_with_healthy_status(string path)
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadFromJsonAsync<HealthResponse>();
        Assert.NotNull(body);
        Assert.Equal("Healthy", body.Status);
        Assert.Equal("Healthy", body.Checks["self"]);
    }

    [Fact]
    public async Task Get_health_is_never_cached()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(HealthEndpoints.ApiPath, UriKind.Relative));

        Assert.True(response.Headers.CacheControl?.NoStore);
    }

    [Fact]
    public async Task Health_body_uses_camelCase_property_names_from_the_contract()
    {
        using var client = factory.CreateClient();

        var json = await client.GetStringAsync(new Uri(HealthEndpoints.ApiPath, UriKind.Relative));

        Assert.Contains("\"status\":", json, StringComparison.Ordinal);
        Assert.Contains("\"checks\":", json, StringComparison.Ordinal);
    }
}
