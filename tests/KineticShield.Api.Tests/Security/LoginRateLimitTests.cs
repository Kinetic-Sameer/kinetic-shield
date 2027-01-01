using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using KineticShield.Api.Auth;

namespace KineticShield.Api.Tests.Security;

public sealed class LoginRateLimitTests(PostgresApiFactory factory) : IClassFixture<PostgresApiFactory>
{
    [Fact]
    public async Task The_sixth_attempt_in_a_minute_from_one_address_gets_429()
    {
        using var client = factory.CreateClient();
        for (var attempt = 1; attempt <= 5; attempt++)
        {
            using var allowed = await AttemptAsync(client, "203.0.113.1");
            Assert.Equal(HttpStatusCode.Unauthorized, allowed.StatusCode);
        }

        using var sixth = await AttemptAsync(client, "203.0.113.1");
        using var otherAddress = await AttemptAsync(client, "203.0.113.2");

        Assert.Equal(HttpStatusCode.TooManyRequests, sixth.StatusCode);
        Assert.Equal("application/problem+json", sixth.Content.Headers.ContentType?.MediaType);
        var problem = await sixth.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("about:blank", problem.GetProperty("type").GetString());
        Assert.InRange(sixth.Headers.RetryAfter!.Delta!.Value, TimeSpan.FromSeconds(1), TimeSpan.FromMinutes(1));
        Assert.Equal(HttpStatusCode.Unauthorized, otherAddress.StatusCode);
    }

    [Fact]
    public async Task An_ipv6_network_counts_as_one_address()
    {
        using var client = factory.CreateClient();
        for (var attempt = 1; attempt <= 5; attempt++)
        {
            using var allowed = await AttemptAsync(client, $"2001:db8:0:1::{attempt}");
            Assert.Equal(HttpStatusCode.Unauthorized, allowed.StatusCode);
        }

        using var sixth = await AttemptAsync(client, "2001:db8:0:1::6");
        using var otherNetwork = await AttemptAsync(client, "2001:db8:0:2::1");

        Assert.Equal(HttpStatusCode.TooManyRequests, sixth.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, otherNetwork.StatusCode);
    }

    private static async Task<HttpResponseMessage> AttemptAsync(HttpClient client, string address)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(AuthEndpoints.LoginPath, UriKind.Relative));
        request.Content = JsonContent.Create(new LoginRequest("nobody@example.com", "a wrong password"));
        request.Headers.Add(TestClientAddress.Header, address);
        return await client.SendAsync(request);
    }
}
