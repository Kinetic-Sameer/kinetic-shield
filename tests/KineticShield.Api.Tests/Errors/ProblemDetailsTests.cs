using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Serilog.Core;
using Serilog.Events;

namespace KineticShield.Api.Tests.Errors;

/// <summary>Errors follow the ProblemDetails schema in docs/api/openapi.yaml, and can be found in the logs.</summary>
public sealed class ProblemDetailsTests
{
    private const string SecretMessage = "secret detail from the exception";

    [Fact]
    public async Task Unhandled_exception_outside_development_returns_problem_details_without_the_exception()
    {
        await using var factory = CreateFactory("Production");
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/throw", UriKind.Relative));

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var json = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain(SecretMessage, json, StringComparison.Ordinal);
        Assert.DoesNotContain("   at ", json, StringComparison.Ordinal);
        Assert.DoesNotContain(nameof(InvalidOperationException), json, StringComparison.Ordinal);

        var problem = JsonElement.Parse(json);
        Assert.Equal(500, problem.GetProperty("status").GetInt32());
        Assert.NotEmpty(problem.GetProperty("type").GetString()!);
        Assert.NotEmpty(problem.GetProperty("title").GetString()!);
    }

    [Fact]
    public async Task Unhandled_exception_is_logged_with_a_request_id_and_the_trace_id_from_the_response()
    {
        var logs = new RecordingSink();
        await using var factory = CreateFactory("Production", logs);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/throw", UriKind.Relative));

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        var logged = Assert.Single(logs.Events, entry => entry.Exception?.Message == SecretMessage);
        Assert.Contains("RequestId", logged.Properties.Keys);
        Assert.Contains(logged.TraceId!.Value.ToHexString(), problem.GetProperty("traceId").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Unknown_path_returns_a_404_problem()
    {
        await using var factory = CreateFactory("Production");
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/no-such-path", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    /// <summary>Needs no database: outside development the API does not touch it at startup.</summary>
    private static WebApplicationFactory<Program> CreateFactory(string environment, RecordingSink? logs = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            .UseEnvironment(environment)
            .UseTestSigningKey()
            .UseSetting("ConnectionStrings:Database", "Host=127.0.0.1;Port=1")
            .ConfigureServices(services =>
            {
                services.AddSingleton<IStartupFilter, ThrowingPathFilter>();
                if (logs is not null)
                {
                    services.AddSingleton<ILogEventSink>(logs);
                }
            }));

    /// <summary>Adds a path that always throws, behind the API's own error handling.</summary>
    private sealed class ThrowingPathFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            next(app);
            app.Map("/throw", branch => branch.Run(_ => throw new InvalidOperationException(SecretMessage)));
        };
    }

    private sealed class RecordingSink : ILogEventSink
    {
        public ConcurrentQueue<LogEvent> Events { get; } = new();

        public void Emit(LogEvent logEvent) => Events.Enqueue(logEvent);
    }
}
